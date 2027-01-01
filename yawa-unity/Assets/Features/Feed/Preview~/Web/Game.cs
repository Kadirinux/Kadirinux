using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Yawa.Companions.Core;
using Yawa.Feed.Core;
using Yawa.Feedback.Core;
using Yawa.Session;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;
using Yawa.SideGame.Core;
using Yawa.Town.Core;

/// <summary>Tarayıcı ile oyun kodu arasındaki ince köprü. Kural, model, söz ve ses burada yazılmaz.</summary>
public static partial class Game
{
    private const int FLOATS_PER_VERTEX = 9;
    private const string NAMELESS = "Yeni esnaf";
    private const string PLAYER_FACE = "me:";
    private const string TRADER_FACE = "face:";
    private const string TOWN_FACE = "folk:";
    private static readonly string[] ReservedNames = { "Çarşı Haber", "Tombik" };
    private const float COLOR_MAX = 255f;
    private const int QUIET_HOURS_BEFORE_TIP = 6;

    private static readonly Queue<string> Notices = new();
    private static readonly List<IReadOnlyList<int>> LinkMoves = new();
    private static CompanionStage companions = new();
    private static TutorialRunner tutorial = new(companions, new MemoryProgress());
    private static EconomyGameSession session = EconomyGameSession.CreateNew("Tüccar", 7UL);
    private static Inbox inbox = new();
    private static int playerFace;
    private static LinkGame? link;
    private static bool hasChanged;
    private static bool wasShowcaseOpen;
    private static int quietHours;

    public static void Main()
    {
    }

    /// <summary>Oyun hemen açılır; ad, oyuncunun emek verdiği ilk binadan sonra sorulur.</summary>
    [JSExport]
    public static void Start(double seed, bool reducedMotion, bool isTutorialSkipped) =>
        Open(EconomyGameSession.CreateNew(NAMELESS, (ulong)seed), null, 0, reducedMotion, isTutorialSkipped);

    /// <returns>Ad geçersizse nedeni; değiştiyse boş metin.</returns>
    [JSExport]
    public static string Rename(string name, int face)
    {
        // Sohbetler ve yüzler ada göre bulunur; oyuncu bir tüccarın adını alırsa karışırlar.
        if (Portraits.TraderNames.Concat(Portraits.TownspeopleNames).Concat(ReservedNames).Any(trader => PostWriter.ToHandle(trader) == PostWriter.ToHandle(name)))
        {
            return "Bu ad alınmış, başka bir ad dene.";
        }

        if (!session.RenamePlayer(name).IsSuccess)
        {
            return "Adın 2 ile 20 harf arasında olsun.";
        }

        playerFace = Math.Clamp(face, 0, Portraits.PlayerFaceCount - 1);
        hasChanged = true;
        return string.Empty;
    }

    /// <summary>Bozuk kayıt hata fırlatır. Hızlı derlemede hata çalışma ortamını da durdurduğu için sayfa yakalayıp yeniden açılır.</summary>
    /// <returns>Kaydın sürümü tanınmıyorsa false; o zaman yeni oyun açılır.</returns>
    [JSExport]
    public static bool Resume(string saveText, bool reducedMotion)
    {
        FeedSave? save = JsonSerializer.Deserialize(saveText, SaveFormat.Default.FeedSave);
        if (save == null || !GameSaveUpgrade.CanOpen(save.Game))
        {
            return false;
        }

        if (save.Game.Version < GameSave.CurrentVersion)
        {
            UpgradeInbox(save.Inbox);
        }

        Open(EconomyGameSession.Load(save.Game), save.Inbox, save.Face, reducedMotion, true);
        return true;
    }

    /// <summary>Sohbetteki eski tutarlar da kayıtla birlikte bugünkü paraya çevrilir.</summary>
    private static void UpgradeInbox(InboxState state)
    {
        foreach (InboxMessage message in state.Messages)
        {
            message.UnitPrice = GameSaveUpgrade.ScaleAmount(message.UnitPrice);
            message.Text = GameSaveUpgrade.ScaleText(message.Text);
        }

        foreach (ActivityEntry entry in state.Activities)
        {
            entry.Text = GameSaveUpgrade.ScaleText(entry.Text);
        }
    }

