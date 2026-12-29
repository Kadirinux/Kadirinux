using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Yawa.Online.Tests
{
    public sealed class OnlineClientTests
    {
        private FakeServer server = null!;
        private MemoryStore store = null!;
        private SupabaseClient client = null!;

        [SetUp]
        public void SetUp()
        {
            server = new FakeServer();
            store = new MemoryStore();
            client = CreateClient();
        }

        [TearDown]
        public void TearDown() => client.Dispose();

        [Test]
        public async Task Should_KeepTheSameAccount_When_SignedInAgain()
        {
            await client.SignInAsync();
            await client.SignInAsync();
            SupabaseClient reopened = CreateClient();
            await reopened.SignInAsync();
            await reopened.CallAsync("yawa_snapshot", new { });

            Assert.That(server.Count("signup"), Is.EqualTo(1));
            Assert.That(server.Requests[^1].Token, Is.EqualTo("erisim1"));
        }

        [Test]
        public async Task Should_RenewOnce_When_TokenExpiresDuringParallelCalls()
        {
            server.TokenLifetimeSeconds = 30; // Yenileme payının içinde: hemen eskimiş sayılır.
            await client.SignInAsync();
            server.TokenLifetimeSeconds = 3600;

            await Task.WhenAll(client.CallAsync("a", new { }), client.CallAsync("b", new { }), client.CallAsync("c", new { }));

            Assert.That(server.Count("refresh_token"), Is.EqualTo(1));
            Assert.That(store.Saved!.RefreshToken, Is.EqualTo("yenile2"));
        }

        [Test]
        public async Task Should_RenewAndRepeat_When_ServerSaysTokenExpired()
        {
            await client.SignInAsync();
            server.Script("yawa_x", HttpStatusCode.Unauthorized);

            await client.CallAsync("yawa_x", new { });

            Assert.That(server.Requests[^1].Token, Is.EqualTo("erisim2"));
        }

        [Test]
        public async Task Should_RepeatTheSameRequest_When_ConnectionDrops()
        {
            await client.SignInAsync();
            server.ScriptDisconnect("yawa_command");
            server.Script("yawa_command", HttpStatusCode.ServiceUnavailable);

            await client.CallAsync("yawa_command", new { p_request_id = Guid.NewGuid() });

            Assert.That(server.Count("yawa_command"), Is.EqualTo(3));
            Assert.That(server.Requests[1].Body["p_request_id"], Is.EqualTo(server.Requests[3].Body["p_request_id"]));
        }

        [Test]
        public async Task Should_NotRepeat_When_ServerRejectsRequest()
        {
            await client.SignInAsync();
            server.Script("yawa_x", HttpStatusCode.BadRequest);

            OnlineException? exception = Assert.ThrowsAsync<OnlineException>(() => client.CallAsync("yawa_x", new { }));

            Assert.That(exception!.Problem, Is.EqualTo(OnlineProblem.ServerError));
            Assert.That(server.Count("yawa_x"), Is.EqualTo(1));
        }

        [TestCase(HttpStatusCode.BadRequest, "{\"error_code\":\"refresh_token_not_found\"}", OnlineProblem.SessionLost)]
        [TestCase(HttpStatusCode.Forbidden, "<html>Otel girişi</html>", OnlineProblem.ServerError)]
        [TestCase(HttpStatusCode.TooManyRequests, "{\"error_code\":\"over_request_rate_limit\"}", OnlineProblem.ServerError)]
        public async Task Should_KeepAccountFile_When_RenewalFails(HttpStatusCode status, string body, OnlineProblem expected)
        {
            server.TokenLifetimeSeconds = 0;
            await client.SignInAsync();
            server.Script("refresh_token", status, body);

            OnlineException? exception = Assert.ThrowsAsync<OnlineException>(() => client.CallAsync("yawa_x", new { }));

            Assert.That(exception!.Problem, Is.EqualTo(expected));
            Assert.That(store.Saved!.RefreshToken, Is.EqualTo("yenile1"));
        }

        [Test]
        public void Should_RejectConfig_When_KeyIsSecretOrAddressIsUnsafe()
        {
            string serviceJwt = "a." + Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"role\":\"service_role\"}")).TrimEnd('=') + ".b";

            Assert.Throws<ArgumentException>(() => new OnlineConfig("https://x.supabase.co", "sb_secret_abc"));
            Assert.Throws<ArgumentException>(() => new OnlineConfig("https://x.supabase.co", serviceJwt));
            Assert.Throws<ArgumentException>(() => new OnlineConfig("http://x.supabase.co", "sb_publishable_abc"));
            Assert.Throws<ArgumentException>(() => OnlineConfig.Parse("{}"));
            Assert.Throws<ArgumentException>(() => OnlineConfig.Parse("bozuk"));
            Assert.That(OnlineConfig.Parse("{\"url\":\"https://x.supabase.co/\",\"publishableKey\":\"sb_publishable_abc\"}").Url, Is.EqualTo("https://x.supabase.co"));
        }

        [Test]
        public void Should_ReadBackAccount_When_SavedToFile()
        {
            string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid() + ".json");
            var files = new FileAccountStore(path);
            Assert.That(files.Load(), Is.Null);

            files.Save(new OnlineAccount { AccessToken = "a", RefreshToken = "b", LastEventId = 4 });
            files.Save(new OnlineAccount { AccessToken = "a", RefreshToken = "c", LastEventId = 5 });
            Assert.That(files.Load()!.RefreshToken, Is.EqualTo("c"));
            Assert.That(files.Load()!.LastEventId, Is.EqualTo(5));

            File.WriteAllText(path, "{yarım");
            Assert.That(files.Load(), Is.Null);
            files.Clear();
            Assert.That(File.Exists(path), Is.False);
        }

        private SupabaseClient CreateClient() => new SupabaseClient(FakeServer.Config, store, server, _ => Task.CompletedTask);
    }
}
