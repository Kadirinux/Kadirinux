using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;
using Yawa.Session;
using Yawa.Shared.Art;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

/// <summary>
/// Tarayıcı ile oyun kodu arasındaki ince köprü. Unity'de AppShell, FeedbackHost ve CompanionHost'un
/// yaptığı bağlantıyı burada kurar; kurallar, efektler, sesler ve sözler oyunun kendi kodundan gelir.
/// </summary>
public static partial class Game
{
    private const int VertexBytes = 24;

    private static readonly FeedbackStage Effects = new();
    private static readonly Painter Painter = new();
    private static readonly List<string> Beats = new();
    private static readonly Queue<SessionNotice> Notices = new();
    private static CompanionStage companions = new();
    private static EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
    private static FeedbackScene places = new();
    private static Point pressedButton;
    private static Point pressedIcon;
    private static decimal balance;
    private static byte[] vertices = Array.Empty<byte>();
    private static byte[] indices = Array.Empty<byte>();
    private static bool hasChanged;

    public static void Main()
    {
        Effects.SoundRequested += (sound, pitch) => Beats.Add($"s:{(int)sound}:{pitch.ToString(CultureInfo.InvariantCulture)}");
        Effects.HapticRequested += haptic => Beats.Add($"h:{haptic}");
    }

    [JSExport]
    public static void Start(double seed, bool reducedMotion)
    {
        session = EconomyGameSession.CreateNew("Tüccar", (ulong)seed);
        companions = new CompanionStage { ReducedMotion = reducedMotion };
        Effects.ReducedMotion = reducedMotion;
        session.NoticeRaised += OnNotice;
        session.Changed += () => hasChanged = true;
        balance = session.Current.Balance;
        companions.Raise(CompanionEvent.Welcome);
    }

    // ---------------------------------------------------------------- zaman

    [JSExport]
    public static bool Update(double seconds, bool isSheetOpen)
    {
        session.Tick(TimeSpan.FromSeconds(seconds));
        Effects.Update((float)seconds);
        if (!isSheetOpen)
        {
            companions.Update((float)seconds);
        }

        bool changed = hasChanged;
        hasChanged = false;
        return changed;
    }

    [JSExport]
    public static string TakeBeats()
    {
        string beats = string.Join('|', Beats);
        Beats.Clear();
        return beats;
    }

    [JSExport]
    public static string TakeNotice() =>
        Notices.TryDequeue(out SessionNotice? notice) ? (notice.Kind == SessionNoticeKind.SoldWithLoss ? "-" : "+") + notice.Message : string.Empty;

    // ---------------------------------------------------------------- dokunma ve yerler

    [JSExport]
    public static void SetPlaces(double[] values) => places = new FeedbackScene
    {
        Width = (float)values[0],
        Height = (float)values[1],
        Purse = At(values, 2),
        Followers = At(values, 4),
        ShopTab = At(values, 6),
        StorageTab = At(values, 8),
    };

    [JSExport]
    public static void Press(double[] values, bool isTab)
    {
        Effects.SkipCeremony();
        pressedButton = At(values, 0);
        pressedIcon = At(values, 2);
        Effects.Play(isTab ? FeedbackCue.TabTap : FeedbackCue.Tap, places);
    }

    [JSExport]
    public static void SkipCeremony() => Effects.SkipCeremony();

    // ---------------------------------------------------------------- oyuncunun işlemleri