    [JSExport]
    public static string Save(double nowSeconds) => JsonSerializer.Serialize(
        new FeedSave { Game = session.CreateSave(DateTimeOffset.FromUnixTimeSeconds((long)nowSeconds)), Inbox = inbox.State, Face = playerFace },
        SaveFormat.Default.FeedSave);

    /// <summary>Oyuna dönünce çağrılır.</summary>
    /// <param name="nowSeconds">Cihazın saati, Unix saniyesi.</param>
    /// <returns>Dönüş özeti; yokluk kısaysa boş metin.</returns>
    [JSExport]
    public static string ComeBack(double nowSeconds)
    {
        AwayReport? report = session.ComeBack(DateTimeOffset.FromUnixTimeSeconds((long)nowSeconds));
        if (report == null)
        {
            return string.Empty;
        }

        hasChanged = true;
        (string person, string text) = AwayNotes.Write(session.Current);
        return Write(json =>
        {
            json.WriteNumber("minutes", Math.Floor(report.Away.TotalMinutes));
            json.WriteNumber("total", report.Total);
            json.WriteString("person", person);
            json.WriteString("note", text);
            WriteList(json, "sales", report.Sales, sale =>
            {
                json.WriteString("product", sale.ProductId);
                json.WriteString("name", sale.ProductName);
                json.WriteNumber("quantity", sale.Quantity);
                json.WriteNumber("amount", sale.Amount);
                json.WriteNumber("profit", sale.Profit);
            });
        });
    }

    /// <returns>Biten son sezonun özeti; yoksa boş metin.</returns>
    [JSExport]
    public static string LastSeason()
    {
        SeasonRecapView? recap = session.GetLastSeason();
        return recap == null ? string.Empty : Write(json =>
        {
            json.WriteNumber("number", recap.Number);
            json.WriteNumber("rank", recap.Rank);
            json.WriteNumber("traders", recap.TraderCount);
            json.WriteNumber("points", recap.Points);
            json.WriteString("bestProduct", recap.BestProductId);
            json.WriteNumber("bestQuantity", recap.BestQuantity);
            json.WriteNumber("bestProfit", recap.BestProfit);
            json.WriteNumber("given", recap.GoodsGiven);
            json.WriteNumber("orders", recap.OrdersDelivered);
            json.WriteString("dreams", string.Join(' ', recap.CompletedDreamIds));
            json.WriteNumber("lostMoney", recap.ResetBalance);
            json.WriteNumber("lostGoods", recap.ResetGoods);
            json.WriteNumber("places", recap.KeptPlaces);
            json.WriteNumber("followers", recap.KeptFollowers);
            json.WriteNumber("treasures", recap.KeptTreasures);
        });
    }

    private static void Open(EconomyGameSession opened, InboxState? messages, int face, bool reducedMotion, bool isTutorialSkipped)
    {
        session = opened;
        inbox = new Inbox(messages);
        playerFace = Math.Clamp(face, 0, Portraits.PlayerFaceCount - 1);
        companions = new CompanionStage { ReducedMotion = reducedMotion };
        tutorial = new TutorialRunner(companions, new MemoryProgress(), FeedLessons.FirstMinutes);
        session.NoticeRaised += OnNotice;
        session.SocialRaised += OnSocialNotice;
        session.Changed += OnChanged;
        inbox.Update(session.Current);
        if (!isTutorialSkipped)
        {
            tutorial.Start();
        }
    }

    /// <returns>Ekran verisi değiştiyse true.</returns>
    [JSExport]
    public static bool Update(double seconds, bool isMarketPaused, bool isTalkPaused)
    {
        if (!isMarketPaused)
        {
            session.Tick(TimeSpan.FromSeconds(seconds));
        }

        if (!isTalkPaused)
        {
            companions.Update((float)seconds);
            tutorial.Update((float)seconds);
        }

        bool changed = hasChanged;
        hasChanged = false;
        return changed;
    }

    // ---------------------------------------------------------------- oyuncunun işlemleri

