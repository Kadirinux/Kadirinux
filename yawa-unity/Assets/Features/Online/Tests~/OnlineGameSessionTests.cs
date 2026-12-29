using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Yawa.Shared.Contracts;

namespace Yawa.Online.Tests
{
    public sealed class OnlineGameSessionTests
    {
        private FakeServer server = null!;
        private MemoryStore store = null!;
        private SupabaseClient client = null!;

        [SetUp]
        public void SetUp()
        {
            server = new FakeServer();
            store = new MemoryStore();
            client = new SupabaseClient(FakeServer.Config, store, server, _ => Task.CompletedTask);
        }

        [TearDown]
        public void TearDown() => client.Dispose();

        [Test]
        public async Task Should_AskNameBeforeOpeningAccount_When_FirstLaunch()
        {
            ConnectResult result = await OnlineGameSession.ConnectAsync(client);

            Assert.That(result.IsNameNeeded, Is.True);
            Assert.That(server.Requests, Is.Empty);
        }

        [Test]
        public async Task Should_KeepAccountAndAskAgain_When_NameIsTaken()
        {
            JObject registered = server.Snapshot;
            server.Snapshot = JObject.Parse("{\"ok\":true,\"registered\":false}");
            server.Script("yawa_register", HttpStatusCode.OK, "{\"ok\":false,\"error\":\"NameAlreadyUsed\"}");

            ConnectResult rejected = await OnlineGameSession.ConnectAsync(client, "Kaya");
            Assert.That(rejected.IsNameNeeded, Is.True);
            Assert.That(rejected.Message, Does.Contain("alınmış"));

            server.Script("yawa_snapshot", HttpStatusCode.OK, server.Snapshot.ToString());
            server.Snapshot = registered;
            ConnectResult accepted = await OnlineGameSession.ConnectAsync(client, "Kadir");
            Assert.That(accepted.Session, Is.Not.Null);
            Assert.That(server.Count("signup"), Is.EqualTo(1));
        }

        [Test]
        public async Task Should_ReportOfflineWithoutNewAccount_When_ServerUnreachable()
        {
            store.Saved = new OnlineAccount { AccessToken = "a", RefreshToken = "b", ExpiresAtUtc = DateTime.UtcNow.AddHours(1) };
            client = new SupabaseClient(FakeServer.Config, store, server, _ => Task.CompletedTask);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                server.ScriptDisconnect("yawa_snapshot");
            }

            ConnectResult result = await OnlineGameSession.ConnectAsync(client, "Kadir");

            Assert.That(result.Problem, Is.EqualTo(OnlineProblem.Offline));
            Assert.That(server.Count("signup"), Is.Zero);
            Assert.That(store.Saved!.RefreshToken, Is.EqualTo("b"));
        }

        [Test]
        public async Task Should_FillScreens_When_SnapshotArrives()
        {
            OnlineGameSession session = await ConnectAsync();
            GameSnapshot game = session.Current;

            Assert.That(game.PlayerName, Is.EqualTo("Kadir"));
            Assert.That(game.Balance, Is.EqualTo(100.10m));
            Assert.That(game.FindProduct("elma")!.CurrentPrice, Is.EqualTo(10.5m));
            Assert.That(game.FindProduct("elma")!.Supply!.UnitPrice, Is.EqualTo(9.24m));
            Assert.That(game.FindProduct("altin_tac")!.Supply, Is.Null);
            Assert.That(game.FindProduct("altin_tac")!.CurrentPrice, Is.EqualTo(15000m));
            Assert.That(game.Listings.Single(listing => listing.IsMine).Id, Is.EqualTo("ilan2"));
            Assert.That(game.Season.Day, Is.EqualTo(2));
            Assert.That(game.Season.DayCount, Is.EqualTo(31));
            Assert.That(game.News[0].Trend, Is.EqualTo(PriceTrend.Rising));
            Assert.That(game.FindProduct("elma")!.MarketSupply, Is.EqualTo(4));
            Assert.That(game.FindProduct("elma")!.DailyDemand, Is.EqualTo(9));
            Assert.That(game.Offers.Single().BuyerName, Is.EqualTo("Can"));
            Assert.That(game.Offers.Single().IsMine, Is.False);
            Assert.That(game.Comments[1].ReplyToId, Is.EqualTo("yorum1"));
            Assert.That(game.Comments.Select(comment => comment.IsMine), Is.EqualTo(new[] { false, true }));
            Assert.That(game.SideGame.Seed, Is.EqualTo(ulong.MaxValue), "tohum basamak kaybetmemeli");
            Assert.That(game.SideGame.RemainingReward, Is.EqualTo(3.5m));
            Assert.That(session.Online.SellerIds["ilan1"], Is.EqualTo("ayse"));
            Assert.That(session.Online.AuthorIds["yorum1"], Is.EqualTo("can"));
            Assert.That(session.Online.BlockedTraderIds, Is.EquivalentTo(new[] { "kotu" }));
        }