    /// <returns>Başında + ya da - olan bildirim metni.</returns>
    [JSExport]
    public static string Act(string action, string id, int quantity, string priceText)
    {
        ListingView? listing = session.Current.Listings.FirstOrDefault(item => item.Id == id);
        OrderView? order = session.Current.Orders.FirstOrDefault(item => item.Id == id);
        bool wasFollowed = session.Current.Traders.Any(trader => trader.Id == id && trader.IsFollowed);
        decimal price = 0m;
        if (action == "list" && !YawaFormat.TryParsePrice(priceText, out price))
        {
            return Reject("Geçerli bir fiyat yaz, örneğin 12,50.");
        }

        (Task<ActionResult> task, FeedbackCue cue, string productId) = action switch
        {
            "restock" => (session.RestockAsync(id, quantity), FeedbackCue.Purchased, id),
            "buy" => (session.BuyAsync(id, 1), FeedbackCue.Purchased, listing?.ProductId ?? string.Empty),
            "list" => (session.CreateListingAsync(id, quantity, price), FeedbackCue.Listed, id),
            "cancel" => (session.CancelListingAsync(id), FeedbackCue.ListingCancelled, listing?.ProductId ?? string.Empty),
            "order" => (session.CompleteOrderAsync(id), FeedbackCue.OrderCompleted, order?.ProductId ?? string.Empty),
            "follow" => (session.ToggleFollowAsync(id), wasFollowed ? FeedbackCue.Unfollowed : FeedbackCue.Followed, string.Empty),
            _ => throw new ArgumentException($"Bilinmeyen işlem: {action}", nameof(action)),
        };

        // Yerel ekonomi hemen yanıtlar; görev her zaman bitmiş gelir.
        ActionResult result = task.Result;
        if (!result.IsSuccess)
        {
            return Reject(result.Message);
        }

        decimal change = Math.Abs(session.Current.Balance - balance);
        balance = session.Current.Balance;
        bool isAboutGoods = productId.Length > 0;
        Effects.Play(cue, CreateScene(isAboutGoods ? pressedIcon : pressedButton, productId, change, string.Empty));
        RaiseCompanion(cue, productId);
        return "+" + result.Message;
    }

    /// <summary>Nadir anları beklemeden göstermek için örnek haber üretir; oyunun parasını değiştirmez.</summary>
    [JSExport]
    public static void Demo(string name)
    {
        decimal assets = session.Current.TotalAssets;
        switch (name)
        {
            case "BrandCreated":
                Effects.Play(FeedbackCue.BrandCreated, CreateScene(pressedButton, string.Empty, 0m, "Işık Çarşı"));
                companions.Raise(CompanionEvent.BrandCreated, new EventDetails().With(Slot.Brand, "Işık Çarşı"));
                return;
            case "Sold": OnNotice(new SessionNotice(SessionNoticeKind.SoldWithProfit, "3 Elma satıldı. Kâr: 6 Yawa.", "elma", 36m, 6m)); return;
            case "SmallLoss": OnNotice(new SessionNotice(SessionNoticeKind.SoldWithLoss, "1 Elma satıldı. Zarar: 2 Yawa.", "elma", 8m, -2m)); return;
            case "BigLoss":
                decimal loss = Math.Ceiling(assets * 0.3m);
                OnNotice(new SessionNotice(SessionNoticeKind.SoldWithLoss, $"5 Elma satıldı. Zarar: {YawaFormat.Money(loss)}.", "elma", 20m, -loss));
                return;
            case "Tax": OnNotice(new SessionNotice(SessionNoticeKind.TaxPaid, "Vergi memuru 12 Yawa aldı.", amount: 12m)); return;
            case "Royalty": OnNotice(new SessionNotice(SessionNoticeKind.RoyaltyReceived, "Markandan 18 Yawa telif geldi.", amount: 18m)); return;
            case "Aid": OnNotice(new SessionNotice(SessionNoticeKind.AidReceived, "Komşular sana elma ve ekmek getirdi.")); return;
            case "Follower": OnNotice(new SessionNotice(SessionNoticeKind.FollowerGained, "Yıldız seni takip etmeye başladı!", personName: "Yıldız")); return;
            case "SeasonEnded": OnNotice(new SessionNotice(SessionNoticeKind.SeasonEnded, "1. sezon bitti, 2. oldun! Yeni sezon başladı.")); return;
            default: throw new ArgumentException($"Bilinmeyen örnek: {name}", nameof(name));
        }
    }