    /// <returns>Başında + ya da - olan bildirim metni.</returns>
    [JSExport]
    public static string Act(string action, string id, int quantity, string priceText)
    {
        decimal price = 0m;
        if (action is "list" or "offer" && !YawaFormat.TryParsePrice(priceText, out price))
        {
            return Reject("Fiyatı tam sayı yaz, örneğin 125.");
        }

        string productId = session.Current.Listings.FirstOrDefault(item => item.Id == id)?.ProductId ?? id;
        bool wasFollowed = session.Current.Traders.Any(trader => trader.Id == id && trader.IsFollowed);

        // Yerel ekonomi hemen yanıtlar; görev her zaman bitmiş gelir.
        Task<ActionResult> task = action switch
        {
            "restock" => session.RestockAsync(id, quantity),
            "buy" => session.BuyAsync(id, quantity),
            "list" => session.CreateListingAsync(id, quantity, price),
            "cancel" => session.CancelListingAsync(id),
            "order" => session.CompleteOrderAsync(id),
            "follow" => session.ToggleFollowAsync(id),
            "offer" => session.MakeOfferAsync(id, quantity, price),
            "accept" => session.AnswerOfferAsync(id, true),
            "reject" => session.AnswerOfferAsync(id, false),
            "withdraw" => session.WithdrawOfferAsync(id),
            "use" => session.UsePlaceAsync(id.Split(':')[0], id.Split(':')[^1]),
            "give" => session.ContributeAsync(id.Split(':')[0], id.Split(':')[^1], quantity),
            _ => throw new ArgumentException($"Bilinmeyen işlem: {action}", nameof(action)),
        };
        if (!task.Result.IsSuccess)
        {
            return Reject(task.Result.Message);
        }

        switch (action)
        {
            case "accept":
                inbox.Resolve(id, DealState.Accepted);
                break;
            case "reject":
                inbox.Resolve(id, DealState.Rejected);
                break;
            case "withdraw":
                inbox.Resolve(id, DealState.Withdrawn);
                break;
            case "restock":
            case "buy":
                companions.Raise(CompanionEvent.Purchased, CompanionCues.ForProduct(session.Current, productId));
                tutorial.Notify(TutorialTrigger.ItemPurchased);
                break;
            case "list":
                CompanionEvent listed = CompanionCues.FromListing(session, productId, out EventDetails details);
                companions.Raise(listed, details);
                tutorial.Notify(TutorialTrigger.ListingCreated);
                break;
            case "order":
                companions.Raise(CompanionEvent.OrderCompleted);
                break;
            case "follow" when !wasFollowed:
                companions.Raise(CompanionEvent.FollowedSomeone);
                break;
        }

        inbox.Update(session.Current);
        hasChanged = true;
        return "+" + task.Result.Message;
    }

    [JSExport]
    public static string Comment(string listingId, string text, string replyToId) =>
        Describe(session.CommentAsync(listingId, text, replyToId.Length == 0 ? null : replyToId).Result);

    /// <summary>Satıcıya mesajdan soru sorar. Soru ekonomide yorumdur; yanıtı yine mesaja düşer.</summary>
    [JSExport]
    public static string Ask(string listingId, string text)
    {
        ListingView? listing = session.Current.Listings.FirstOrDefault(item => item.Id == listingId);
        ActionResult result = session.CommentAsync(listingId, text, null).Result;
        CommentView? question = session.Current.Comments.LastOrDefault(comment => comment.IsMine && comment.ListingId == listingId);
        if (!result.IsSuccess || listing == null || question == null)
        {
            return Reject(result.Message);
        }

        inbox.AddQuestion(listing.SellerName, question.Id, question.Text);
        return "+";
    }

    [JSExport]
    public static void MarkRead(string person) => inbox.MarkRead(person);

    [JSExport]
    public static void MarkActivitiesRead() => inbox.MarkActivitiesRead();

    [JSExport]
    public static string ToHandle(string name) => PostWriter.ToHandle(name);

    /// <summary>Bir oyun gününün gerçek süresi; ekranda "gün" kelimesini açıklamak için.</summary>
    [JSExport]
    public static int MinutesPerDay() => (int)Math.Round(EconomyGameSession.RealTimePerHour.TotalMinutes * 24d);

