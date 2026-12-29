using System;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Yawa.Online.Tests
{
    /// <summary>
    /// Supabase'in önündeki geçidin yerini tutar: üyeliği kendisi yapar, fonksiyon çağrılarını yerel
    /// PostgREST'e iletir. Supabase de aynı PostgREST'i kullanır; Auth sunucusu burada denenmez.
    /// </summary>
    internal sealed class LocalSupabase : DelegatingHandler
    {
        private static readonly string Address = Require("YAWA_E2E_URL");
        private static readonly string JwtSecret = Require("YAWA_E2E_JWT_SECRET");

        public LocalSupabase()
            : base(new HttpClientHandler { UseProxy = false })
        {
        }

        public async Task<string> CallAsync(string functionName, object arguments)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Address}/rpc/{functionName}")
            {
                Content = new StringContent(JsonConvert.SerializeObject(arguments), Encoding.UTF8, "application/json"),
            };
            using var invoker = new HttpMessageInvoker(this, disposeHandler: false);
            using HttpResponseMessage response = await invoker.SendAsync(request, CancellationToken.None);
            string body = await response.Content.ReadAsStringAsync();
            return response.IsSuccessStatusCode ? body : throw new InvalidOperationException(body);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.PathAndQuery;
            if (path == "/auth/v1/signup")
            {
                string userId = JsonConvert.DeserializeObject<string>(await CallAsync("test_sign_up", new { }))!;
                var tokens = new { access_token = CreateToken(userId), refresh_token = "yok", expires_in = 3600 };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonConvert.SerializeObject(tokens)) };
            }

            request.RequestUri = new Uri(Address + path.Replace("/rest/v1", string.Empty));
            return await base.SendAsync(request, cancellationToken);
        }

        private static string CreateToken(string userId)
        {
            string content = Encode("{\"alg\":\"HS256\",\"typ\":\"JWT\"}") + "." + Encode(JsonConvert.SerializeObject(
                new { sub = userId, role = "authenticated", exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() }));
            byte[] signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtSecret), Encoding.UTF8.GetBytes(content));
            return content + "." + ToBase64Url(signature);
        }

        private static string Encode(string json) => ToBase64Url(Encoding.UTF8.GetBytes(json));

        private static string ToBase64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string Require(string name) => Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException($"{name} yok. Bu testleri supabase/tests/run_e2e.sh ile çalıştır.");
    }
}