    [JSExport]
    public static string Quote(string productId, int quantity, string priceText)
    {
        if (!YawaFormat.TryParsePrice(priceText, out decimal price))
        {
            return "?Fiyatı 12,50 gibi yaz.|";
        }

        ListingQuote quote = session.GetListingQuote(productId, quantity, price);
        string outlook = quote.Outlook switch
        {
            SaleOutlook.Quick => "Bu fiyata çabuk satılır.",
            SaleOutlook.Slow => "Satılması zaman alabilir.",
            _ => "Müşteriler bu fiyatı pahalı bulur.",
        };
        string profit = quote.Profit < 0m
            ? $"-Satılırsa {YawaFormat.Money(-quote.Profit)} zarar edersin."
            : $"+Satılırsa {YawaFormat.Money(quote.Profit)} kazanırsın.";
        return $"{profit}|{outlook} İlan ücreti {YawaFormat.Money(quote.Fee)}.";
    }

    // ---------------------------------------------------------------- görünüm verisi

    [JSExport]
    public static string Snapshot()
    {
        GameSnapshot now = session.Current;
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteNumber("balance", now.Balance);
            json.WriteNumber("assets", now.TotalAssets);
            json.WriteString("storageValue", YawaFormat.Money(now.InventoryValue));
            json.WriteNumber("followers", now.FollowerCount);
            json.WriteNumber("day", now.Season.Day);
            json.WriteString("countdown", YawaFormat.Countdown(now.Season.Remaining));
            json.WriteNumber("season", now.Season.Progress);
            WriteList(json, "products", now.Products, product =>
            {
                json.WriteString("id", product.Id);
                json.WriteString("name", product.Name);
                json.WriteString("icon", product.IconKey);
                json.WriteNumber("price", product.CurrentPrice);
                json.WriteString("change", YawaFormat.SignedPercent(product.ChangeRatio));
                json.WriteNumber("trend", Math.Sign(product.ChangeRatio));
                json.WriteNumber("owned", now.GetQuantity(product.Id));
                json.WriteNumber("supplyPrice", product.Supply?.UnitPrice ?? 0m);
                json.WriteNumber("supplyLeft", product.Supply?.RemainingQuantity ?? -1);
                json.WriteString("suggested", YawaFormat.Amount(PriceAdvice.Suggest(product.CurrentPrice, now.Inventory.FirstOrDefault(item => item.ProductId == product.Id)?.AverageCost ?? 0m)));
                json.WriteString("history", string.Join(' ', product.PriceHistory.Select(price => price.ToString(CultureInfo.InvariantCulture))));
            });
            WriteList(json, "listings", now.Listings.OrderBy(listing => listing.UnitPrice), listing =>
            {
                json.WriteString("id", listing.Id);
                json.WriteString("product", listing.ProductId);
                json.WriteString("seller", listing.IsMine ? "Senin ilanın" : listing.SellerName);
                json.WriteNumber("quantity", listing.Quantity);
                json.WriteString("price", YawaFormat.Money(listing.UnitPrice));
                json.WriteBoolean("mine", listing.IsMine);
            });
            WriteList(json, "inventory", now.Inventory, item =>
            {
                json.WriteString("id", item.ProductId);
                json.WriteNumber("quantity", item.Quantity);
                json.WriteString("cost", YawaFormat.Amount(item.AverageCost));
            });
            WriteList(json, "orders", now.Orders, order =>
            {
                json.WriteString("id", order.Id);
                json.WriteString("product", order.ProductId);
                json.WriteNumber("quantity", order.Quantity);
                json.WriteString("reward", YawaFormat.Money(order.Reward));
                json.WriteBoolean("done", order.IsCompleted);
            });
            WriteList(json, "traders", now.Traders, trader =>
            {
                json.WriteString("id", trader.Id);
                json.WriteString("name", trader.Name);
                json.WriteString("assets", YawaFormat.Money(trader.TotalAssets));
                json.WriteBoolean("me", trader.IsMe);
                json.WriteBoolean("followed", trader.IsFollowed);
                json.WriteBoolean("follower", trader.IsFollower);
            });
            NewsView? news = now.News.FirstOrDefault();
            json.WriteString("news", news?.Headline ?? string.Empty);
            json.WriteString("newsProduct", news?.ProductId ?? string.Empty);
            json.WriteNumber("newsTrend", news?.Trend == PriceTrend.Rising ? 1 : news?.Trend == PriceTrend.Falling ? -1 : 0);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [JSExport]
    public static string Icon(string key)
    {
        var svg = new SvgCanvas();
        ProductArt.Draw(key, svg);
        return svg.ToString();
    }

    // ---------------------------------------------------------------- ses

    [JSExport]
    public static int SoundCount() => Enum.GetValues<SoundCue>().Length;

    [JSExport]
    public static byte[] Sound(int index) => MemoryMarshal.AsBytes<float>(SoundBank.Render((SoundCue)index)).ToArray();

    // ---------------------------------------------------------------- çizim

    [JSExport]
    public static int DrawEffects(double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        Effects.Draw(Painter);
        return Export();
    }

    /// <summary>Her satır: x, y, boy, ton, opaklık, ölçek, derece, yazı.</summary>
    [JSExport]
    public static string EffectTexts() => string.Join('\n', Effects.CollectTexts().Select(text => string.Create(
        CultureInfo.InvariantCulture,
        $"{text.X}\t{text.Y}\t{text.Size}\t{text.Tone}\t{text.Opacity}\t{text.Scale}\t{text.Degrees}\t{text.Text}")));

    [JSExport]
    public static double[] Poses() => Enum.GetValues<FeedbackTarget>()
        .Select(target => Effects.GetPose(target))
        .SelectMany(pose => new double[] { pose.OffsetX, pose.OffsetY, pose.ScaleX, pose.ScaleY })
        .ToArray();

    [JSExport]
    public static double[] CompanionState() => new double[]
    {
        companions.IsVisible ? 1 : 0, companions.Focus, companions.HasBubble ? 1 : 0, companions.BubbleOpen, companions.BubbleScale,
        companions.VisibleLetters, companions.Artist.HalfWidth, companions.Artist.Height, companions.Artist.MouthPosition.X,
        companions.Artist.MouthPosition.Y, companions.BubbleLift,
    };

    [JSExport]
    public static string CompanionText() => companions.Line?.Text ?? string.Empty;

    [JSExport]
    public static string CompanionName() => companions.Line == null ? string.Empty : CharacterDefinition.Get(companions.Line.Speaker).DisplayName;

    [JSExport]
    public static void CompanionTap()
    {
        if (!companions.Tap())
        {
            companions.Raise(CompanionEvent.Poked);
        }
    }

    [JSExport]
    public static int DrawCompanion(double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        companions.Draw(Painter);
        return Export();
    }

    [JSExport]
    public static int DrawBubble(double width, double height, double tipX, double tipY, double nameWidth, double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        if (companions.Line != null)
        {
            BubbleArtist.Draw(Painter, (float)width, (float)height, new Point((float)tipX, (float)tipY), companions.Line.Style,
                CharacterDefinition.Get(companions.Line.Speaker), (float)nameWidth, companions.ShowsNext, companions.Time);
        }

        return Export();
    }

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Vertices() => new(vertices, 0, Painter.VertexCount * VertexBytes);

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Indices() => new(indices, 0, Painter.IndexCount * 2);

    // ---------------------------------------------------------------- iç işler

    private static void OnNotice(SessionNotice notice)
    {
        balance = session.Current.Balance;
        FeedbackScene scene = CreateScene(pressedButton, string.Empty, 0m, string.Empty);
        Effects.Play(NoticeFeedback.Describe(notice, session.Current, scene), scene);
        companions.Raise(CompanionCues.FromNotice(notice, session.Current, out EventDetails details), details);
        Notices.Enqueue(notice);
    }

    private static string Reject(string message)
    {
        Effects.Play(FeedbackCue.Rejected, places);
        companions.React(Reaction.Reject);
        return "-" + message;
    }

    private static void RaiseCompanion(FeedbackCue cue, string productId)
    {
        switch (cue)
        {
            case FeedbackCue.Purchased:
                companions.Raise(CompanionEvent.Purchased, CompanionCues.ForProduct(session.Current, productId));
                break;
            case FeedbackCue.Listed:
                CompanionEvent listed = CompanionCues.FromListing(session, productId, out EventDetails details);
                companions.Raise(listed, details);
                break;
            case FeedbackCue.OrderCompleted:
                companions.Raise(CompanionEvent.OrderCompleted);
                break;
            case FeedbackCue.Followed:
                companions.Raise(CompanionEvent.FollowedSomeone);
                break;
        }
    }

    private static FeedbackScene CreateScene(Point origin, string productId, decimal amount, string title) => new()
    {
        Width = places.Width,
        Height = places.Height,
        Purse = places.Purse,
        Followers = places.Followers,
        ShopTab = places.ShopTab,
        StorageTab = places.StorageTab,
        Origin = origin,
        IconKey = session.Current.FindProduct(productId)?.IconKey ?? string.Empty,
        AmountText = amount == 0m ? string.Empty : YawaFormat.Amount(amount),
        Title = title,
    };

    private static Point At(double[] values, int index) => new((float)values[index], (float)values[index + 1]);

    private static void WriteList<T>(Utf8JsonWriter json, string name, IEnumerable<T> items, Action<T> write)
    {
        json.WriteStartArray(name);
        foreach (T item in items)
        {
            json.WriteStartObject();
            write(item);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static int Export()
    {
        int size = Painter.VertexCount * VertexBytes;
        if (vertices.Length < size)
        {
            vertices = new byte[size * 2];
        }

        Span<float> data = MemoryMarshal.Cast<byte, float>(vertices);
        for (int i = 0, k = 0; i < Painter.VertexCount; i++)
        {
            Point position = Painter.Positions[i];
            Ink color = Painter.Colors[i];
            data[k++] = position.X;
            data[k++] = position.Y;
            data[k++] = color.R;
            data[k++] = color.G;
            data[k++] = color.B;
            data[k++] = color.A;
        }

        if (indices.Length < Painter.IndexCount * 2)
        {
            indices = new byte[Painter.IndexCount * 4];
        }

        Buffer.BlockCopy(Painter.Indices, 0, indices, 0, Painter.IndexCount * 2);
        return Painter.IndexCount;
    }

    private sealed class SvgCanvas : IIconCanvas
    {
        private readonly StringBuilder shapes = new();

        public void Circle(string hexColor, float centerX, float centerY, float radius) =>
            shapes.Append(CultureInfo.InvariantCulture, $"<circle fill=\"{hexColor}\" cx=\"{centerX}\" cy=\"{centerY}\" r=\"{radius}\"/>");

        public void RoundRect(string hexColor, float x, float y, float width, float height, float radius) =>
            shapes.Append(CultureInfo.InvariantCulture, $"<rect fill=\"{hexColor}\" x=\"{x}\" y=\"{y}\" width=\"{width}\" height=\"{height}\" rx=\"{radius}\"/>");

        public void Polygon(string hexColor, params float[] points) =>
            shapes.Append(CultureInfo.InvariantCulture, $"<polygon fill=\"{hexColor}\" points=\"{string.Join(' ', points.Select(p => p.ToString(CultureInfo.InvariantCulture)))}\"/>");

        public override string ToString() => shapes.ToString();
    }
}