    [JSExport]
    public static int PlayerFaceCount() => Portraits.PlayerFaceCount;

    [JSExport]
    public static string CreateBrand(string brandName, string productName, string priceText)
    {
        // Okunamayan fiyat 0 kalır ve BrandRequest tarafından reddedilir.
        YawaFormat.TryParsePrice(priceText, out decimal price);
        if (!BrandRequest.TryCreate(brandName, productName, price, out BrandRequest? request, out string error) || request == null)
        {
            return "-" + error;
        }

        ActionResult result = session.CreateBrandAsync(request).Result;
        if (result.IsSuccess)
        {
            companions.Raise(CompanionEvent.BrandCreated, new EventDetails().With(Slot.Brand, request.BrandName));
        }

        return Describe(result);
    }

    [JSExport]
    public static string Quote(string productId, int quantity, string priceText)
    {
        if (!YawaFormat.TryParsePrice(priceText, out decimal price))
        {
            return "?|Fiyatı tam sayı yaz, örneğin 125.|";
        }

        ListingQuote quote = session.GetListingQuote(productId, quantity, price);
        string profit = quote.Profit < 0m
            ? $"-|Satılırsa {YawaFormat.Money(-quote.Profit)} zarar edersin."
            : $"+|Satılırsa {YawaFormat.Money(quote.Profit)} kazanırsın.";
        return $"{profit}|{(int)quote.Outlook}|{YawaFormat.Money(quote.Fee)}";
    }

    // ---------------------------------------------------------------- haber ve sözler

    [JSExport]
    public static string TakeNotice() => Notices.TryDequeue(out string? notice) ? notice : string.Empty;

    /// <summary>Konuşan, adı, görünen söz, sözün tamamı, dokunuş beklediği ve öğreticinin gösterdiği yerler.</summary>
    [JSExport]
    public static string Talk()
    {
        DialogueLine? line = companions.Line;
        if (line == null)
        {
            return string.Empty;
        }

        int letters = Math.Min(line.Text.Length, Math.Max(0, companions.VisibleLetters));
        return Write(json =>
        {
            json.WriteString("who", line.Speaker.ToString().ToLowerInvariant());
            json.WriteString("name", CharacterDefinition.Get(line.Speaker).DisplayName);
            json.WriteString("shown", line.Text[..letters]);
            json.WriteString("text", line.Text);
            json.WriteBoolean("next", companions.ShowsNext && line.Waits);
            json.WriteBoolean("lesson", tutorial.IsRunning);
            json.WriteString("targets", string.Join(' ', tutorial.Current?.Targets ?? Array.Empty<string>()));
        });
    }

    [JSExport]
    public static void TapTalk() => companions.Tap();

    [JSExport]
    public static void Poke() => companions.Raise(CompanionEvent.Poked);

    [JSExport]
    public static bool IsTutorialRunning() => tutorial.IsRunning;

    [JSExport]
    public static void SkipTutorial() => tutorial.Skip();

    [JSExport]
    public static void NotifyTutorial(string trigger) => tutorial.Notify(Enum.Parse<TutorialTrigger>(trigger));

    // ---------------------------------------------------------------- Bağla Sat

    [JSExport]
    public static void LinkStart()
    {
        link = new LinkGame(session.Current.SideGame.Seed);
        LinkMoves.Clear();
    }

    [JSExport]
    public static string LinkState() => link == null ? string.Empty : Write(json =>
    {
        json.WriteString("board", string.Join(' ', link.Board));
        json.WriteString("orders", string.Join(' ', link.Orders.Select(order => $"{order.Kind}:{order.Needed}:{order.Left}")));
        json.WriteNumber("moves", link.MovesLeft);
        json.WriteBoolean("won", link.IsWon);
        json.WriteBoolean("over", link.IsFinished);
        json.WriteString("hint", string.Join(' ', link.FindMove() ?? Array.Empty<int>()));
    });

    [JSExport]
    public static bool LinkCanExtend(int[] chain, int cell) => link != null && link.CanExtend(chain, cell);