        [Test]
        public async Task Should_SendCommandAndRefresh_When_Buying()
        {
            OnlineGameSession session = await ConnectAsync();
            bool isChanged = false;
            session.Changed += () => isChanged = true;

            ActionResult result = await session.BuyAsync("ilan1", 2);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Message, Is.EqualTo("2 Elma depona girdi."));
            Assert.That((string?)server.LastCommand["p_command"], Is.EqualTo("buy"));
            Assert.That((string?)server.LastCommand["p_args"]!["listingId"], Is.EqualTo("ilan1"));
            Assert.That(isChanged, Is.True);
        }

        [Test]
        public async Task Should_ExplainAndRefresh_When_ServerRefuses()
        {
            OnlineGameSession session = await ConnectAsync();
            int snapshotCount = server.Count("yawa_snapshot");
            server.Script("yawa_command", HttpStatusCode.OK, "{\"ok\":false,\"error\":\"ListingNotFound\"}");
            server.Script("yawa_command", HttpStatusCode.OK, "{\"ok\":false,\"error\":\"NewTraderLimit\"}");
            server.Script("yawa_command", HttpStatusCode.OK, "{\"ok\":false,\"error\":\"YeniHata\"}");

            Assert.That((await session.BuyAsync("ilan1", 1)).Message, Is.EqualTo("Bu ilan az önce satıldı."));
            Assert.That(server.Count("yawa_snapshot"), Is.EqualTo(snapshotCount + 1));
            Assert.That((await session.CreateListingAsync("elma", 1, 5m)).Message, Is.EqualTo("Yeni tüccarlar için fiyat 8,4 ile 13,13 Yawa arasında olmalı."));
            Assert.That((await session.CancelListingAsync("ilan2")).IsSuccess, Is.False);
        }

        [Test]
        public async Task Should_SayOutcomeIsUnknown_When_ConnectionDropsDuringPurchase()
        {
            OnlineGameSession session = await ConnectAsync();
            int connectionChanges = 0;
            session.ConnectionChanged += () => connectionChanges++;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                server.ScriptDisconnect("yawa_command");
            }

            ActionResult result = await session.BuyAsync("ilan1", 1);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.Contain("tamamlandıysa"));
            Assert.That(session.Problem, Is.EqualTo(OnlineProblem.Offline));
            await session.RefreshAsync();
            Assert.That(session.Problem, Is.Null);
            Assert.That(connectionChanges, Is.EqualTo(2));
        }

        [Test]
        public async Task Should_TellWhatHappenedOnce_When_EventsArrive()
        {
            OnlineGameSession session = await ConnectAsync();
            var notices = new List<SessionNotice>();
            var socialNotices = new List<SocialNotice>();
            session.NoticeRaised += notices.Add;
            session.SocialRaised += socialNotices.Add;
            server.Snapshot["lastEventId"] = 16;
            server.Snapshot["events"] = JArray.Parse(@"[
                {'id': 8, 'type': 'ListingSold', 'productId': 'elma', 'quantity': 2, 'amount': 22, 'profit': 1.5, 'traderName': null},
                {'id': 9, 'type': 'ListingSold', 'productId': 'elma', 'quantity': 1, 'amount': 5, 'profit': -4, 'traderName': 'Ayşe'},
                {'id': 10, 'type': 'NewsPublished', 'note': 'Eski haber'}, {'id': 11, 'type': 'NewsPublished', 'productId': 'elma', 'note': 'Yeni haber'},
                {'id': 12, 'type': 'OfferReceived', 'productId': 'elma', 'quantity': 1, 'amount': 9, 'traderName': 'Can'},
                {'id': 13, 'type': 'SeasonEnded', 'quantity': 3, 'amount': 900, 'note': '1'},
                {'id': 14, 'type': 'FollowerGained', 'traderName': 'Can'}, {'id': 15, 'type': 'GelecekteEklenen'},
                {'id': 16, 'type': 'BargainListed', 'productId': 'elma', 'quantity': 3, 'amount': 8, 'traderName': 'Ayşe'}]");

            await session.RefreshAsync();

            Assert.That(notices.Select(notice => notice.Message), Is.EqualTo(new[]
            {
                "3 Elma satıldı. Zarar: 2,5 Yawa.",
                "Yeni haber",
                "1. sezon bitti, 3. oldun! Yeni sezon başladı.",
                "Can seni takip etmeye başladı!",
            }));
            Assert.That(socialNotices.Select(notice => notice.Message), Is.EqualTo(new[]
            {
                "Can, 1 Elma için 9 Yawa teklif etti.",
                "Ayşe piyasanın altında Elma satıyor: 8 Yawa.",
            }));
            Assert.That(store.Saved!.LastEventId, Is.EqualTo(16));
            await session.RefreshAsync();
            Assert.That((long?)server.Requests[^1].Body["p_after_event"], Is.EqualTo(16));
        }

        [Test]
        public async Task Should_StartTheDay_When_SnapshotAsks()
        {
            OnlineGameSession session = await ConnectAsync();
            var needsCheckIn = (JObject)server.Snapshot.DeepClone();
            needsCheckIn["needsCheckIn"] = true;
            server.Script("yawa_snapshot", HttpStatusCode.OK, needsCheckIn.ToString());

            await session.RefreshAsync();

            Assert.That((string?)server.LastCommand["p_command"], Is.EqualTo("check_in"));
        }

        [Test]
        public async Task Should_PollOnlyAfterInterval_When_Ticking()
        {
            OnlineGameSession session = await ConnectAsync();
            int before = server.Count("yawa_snapshot");
            session.Tick(TimeSpan.Zero);
            Assert.That(server.Count("yawa_snapshot"), Is.EqualTo(before + 1), "açılışta hemen yoklamalı");
            session.Tick(OnlineGameSession.PollInterval / 2);
            Assert.That(server.Count("yawa_snapshot"), Is.EqualTo(before + 1));
            session.Tick(OnlineGameSession.PollInterval);
            Assert.That(server.Count("yawa_snapshot"), Is.EqualTo(before + 2));
        }

        [Test]
        public async Task Should_QuoteLikeTheServer_When_PricingAListing()
        {
            OnlineGameSession session = await ConnectAsync();

            ListingQuote quote = session.GetListingQuote("elma", 5, 12m);

            Assert.That(quote.Fee, Is.EqualTo(1.20m));
            Assert.That(quote.Profit, Is.EqualTo(8.80m));
            Assert.That(quote.Outlook, Is.EqualTo(SaleOutlook.Slow));
        }

        [Test]
        public async Task Should_ExplainTheRange_When_OfferIsOutsideIt()
        {
            OnlineGameSession session = await ConnectAsync();
            server.Script("yawa_command", HttpStatusCode.OK, "{\"ok\":false,\"error\":\"InvalidPrice\"}");

            ActionResult result = await session.MakeOfferAsync("ilan1", 1, 11m);

            Assert.That(result.Message, Is.EqualTo("Teklif 5,5 ile 11 Yawa arasında olmalı."));
        }

        [Test]
        public async Task Should_SendOnlyMoves_When_SideGameEnds()
        {
            OnlineGameSession session = await ConnectAsync();

            await session.FinishSideGameAsync(new[] { new[] { 0, 1, 2 }, new[] { 6, 7, 8 } });

            var arguments = (JObject)server.LastCommand["p_args"]!;
            Assert.That(arguments.Properties().Select(property => property.Name), Is.EqualTo(new[] { "moves" }));
            Assert.That(arguments["moves"]!.ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("[[0,1,2],[6,7,8]]"));
        }

        private async Task<OnlineGameSession> ConnectAsync()
        {
            ConnectResult result = await OnlineGameSession.ConnectAsync(client, "Kadir");
            Assert.That(result.Session, Is.Not.Null, result.Message);
            return result.Session!;
        }
    }
}
