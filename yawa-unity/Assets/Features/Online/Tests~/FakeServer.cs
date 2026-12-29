using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Yawa.Online.Tests
{
    /// <summary>Ağ yerine geçer: sıradaki yanıtları verir, gelen istekleri saklar.</summary>
    internal sealed class FakeServer : HttpMessageHandler
    {
        private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> scripted = new Dictionary<string, Queue<Func<HttpResponseMessage>>>();
        private int tokenCount;

        public List<(string Path, JObject Body, string? Token)> Requests { get; } = new List<(string, JObject, string?)>();

        public JObject Snapshot { get; set; } = CreateSnapshot();

        public int TokenLifetimeSeconds { get; set; } = 3600;

        public static OnlineConfig Config => new OnlineConfig("https://ornek.supabase.co", "sb_publishable_test");

        /// <summary>Bu yolun sıradaki yanıtı; sıra bitince olağan yanıt döner.</summary>
        public void Script(string pathPart, HttpStatusCode status, string body = "{}") =>
            Enqueue(pathPart, () => Reply(status, body));

        public void ScriptDisconnect(string pathPart) =>
            Enqueue(pathPart, () => throw new HttpRequestException("bağlantı yok"));

        public int Count(string pathPart) => Requests.Count(request => request.Path.Contains(pathPart));

        public JObject LastCommand => Requests.Last(request => request.Path.EndsWith("yawa_command")).Body;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.PathAndQuery;
            Requests.Add((path, JObject.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)), request.Headers.Authorization?.Parameter));
            foreach ((string pathPart, Queue<Func<HttpResponseMessage>> replies) in scripted)
            {
                if (path.Contains(pathPart) && replies.Count > 0)
                {
                    return replies.Dequeue()();
                }
            }

            if (path.StartsWith("/auth/"))
            {
                tokenCount++;
                return Reply(HttpStatusCode.OK, $"{{\"access_token\":\"erisim{tokenCount}\",\"refresh_token\":\"yenile{tokenCount}\",\"expires_in\":{TokenLifetimeSeconds}}}");
            }

            return Reply(HttpStatusCode.OK, path.EndsWith("yawa_snapshot") ? Snapshot.ToString() : "{\"ok\":true,\"amount\":12.5}");
        }

        private static HttpResponseMessage Reply(HttpStatusCode status, string body) =>
            new HttpResponseMessage(status) { Content = new StringContent(body) };

        private void Enqueue(string pathPart, Func<HttpResponseMessage> reply)
        {
            if (!scripted.TryGetValue(pathPart, out Queue<Func<HttpResponseMessage>>? replies))
            {
                scripted[pathPart] = replies = new Queue<Func<HttpResponseMessage>>();
            }

            replies.Enqueue(reply);
        }

        private static JObject CreateSnapshot() => JObject.Parse(@"{
            'ok': true, 'registered': true, 'needsCheckIn': false, 'lastEventId': 7, 'events': [],
            'me': {'id': 'ben', 'name': 'Kadir', 'balance': 100.10, 'totalAssets': 160, 'rank': 3, 'isNew': true},
            'season': {'number': 2, 'hoursPassed': 30.5, 'hoursTotal': 744, 'isShowcaseOpen': false},
            'settings': {'listing_fee_rate': 0.02, 'min_listing_fee': 0.10, 'min_listing_price_ratio': 0.25, 'max_listing_price_ratio': 3, 'min_offer_ratio': 0.5,
                'always_buy_price_ratio': 0.95, 'never_buy_price_ratio': 1.25, 'new_trader_min_ratio': 0.8, 'new_trader_max_ratio': 1.25,
                'brand_required_balance': 5000, 'brand_fee': 2000, 'min_brand_price': 20, 'max_brand_price': 500},
            'products': [{'id': 'elma', 'name': 'Elma', 'category': 'basic', 'iconKey': 'elma', 'price': 10.5, 'supplyPrice': 9.24, 'supplyLeft': 16, 'marketSupply': 4, 'dailyDemand': 9, 'history': [10, 10.5]},
                {'id': 'altin_tac', 'name': 'Altın Taç', 'category': 'collectible', 'iconKey': 'altin_tac', 'price': 15000, 'supplyPrice': null, 'supplyLeft': null, 'history': null}],
            'listings': [{'id': 'ilan1', 'productId': 'elma', 'sellerId': 'ayse', 'sellerName': 'Ayşe', 'quantity': 3, 'unitPrice': 11},
                {'id': 'ilan2', 'productId': 'elma', 'sellerId': 'ben', 'sellerName': 'Kadir', 'quantity': 1, 'unitPrice': 12}],
            'inventory': [{'productId': 'elma', 'quantity': 5, 'averageCost': 10}],
            'orders': [{'id': 'siparis1', 'productId': 'elma', 'quantity': 2, 'reward': 25, 'isCompleted': false}],
            'offers': [{'id': 'teklif1', 'listingId': 'ilan2', 'productId': 'elma', 'quantity': 1, 'unitPrice': 9, 'buyerName': 'Can', 'sellerName': 'Kadir', 'isMine': false, 'hoursLeft': 20}],
            'comments': [{'id': 'yorum1', 'listingId': 'ilan2', 'authorId': 'can', 'authorName': 'Can', 'text': 'Son fiyat?', 'replyToId': null},
                {'id': 'yorum2', 'listingId': 'ilan2', 'authorId': 'ben', 'authorName': 'Kadir', 'text': '11 olur', 'replyToId': 'yorum1'}],
            'sideGame': {'seed': '18446744073709551615', 'remaining': 3.5, 'limit': 4.8},
            'traders': [{'id': 'ayse', 'name': 'Ayşe', 'totalAssets': 900, 'isFollowed': true, 'isFollower': false, 'isBlocked': false, 'isBot': false},
                {'id': 'ben', 'name': 'Kadir', 'totalAssets': 160, 'isFollowed': false, 'isFollower': false, 'isBlocked': false, 'isBot': false},
                {'id': 'kotu', 'name': 'Kötü', 'totalAssets': 1, 'isFollowed': false, 'isFollower': false, 'isBlocked': true, 'isBot': false}],
            'news': [{'headline': 'Don vurdu', 'productId': 'elma', 'kind': 'scarcity'}, {'headline': 'Sakin gün', 'productId': null, 'kind': 'neutral'}]}");
    }

    internal sealed class MemoryStore : IAccountStore
    {
        public OnlineAccount? Saved { get; set; }

        public OnlineAccount? Load() => Saved;

        public void Save(OnlineAccount account) => Saved = account;

        public void Clear() => Saved = null;
    }
}