    [JSExport]
    public static bool LinkPlay(int[] chain)
    {
        if (link == null || !link.TryPlay(chain))
        {
            return false;
        }

        LinkMoves.Add(chain);
        return true;
    }

    [JSExport]
    public static string LinkFinish() => Describe(session.FinishSideGameAsync(LinkMoves).Result);

    // ---------------------------------------------------------------- modeller ve sesler

    /// <summary>Köşe başına dokuz sayı: yer, yüzey yönü, renk.</summary>
    [JSExport]
    public static byte[] Model(string name)
    {
        MeshSketch sketch = name.StartsWith(PLAYER_FACE, StringComparison.Ordinal) ? Portraits.DrawPlayer(int.Parse(name[PLAYER_FACE.Length..], CultureInfo.InvariantCulture))
            : name.StartsWith(TOWN_FACE, StringComparison.Ordinal) ? Portraits.DrawTownsperson(name[TOWN_FACE.Length..])
            : name.StartsWith(TRADER_FACE, StringComparison.Ordinal) ? Portraits.DrawTrader(name[TRADER_FACE.Length..])
            : TownModels.Draw(name);
        var data = new float[sketch.Positions.Count * FLOATS_PER_VERTEX];
        for (int i = 0, k = 0; i < sketch.Positions.Count; i++)
        {
            Vector3 position = sketch.Positions[i], normal = sketch.Normals[i];
            int color = sketch.Colors[i];
            data[k++] = position.X;
            data[k++] = position.Y;
            data[k++] = position.Z;
            data[k++] = normal.X;
            data[k++] = normal.Y;
            data[k++] = normal.Z;
            data[k++] = ((color >> 16) & 0xFF) / COLOR_MAX;
            data[k++] = ((color >> 8) & 0xFF) / COLOR_MAX;
            data[k++] = (color & 0xFF) / COLOR_MAX;
        }

        return MemoryMarshal.AsBytes<float>(data).ToArray();
    }

    [JSExport]
    public static string SoundNames() => string.Join(' ', Enum.GetNames<SoundCue>());

    [JSExport]
    public static byte[] Sound(int index) => MemoryMarshal.AsBytes<float>(SoundBank.Render((SoundCue)index)).ToArray();

    // ---------------------------------------------------------------- ekran verisi

    [JSExport]
    public static string Snapshot()
    {
        GameSnapshot now = session.Current;
        return Write(json =>
        {
            json.WriteString("player", now.PlayerName);
            json.WriteNumber("face", playerFace);
            json.WriteBoolean("named", now.PlayerName != NAMELESS);
            json.WriteBoolean("settled", Unfolding.IsSettled(now));
            json.WriteBoolean("showsCase", Unfolding.IsShowcaseShown(now));
            json.WriteBoolean("showsBrand", Unfolding.IsBrandShown(now));
            WriteStep(json, NextStep.Choose(now));
            json.WriteNumber("balance", now.Balance);
            json.WriteNumber("assets", now.TotalAssets);
            json.WriteNumber("storageValue", now.InventoryValue);
            json.WriteNumber("followers", now.FollowerCount);
            json.WriteNumber("storeUsed", now.Storage.Used);
            json.WriteNumber("storeRoom", now.Storage.Capacity);
            json.WriteNumber("storeGrowth", now.Storage.PerBuilding);
            json.WriteNumber("tradePoints", now.Points.Trade);
            json.WriteNumber("giftPoints", now.Points.Donation);
            json.WriteNumber("orderPoints", now.Points.Orders);
            WriteSeason(json, now);
            WriteProducts(json, now);
            WriteSocial(json, now);
            WriteList(json, "inventory", now.Inventory, item =>
            {
                json.WriteString("id", item.ProductId);
                json.WriteNumber("quantity", item.Quantity);
                json.WriteNumber("cost", item.AverageCost);
                json.WriteNumber("suggested", PriceAdvice.Suggest(now.FindProduct(item.ProductId)?.CurrentPrice ?? 0m, item.AverageCost));
            });
            WriteList(json, "orders", now.Orders, order =>
            {
                json.WriteString("id", order.Id);
                json.WriteString("product", order.ProductId);
                json.WriteNumber("quantity", order.Quantity);
                json.WriteString("customer", PostWriter.ChooseCustomer(order));
                json.WriteNumber("reward", order.Reward);
                json.WriteBoolean("done", order.IsCompleted);
            });
            WriteDreams(json, now);
            WriteList(json, "rumors", now.Rumors, rumor =>
            {
                json.WriteString("id", rumor.Id);
                json.WriteString("text", rumor.Text);
                json.WriteString("product", rumor.ProductId);
                json.WriteString("source", rumor.SourceName);
                json.WriteNumber("odds", rumor.ReliabilityPercent);
                json.WriteNumber("hours", rumor.HoursLeft);
                json.WriteNumber("trend", rumor.Trend == PriceTrend.Rising ? 1 : -1);
            });
            WriteList(json, "news", now.News, news =>
            {
                json.WriteString("text", news.Headline);
                json.WriteString("product", news.ProductId);
                json.WriteNumber("trend", news.Trend == PriceTrend.Rising ? 1 : news.Trend == PriceTrend.Falling ? -1 : 0);
            });
        });
    }

