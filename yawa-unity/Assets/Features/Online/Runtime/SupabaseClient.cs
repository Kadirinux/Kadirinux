using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Yawa.Online.Wire;

namespace Yawa.Online
{
    /// <summary>Supabase ile konuşur: misafir oturumu açar, yeniler ve sunucu fonksiyonlarını çağırır.</summary>
    public sealed class SupabaseClient : IDisposable
    {
        private const string SignUpPath = "/auth/v1/signup";
        private const string RefreshPath = "/auth/v1/token?grant_type=refresh_token";
        private const string RpcPath = "/rest/v1/rpc/";
        private const string ApiKeyHeader = "apikey";

        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1.5) };

        private readonly OnlineConfig config;
        private readonly IAccountStore store;
        private readonly HttpClient http;
        private readonly Func<TimeSpan, Task> delay;

        // Yenileme belirteci tek kullanımlıktır; aynı anda iki istek onu harcarsa oturum düşer.
        private readonly SemaphoreSlim accountGate = new SemaphoreSlim(1, 1);

        /// <param name="handler">Testlerde ağ yerine geçer.</param>
        /// <param name="delay">Testlerde yeniden deneme beklemesini kaldırır.</param>
        public SupabaseClient(OnlineConfig config, IAccountStore store, HttpMessageHandler? handler = null, Func<TimeSpan, Task>? delay = null)
        {
            this.config = config;
            this.store = store;
            this.delay = delay ?? Task.Delay;

            // Görüntü metindir ve iyi sıkışır; oyuncunun kotasını ve sunucunun veri çıkışını azaltır.
            http = new HttpClient(handler ?? new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip });
            http.Timeout = RequestTimeout;
            Account = store.Load();
        }

        /// <summary>Bu telefondaki hesap; hiç oturum açılmadıysa null.</summary>
        public OnlineAccount? Account { get; private set; }

        /// <summary>Oturum yoksa misafir hesap açar. Var olan oturumun yerine asla yenisini açmaz.</summary>
        public async Task SignInAsync()
        {
            await accountGate.WaitAsync();
            try
            {
                if (Account == null)
                {
                    Reply reply = await SendAsync(SignUpPath, "{}", null);
                    if (!reply.IsSuccess)
                    {
                        throw reply.ToException("Misafir hesap açılamadı");
                    }

                    ApplyTokens(new OnlineAccount(), reply.Body);
                }
            }
            finally
            {
                accountGate.Release();
            }
        }

        /// <summary>
        /// Sunucu fonksiyonunu çağırır. Kopan bağlantıda aynı gövdeyle yeniden dener; komutların içindeki
        /// istek kimliği sayesinde sunucu işi iki kez yapmaz.
        /// </summary>
        public async Task<string> CallAsync(string functionName, object arguments)
        {
            string body = JsonConvert.SerializeObject(arguments, Formatting.None);
            bool hasRenewed = false;
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    string token = await GetAccessTokenAsync();
                    Reply reply = await SendAsync(RpcPath + functionName, body, token);
                    if (reply.IsSuccess)
                    {
                        return reply.Body;
                    }

                    // Telefonun saati yanlışsa süre hesabı şaşar; son sözü sunucu söyler.
                    if (reply.Status == HttpStatusCode.Unauthorized && !hasRenewed)
                    {
                        hasRenewed = true;
                        await RenewAsync(token);
                        attempt--;
                        continue;
                    }

                    throw reply.ToException(functionName);
                }
                catch (OnlineException exception) when (exception.Problem == OnlineProblem.Offline && attempt < RetryDelays.Length)
                {
                    await delay(RetryDelays[attempt]);
                }
            }
        }

        public void RememberEvent(long lastEventId)
        {
            if (Account != null && Account.LastEventId != lastEventId)
            {
                Account.LastEventId = lastEventId;
                store.Save(Account);
            }
        }

        /// <summary>Oturumu bu telefondan siler. Misafir hesap için geri dönüşü yoktur.</summary>
        public void Forget()
        {
            Account = null;
            store.Clear();
        }

        public void Dispose() => http.Dispose();

        private async Task<string> GetAccessTokenAsync()
        {
            OnlineAccount account = Account ?? throw new OnlineException(OnlineProblem.SessionLost, "Oturum açılmamış.");
            if (account.ExpiresAtUtc - RefreshMargin <= DateTime.UtcNow)
            {
                await RenewAsync(account.AccessToken);
            }

            return Account?.AccessToken ?? throw new OnlineException(OnlineProblem.SessionLost, "Oturum kapandı.");
        }

        private async Task RenewAsync(string usedToken)
        {
            await accountGate.WaitAsync();
            try
            {
                OnlineAccount account = Account ?? throw new OnlineException(OnlineProblem.SessionLost, "Oturum kapandı.");
                if (account.AccessToken != usedToken)
                {
                    return; // Beklerken başka bir istek yeniledi.
                }

                string body = new JObject { ["refresh_token"] = account.RefreshToken }.ToString(Formatting.None);
                Reply reply = await SendAsync(RefreshPath, body, null);
                if (reply.IsSuccess)
                {
                    ApplyTokens(account, reply.Body);
                    return;
                }

                // Oturum dosyası burada silinmez: karar oyuncunundur, yanlış bir ret hesabı yok etmesin.
                throw reply.IsAuthRejection
                    ? new OnlineException(OnlineProblem.SessionLost, "Oturum yenilenemedi.")
                    : reply.ToException("Oturum yenileme");
            }
            finally
            {
                accountGate.Release();
            }
        }

        private void ApplyTokens(OnlineAccount account, string body)
        {
            TokenReply? tokens;
            try
            {
                tokens = JsonConvert.DeserializeObject<TokenReply>(body);
            }
            catch (JsonException exception)
            {
                throw new OnlineException(OnlineProblem.ServerError, "Oturum yanıtı okunamadı.", exception);
            }

            if (tokens == null || tokens.AccessToken.Length == 0 || tokens.RefreshToken.Length == 0)
            {
                throw new OnlineException(OnlineProblem.ServerError, "Oturum yanıtı eksik.");
            }

            account.AccessToken = tokens.AccessToken;
            account.RefreshToken = tokens.RefreshToken;
            account.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(tokens.ExpiresInSeconds);
            store.Save(account);
            Account = account;
        }

        private async Task<Reply> SendAsync(string path, string body, string? accessToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, config.Url + path)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add(ApiKeyHeader, config.PublishableKey);
            if (accessToken != null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            try
            {
                using HttpResponseMessage response = await http.SendAsync(request);
                return new Reply(response.StatusCode, await response.Content.ReadAsStringAsync());
            }
            catch (Exception exception) when (exception is HttpRequestException || exception is TaskCanceledException || exception is System.IO.IOException)
            {
                throw new OnlineException(OnlineProblem.Offline, "Sunucuya ulaşılamadı.", exception);
            }
        }

        private readonly struct Reply
        {
            private const int FirstServerErrorStatus = 500;

            public Reply(HttpStatusCode status, string body)
            {
                Status = status;
                Body = body;
            }

            public HttpStatusCode Status { get; }

            public string Body { get; }

            public bool IsSuccess => (int)Status >= 200 && (int)Status < 300;

            // Otel girişi gibi araya giren sayfalar da 4xx döndürebilir; Supabase'in reddi JSON'dur.
            public bool IsAuthRejection =>
                (int)Status >= 400 && (int)Status < 500 && (int)Status != 429
                && (Body.Contains("\"error_code\"") || Body.Contains("\"error\""));

            // Yanıt gövdesi iletiye konmaz; belirteç içerebilir ve iletiler loglanır.
            public OnlineException ToException(string context) => new OnlineException(
                (int)Status >= FirstServerErrorStatus ? OnlineProblem.Offline : OnlineProblem.ServerError,
                $"{context}: HTTP {(int)Status}");
        }
    }
}
