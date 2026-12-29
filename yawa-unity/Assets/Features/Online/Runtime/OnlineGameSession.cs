using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Yawa.Online.Wire;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Online
{
    /// <summary>
    /// Ekranların beklediği oturumun çevrimiçi hali. Hiçbir kuralı kendisi işletmez: komutu sunucuya
    /// yollar, sonucu sunucunun görüntüsünden okur. Unity'de ana iş parçacığından kullanılır.
    /// </summary>
    public sealed class OnlineGameSession : IGameSession, IOnlineMarket, IDisposable
    {
        /// <summary>Başka oyuncuların yaptıkları en geç bu sürede görünür.</summary>
        public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(12);

        private const string CommandFunction = "yawa_command";
        private const string SnapshotFunction = "yawa_snapshot";

        private readonly SupabaseClient client;
        private readonly SemaphoreSlim refreshGate = new SemaphoreSlim(1, 1);
        private MarketSettings settings;
        private Task pollTask = Task.CompletedTask;

        // İlk Tick hemen yoklar; oyuncu yokken olanlar açılışta gösterilir.
        private TimeSpan sinceLastPoll = PollInterval;
        private bool isDisposed;

        private OnlineGameSession(SupabaseClient client, SnapshotReply firstReply)
        {
            this.client = client;
            settings = firstReply.Settings;
            Current = OnlineSnapshotFactory.CreateGame(firstReply);
            Online = OnlineSnapshotFactory.CreateOnline(firstReply);
        }

        public event Action? Changed;

        public event Action<SessionNotice>? NoticeRaised;

        public event Action<SocialNotice>? SocialRaised;

        public event Action? ConnectionChanged;

        public GameSnapshot Current { get; private set; }

        public OnlineSnapshot Online { get; private set; }

        public OnlineProblem? Problem { get; private set; }

        /// <summary>
        /// Pazara bağlanır. Yeni oyuncuda önce ad ister; ad verilince misafir hesap açılır.
        /// </summary>
        public static async Task<ConnectResult> ConnectAsync(SupabaseClient client, string? playerName = null)
        {
            try
            {
                if (client.Account == null)
                {
                    if (playerName == null)
                    {
                        return ConnectResult.NeedsName(string.Empty);
                    }

                    await client.SignInAsync();
                }

                SnapshotReply reply = await FetchAsync(client);
                if (!reply.Registered)
                {
                    if (playerName == null)
                    {
                        return ConnectResult.NeedsName(string.Empty);
                    }

                    CommandReply registration = Parse<CommandReply>(await client.CallAsync("yawa_register", new { p_name = playerName }));
                    if (!registration.Ok)
                    {
                        return registration.Error == "NotSignedIn"
                            ? ConnectResult.Failed(OnlineProblem.SessionLost)
                            : ConnectResult.NeedsName(OnlineMessages.Describe(registration.Error));
                    }

                    reply = await FetchAsync(client);
                }

                if (client.Account?.LastEventId == null)
                {
                    client.RememberEvent(reply.LastEventId);
                }

                var session = new OnlineGameSession(client, reply);
                if (reply.NeedsCheckIn)
                {
                    await session.CheckInAsync();
                }

                return ConnectResult.Connected(session);
            }
            catch (OnlineException exception)
            {
                return ConnectResult.Failed(exception.Problem);
            }
        }

        public Task<ActionResult> BuyAsync(string listingId, int quantity)
        {
            string productName = GetProductName(FindListing(listingId)?.ProductId);
            return RunAsync("buy", new { listingId, quantity }, _ => $"{quantity} {productName} depona girdi.");
        }

        public Task<ActionResult> RestockAsync(string productId, int quantity) => RunAsync(
            "restock",
            new { productId, quantity },
            reply => $"{quantity} {GetProductName(productId)} depona girdi, {YawaFormat.Money(reply.Amount)} ödedin.");

        public Task<ActionResult> CreateListingAsync(string productId, int quantity, decimal unitPrice) => RunAsync(
            "create_listing",
            new { productId, quantity, unitPrice },
            _ => $"{quantity} {GetProductName(productId)} tezgâhta.",
            error => DescribePriceProblem(error, productId));

        public Task<ActionResult> CancelListingAsync(string listingId) =>
            RunAsync("cancel_listing", new { listingId }, _ => "İlan geri çekildi, mal depoda.");

        public Task<ActionResult> CompleteOrderAsync(string orderId) =>
            RunAsync("complete_order", new { orderId }, reply => $"Sipariş teslim! {YawaFormat.Money(reply.Amount)} kazandın.");

        public Task<ActionResult> CreateBrandAsync(BrandRequest request) => RunAsync(
            "create_brand",
            new { brandName = request.BrandName, productName = request.ProductName, basePrice = request.BasePrice },
            _ => $"{request.BrandName} artık senin markan!",
            error => error == "InvalidPrice"
                ? $"Taban fiyat {YawaFormat.Amount(settings.MinBrandPrice)} ile {YawaFormat.Money(settings.MaxBrandPrice)} arasında olmalı."
                : null);

        public Task<ActionResult> ToggleFollowAsync(string traderId)
        {
            TraderView? trader = Current.Traders.FirstOrDefault(candidate => candidate.Id == traderId);
            bool isFollowing = !(trader?.IsFollowed ?? false);
            string name = trader?.Name ?? "Tüccar";
            return RunAsync(
                "follow",
                new { traderId, on = isFollowing },
                _ => isFollowing ? $"{name} takipte." : $"{name} takipten çıktı.");
        }

        public Task<ActionResult> MakeOfferAsync(string listingId, int quantity, decimal unitPrice)
        {
            ListingView? listing = FindListing(listingId);
            return RunAsync(
                "make_offer",
                new { listingId, quantity, unitPrice },
                _ => "Teklifin gitti.",
                error => error == "InvalidPrice" && listing != null
                    ? $"Teklif {YawaFormat.Amount(Round(listing.UnitPrice * settings.MinOfferRatio))} ile {YawaFormat.Money(listing.UnitPrice)} arasında olmalı."
                    : null);
        }

        public Task<ActionResult> AnswerOfferAsync(string offerId, bool isAccepted) => RunAsync(
            "answer_offer",
            new { offerId, accept = isAccepted },
            reply => isAccepted ? $"Anlaştınız! {YawaFormat.Money(reply.Amount)} kasada." : "Teklifi geri çevirdin.");

        public Task<ActionResult> WithdrawOfferAsync(string offerId) =>
            RunAsync("withdraw_offer", new { offerId }, _ => "Teklifini geri çektin.");

        public Task<ActionResult> CommentAsync(string listingId, string text, string? replyToId = null) =>
            RunAsync("comment", new { listingId, text, replyToId }, _ => "Yorumun yazıldı.");

        /// <summary>Tutar gönderilmez: sunucu hamleleri kendi verdiği tohumla baştan oynatıp ödülü kendisi hesaplar.</summary>
        public Task<ActionResult> FinishSideGameAsync(IReadOnlyList<IReadOnlyList<int>> moves) => RunAsync(
            "side_game",
            new { moves },
            reply => reply.Amount > 0m
                ? $"{YawaFormat.Money(reply.Amount)} harçlık kazandın."
                : "Güzel oyundu! Bugünkü harçlığın dolmuştu.");

        public Task<ActionResult> DeleteCommentAsync(string commentId) =>
            RunAsync("delete_comment", new { commentId }, _ => "Yorum silindi.");

        public Task<ActionResult> ReportCommentAsync(string commentId) =>
            RunAsync("report_comment", new { commentId }, _ => "Teşekkürler, bildirimin alındı.");

        public Task<ActionResult> SetBlockedAsync(string traderId, bool isBlocked) => RunAsync(
            "block",
            new { traderId, on = isBlocked },
            _ => isBlocked ? "Tüccar engellendi." : "Engel kaldırıldı.");

        public async Task<ActionResult> DeleteAccountAsync()
        {
            try
            {
                CommandReply reply = Parse<CommandReply>(await client.CallAsync("yawa_delete_account", new { }));
                if (!reply.Ok)
                {
                    return ActionResult.Failure(OnlineMessages.Describe(reply.Error));
                }

                client.Forget();
                SetProblem(OnlineProblem.SessionLost);
                return ActionResult.Success("Hesabın ve bütün verilerin silindi.");
            }
            catch (OnlineException exception)
            {
                SetProblem(exception.Problem);
                return ActionResult.Failure(OnlineMessages.Describe(exception.Problem));
            }
        }

        public ListingQuote GetListingQuote(string productId, int quantity, decimal unitPrice)
        {
            ProductView product = Current.FindProduct(productId)
                ?? throw new ArgumentException($"Bilinmeyen ürün: {productId}", nameof(productId));
            decimal unitCost = Current.Inventory.FirstOrDefault(item => item.ProductId == productId)?.AverageCost ?? 0m;
            decimal fee = Math.Min(Current.Balance, Math.Max(settings.MinListingFee, Round(quantity * unitPrice * settings.ListingFeeRate)));
            decimal priceRatio = unitPrice / product.CurrentPrice;
            SaleOutlook outlook = priceRatio <= settings.AlwaysBuyPriceRatio ? SaleOutlook.Quick
                : priceRatio < settings.NeverBuyPriceRatio ? SaleOutlook.Slow
                : SaleOutlook.Unlikely;
            return new ListingQuote(fee, Round(((unitPrice - unitCost) * quantity) - fee), outlook);
        }

        /// <summary>Süre dolunca görüntüyü arka planda yeniler. Uykudan dönüşte hemen yeniler.</summary>
        public void Tick(TimeSpan elapsed)
        {
            if (pollTask.IsFaulted)
            {
                // Haberi dinleyen ekranın hatası kaybolmasın, Unity günlüğüne düşsün.
                Task failed = pollTask;
                pollTask = Task.CompletedTask;
                failed.GetAwaiter().GetResult();
            }

            sinceLastPoll += elapsed;
            if (sinceLastPoll < PollInterval || !pollTask.IsCompleted || isDisposed || Problem == OnlineProblem.SessionLost)
            {
                return;
            }

            sinceLastPoll = TimeSpan.Zero;
            pollTask = RefreshAsync();
        }

        /// <summary>Görüntüyü şimdi yeniler. Sorun olursa <see cref="Problem"/> dolar, istisna çıkmaz.</summary>
        public async Task RefreshAsync()
        {
            // Sırayla: komuttan önce yola çıkmış eski bir görüntü, komuttan sonrakinin üstüne yazılamaz.
            await refreshGate.WaitAsync();
            SnapshotReply reply;
            try
            {
                reply = await FetchAsync(client);
                if (!reply.Registered)
                {
                    throw new OnlineException(OnlineProblem.SessionLost, "Tüccar bulunamadı.");
                }

                settings = reply.Settings;
                Current = OnlineSnapshotFactory.CreateGame(reply);
                Online = OnlineSnapshotFactory.CreateOnline(reply);
                client.RememberEvent(reply.LastEventId);
            }
            catch (OnlineException exception)
            {
                SetProblem(exception.Problem);
                return;
            }
            finally
            {
                refreshGate.Release();
            }

            if (isDisposed)
            {
                return;
            }

            SetProblem(null);
            Changed?.Invoke();
            foreach (SessionNotice notice in OnlineNoticeFactory.CreateGameNotices(reply.Events, Current).ToList())
            {
                NoticeRaised?.Invoke(notice);
            }

            foreach (SocialNotice notice in OnlineNoticeFactory.CreateSocialNotices(reply.Events, Current).ToList())
            {
                SocialRaised?.Invoke(notice);
            }

            // Gece yarısı geçtiyse yeni günün siparişleri istenir.
            if (reply.NeedsCheckIn)
            {
                await CheckInAsync();
            }
        }

        public void Dispose()
        {
            isDisposed = true;
            client.Dispose();
        }

        private static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

        private static async Task<SnapshotReply> FetchAsync(SupabaseClient client)
        {
            SnapshotReply reply = Parse<SnapshotReply>(
                await client.CallAsync(SnapshotFunction, new { p_after_event = client.Account?.LastEventId }));
            if (!reply.Ok)
            {
                throw new OnlineException(OnlineProblem.SessionLost, reply.Error);
            }

            return reply;
        }

        private static T Parse<T>(string json)
            where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(json, WireJson.Settings)
                    ?? throw new OnlineException(OnlineProblem.ServerError, "Sunucu boş yanıt verdi.");
            }
            catch (JsonException exception)
            {
                throw new OnlineException(OnlineProblem.ServerError, "Sunucu yanıtı okunamadı.", exception);
            }
        }

        private Task<CommandReply> SendCommandAsync(string command, object arguments) => ParseCommandAsync(client.CallAsync(
            CommandFunction,
            new { p_request_id = Guid.NewGuid(), p_command = command, p_args = arguments }));

        private static async Task<CommandReply> ParseCommandAsync(Task<string> call) => Parse<CommandReply>(await call);

        private async Task CheckInAsync()
        {
            try
            {
                CommandReply reply = await SendCommandAsync("check_in", new { });

                // Sezon kapanırken gün başlatılamaz; sonraki yoklama yeniden dener.
                if (reply.Ok)
                {
                    await RefreshAsync();
                }
            }
            catch (OnlineException exception)
            {
                SetProblem(exception.Problem);
            }
        }

        private async Task<ActionResult> RunAsync(
            string command,
            object arguments,
            Func<CommandReply, string> describeSuccess,
            Func<string, string?>? describeFailure = null)
        {
            CommandReply reply;
            try
            {
                reply = await SendCommandAsync(command, arguments);
            }
            catch (OnlineException exception)
            {
                SetProblem(exception.Problem);
                return ActionResult.Failure(exception.Problem == OnlineProblem.Offline
                    ? OnlineMessages.UnknownOutcome
                    : OnlineMessages.Describe(exception.Problem));
            }

            string message = reply.Ok
                ? describeSuccess(reply)
                : describeFailure?.Invoke(reply.Error) ?? OnlineMessages.Describe(reply.Error);

            // Ret çoğu zaman ekranın eskidiğini gösterir (ilan satılmış gibi), o yüzden iki durumda da yenilenir.
            await RefreshAsync();
            return reply.Ok ? ActionResult.Success(message) : ActionResult.Failure(message);
        }

        private void SetProblem(OnlineProblem? problem)
        {
            if (Problem == problem)
            {
                return;
            }

            Problem = problem;
            ConnectionChanged?.Invoke();
        }

        private string? DescribePriceProblem(string error, string productId)
        {
            decimal marketPrice = Current.FindProduct(productId)?.CurrentPrice ?? 0m;
            return error switch
            {
                "InvalidPrice" => DescribeRange("Fiyat", marketPrice, settings.MinListingPriceRatio, settings.MaxListingPriceRatio),
                "NewTraderLimit" => DescribeRange("Yeni tüccarlar için fiyat", marketPrice, settings.NewTraderMinRatio, settings.NewTraderMaxRatio),
                _ => null,
            };
        }

        private static string DescribeRange(string subject, decimal marketPrice, decimal minRatio, decimal maxRatio) =>
            $"{subject} {YawaFormat.Amount(marketPrice * minRatio)} ile {YawaFormat.Money(marketPrice * maxRatio)} arasında olmalı.";

        private ListingView? FindListing(string listingId) => Current.Listings.FirstOrDefault(listing => listing.Id == listingId);

        private string GetProductName(string? productId) =>
            productId == null ? "ürün" : Current.FindProduct(productId)?.Name ?? "ürün";
    }

    /// <summary>Bağlanma denemesinin sonucu: oturum, ad isteği ya da sorun.</summary>
    public sealed class ConnectResult
    {
        private ConnectResult(OnlineGameSession? session, bool isNameNeeded, OnlineProblem? problem, string message)
        {
            Session = session;
            IsNameNeeded = isNameNeeded;
            Problem = problem;
            Message = message;
        }

        public OnlineGameSession? Session { get; }

        /// <summary>Karşılama ekranı ad sormalı; önceki ad reddedildiyse nedeni Message'dadır.</summary>
        public bool IsNameNeeded { get; }

        public OnlineProblem? Problem { get; }

        public string Message { get; }

        internal static ConnectResult Connected(OnlineGameSession session) => new ConnectResult(session, false, null, string.Empty);

        internal static ConnectResult NeedsName(string message) => new ConnectResult(null, true, null, message);

        internal static ConnectResult Failed(OnlineProblem problem) =>
            new ConnectResult(null, false, problem, OnlineMessages.Describe(problem));
    }
}