    private static void WriteStep(Utf8JsonWriter json, NextStep step)
    {
        json.WriteStartObject("step");
        json.WriteString("kind", step.Kind.ToString());
        json.WriteString("dream", step.DreamId);
        json.WriteString("product", step.ProductId);
        json.WriteNumber("quantity", step.Quantity);
        json.WriteNumber("cost", step.Cost);
        json.WriteString("target", step.TargetId);
        json.WriteEndObject();
    }

    private static void WriteDreams(Utf8JsonWriter json, GameSnapshot now) => WriteList(json, "dreams", now.Dreams, dream =>
    {
        TownStory story = TownStory.Get(dream.Id);
        json.WriteString("id", dream.Id);
        json.WriteString("person", dream.PersonName);
        json.WriteString("place", dream.PlaceName);
        json.WriteString("model", story.PlaceId);
        json.WriteString("wish", story.Wish);
        json.WriteString("thanks", story.Thanks);
        json.WriteString("home", dream.PlaceDreamId);
        json.WriteString("title", story.Title);
        json.WriteString("prop", story.Prop);
        json.WriteNumber("points", dream.Points);
        WriteWork(json, now, dream.Work);
        WriteList(json, "deeds", dream.Deeds, deed =>
        {
            json.WriteString("kind", deed.Kind.ToString());
            json.WriteString("product", deed.ProductId);
            json.WriteNumber("target", deed.Target);
            json.WriteNumber("done", deed.Done);
        });
        json.WriteNumber("progress", dream.Progress);
        json.WriteBoolean("open", dream.IsOpen);
        json.WriteBoolean("done", dream.IsCompleted);
        WriteNeeds(json, dream);
    });

    private static void WriteWork(Utf8JsonWriter json, GameSnapshot now, WorkView work)
    {
        json.WriteStartObject("work");
        json.WriteString("kind", work.Kind.ToString());
        json.WriteNumber("left", work.UsesLeft);
        json.WriteBoolean("ready", work.UsesLeft > 0 && NextStep.CanWork(now, work));
        json.WriteNumber("amount", work.Amount);
        json.WriteNumber("cost", work.Cost);
        json.WriteNumber("hours", work.HoursLeft);
        WriteList(json, "choices", work.Choices, choice =>
        {
            json.WriteString("product", choice.ProductId);
            json.WriteNumber("quantity", choice.Quantity);
            json.WriteNumber("before", choice.Before);
            json.WriteNumber("after", choice.After);
        });
        json.WriteEndObject();
    }

    private static void WriteNeeds(Utf8JsonWriter json, DreamView dream) => WriteList(json, "needs", dream.Needs, need =>
    {
        json.WriteString("product", need.ProductId);
        json.WriteNumber("needed", need.Needed);
        json.WriteNumber("given", need.Given);
    });

    private static void WriteSeason(Utf8JsonWriter json, GameSnapshot now)
    {
        json.WriteNumber("season", now.Season.Number);
        json.WriteNumber("day", now.Season.Day);
        json.WriteNumber("dayCount", now.Season.DayCount);
        json.WriteString("countdown", YawaFormat.GameCountdown(now.Season.Remaining));
        json.WriteNumber("progress", now.Season.Progress);
        json.WriteBoolean("showcase", now.Season.IsShowcaseOpen);
        json.WriteNumber("brandNeed", now.BrandTerms.RequiredBalance);
        json.WriteNumber("brandCost", now.BrandTerms.Cost);
        json.WriteNumber("brandMin", now.BrandTerms.MinPrice);
        json.WriteNumber("brandMax", now.BrandTerms.MaxPrice);
        json.WriteNumber("linkLeft", now.SideGame.RemainingReward);
        json.WriteNumber("linkLimit", now.SideGame.DailyLimit);
    }

    private static void WriteProducts(Utf8JsonWriter json, GameSnapshot now) => WriteList(json, "products", now.Products, product =>
    {
        json.WriteString("id", product.Id);
        json.WriteString("name", product.Name);
        json.WriteString("kind", product.Kind.ToString());
        json.WriteNumber("tier", (int)ItemTiers.Get(product.Id, product.Kind));
        json.WriteNumber("price", product.CurrentPrice);
        json.WriteNumber("change", product.ChangeRatio);
        json.WriteNumber("supply", product.MarketSupply);
        json.WriteNumber("demand", product.DailyDemand);
        json.WriteNumber("owned", now.GetQuantity(product.Id));
        json.WriteBoolean("near", Unfolding.IsNear(now, product));
        json.WriteNumber("space", product.Space);
        json.WriteNumber("sourcePrice", product.Supply?.UnitPrice ?? 0m);
        json.WriteNumber("sourceLeft", product.Supply?.RemainingQuantity ?? -1);
        json.WriteStartArray("history");
        foreach (decimal price in product.PriceHistory)
        {
            json.WriteNumberValue(price);
        }

        json.WriteEndArray();
    });

    private static void WriteSocial(Utf8JsonWriter json, GameSnapshot now)
    {
        WriteList(json, "listings", now.Listings.OrderBy(listing => listing.UnitPrice), listing =>
        {
            json.WriteString("id", listing.Id);
            json.WriteString("product", listing.ProductId);
            json.WriteString("seller", listing.SellerName);
            json.WriteNumber("quantity", listing.Quantity);
            json.WriteNumber("price", listing.UnitPrice);
            json.WriteBoolean("mine", listing.IsMine);
            json.WriteNumber("age", listing.HoursOld);
            ProductView? product = now.FindProduct(listing.ProductId);
            json.WriteNumber("likes", product == null ? 0 : PostWriter.CountLikes(listing, product));
            json.WriteString("words", product == null ? string.Empty : PostWriter.Describe(listing, product));
        });
        WriteList(json, "offers", now.Offers, offer =>
        {
            json.WriteString("id", offer.Id);
            json.WriteString("listing", offer.ListingId);
            json.WriteString("product", offer.ProductId);
            json.WriteString("buyer", offer.BuyerName);
            json.WriteString("seller", offer.SellerName);
            json.WriteNumber("quantity", offer.Quantity);
            json.WriteNumber("price", offer.UnitPrice);
            json.WriteNumber("total", offer.Total);
            json.WriteBoolean("mine", offer.IsMine);
            json.WriteNumber("hours", offer.HoursLeft);
        });
        WriteList(json, "comments", now.Comments.Where(comment => !inbox.IsPrivate(comment)), comment =>
        {
            json.WriteString("id", comment.Id);
            json.WriteString("listing", comment.ListingId);
            json.WriteString("author", comment.AuthorName);
            json.WriteString("text", comment.Text);
            json.WriteString("reply", comment.ReplyToId);
            json.WriteBoolean("mine", comment.IsMine);
        });
        WriteList(json, "traders", now.Traders, trader =>
        {
            json.WriteString("id", trader.Id);
            json.WriteString("name", trader.Name);
            json.WriteString("mood", PostWriter.DescribeWhereabouts(trader.Name));
            json.WriteNumber("assets", trader.TotalAssets);
            json.WriteNumber("points", trader.Points);
            json.WriteBoolean("me", trader.IsMe);
            json.WriteBoolean("followed", trader.IsFollowed);
            json.WriteBoolean("follower", trader.IsFollower);
            json.WriteBoolean("typing", inbox.IsTyping(trader.Name));
        });
        WriteList(json, "messages", inbox.State.Messages, message =>
        {
            json.WriteString("person", message.Person);
            json.WriteBoolean("mine", message.IsMine);
            json.WriteString("text", message.Text);
            json.WriteString("offer", message.OfferId);
            json.WriteString("product", message.ProductId);
            json.WriteNumber("quantity", message.Quantity);
            json.WriteNumber("price", message.UnitPrice);
            json.WriteString("state", message.State.ToString());
            json.WriteBoolean("unread", !message.IsMine && !message.IsRead);
        });
        WriteList(json, "activities", inbox.State.Activities, entry =>
        {
            json.WriteString("kind", entry.Kind);
            json.WriteString("text", entry.Text);
            json.WriteString("person", entry.Person);
            json.WriteString("product", entry.ProductId);
            json.WriteBoolean("unread", !entry.IsRead);
        });
        json.WriteNumber("unreadMessages", inbox.UnreadMessages);
        json.WriteNumber("unreadActivities", inbox.UnreadActivities);
    }

    // ---------------------------------------------------------------- iç işler

    private static void OnChanged()
    {
        hasChanged = true;
        inbox.Update(session.Current);
        SeasonView season = session.Current.Season;
        if (season.IsShowcaseOpen && !wasShowcaseOpen)
        {
            companions.Raise(CompanionEvent.SeasonEnding, new EventDetails().With(Slot.Days, Math.Ceiling(season.Remaining.TotalDays)));
        }
        else if (++quietHours >= QUIET_HOURS_BEFORE_TIP)
        {
            companions.Raise(CompanionEvent.IdleTip);
        }

        wasShowcaseOpen = season.IsShowcaseOpen;
    }

    private static void OnNotice(SessionNotice notice)
    {
        if (!Unfolding.IsWorthTelling(session.Current, notice))
        {
            return;
        }

        quietHours = 0;
        companions.Raise(CompanionCues.FromNotice(notice, session.Current, out EventDetails details), details);
        if (notice.Kind is SessionNoticeKind.SoldWithProfit or SessionNoticeKind.SoldWithLoss)
        {
            tutorial.Notify(TutorialTrigger.ItemSold);
        }

        inbox.AddActivity(notice.Kind.ToString(), notice.Message, notice.PersonName, notice.ProductId);
        Enqueue(notice.Kind.ToString(), notice.Message, notice.ProductId, notice.PersonName, notice.Amount);
    }

    private static void OnSocialNotice(SocialNotice notice)
    {
        quietHours = 0;
        inbox.Note(notice);
        hasChanged = true;
        if (notice.Kind == SocialNoticeKind.OfferReceived)
        {
            companions.Raise(CompanionEvent.OfferReceived, CompanionCues.ForOffer(notice, session.Current));
        }
        else if (notice.Kind is SocialNoticeKind.CommentReceived or SocialNoticeKind.BargainListed)
        {
            // Teklifler sohbette görünür; bildirimler sayfası onları tekrarlamaz.
            inbox.AddActivity(notice.Kind.ToString(), notice.Message, notice.PersonName, notice.ProductId);
        }

        Enqueue(notice.Kind.ToString(), notice.Message, notice.ProductId, notice.PersonName, notice.Amount);
    }

    private static void Enqueue(string kind, string message, string productId, string personName, decimal amount) => Notices.Enqueue(Write(json =>
    {
        json.WriteString("kind", kind);
        json.WriteString("text", message);
        json.WriteString("product", productId);
        json.WriteString("person", personName);
        json.WriteNumber("amount", amount);
    }));

    private static string Describe(ActionResult result) => result.IsSuccess ? "+" + result.Message : Reject(result.Message);

    private static string Reject(string message)
    {
        companions.React(Reaction.Reject);
        return "-" + message;
    }

    private static string Write(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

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

    /// <summary>Yarıda bırakılan öğretici baştan başlar.</summary>
    private sealed class MemoryProgress : ITutorialProgress
    {
        public int NextStep { get; set; }
    }
}
