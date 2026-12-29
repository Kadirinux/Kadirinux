using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Yawa.Online
{
    /// <summary>
    /// Pazar sunucusunun adresi ve istemci anahtarı. Değerler repoda durmaz; derleme sırasında
    /// GitHub sırlarından yazılan yawa-online.json dosyasından okunur.
    /// </summary>
    public sealed class OnlineConfig
    {
        /// <summary>Resources altındaki dosyanın adı.</summary>
        public const string ResourceName = "yawa-online";

        private const string SecretKeyPrefix = "sb_secret_";
        private const string ServiceRole = "service_role";

        public OnlineConfig(string url, string publishableKey)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? parsedUrl)
                || (parsedUrl.Scheme != Uri.UriSchemeHttps && !parsedUrl.IsLoopback))
            {
                throw new ArgumentException("Sunucu adresi https ile başlamalı.", nameof(url));
            }

            if (string.IsNullOrWhiteSpace(publishableKey))
            {
                throw new ArgumentException("İstemci anahtarı boş.", nameof(publishableKey));
            }

            // Tam yetkili anahtar oyunun içine girerse herkes bütün veritabanını yönetebilir.
            if (publishableKey.StartsWith(SecretKeyPrefix, StringComparison.Ordinal) || HasServiceRole(publishableKey))
            {
                throw new ArgumentException("Bu gizli anahtar. Oyuna yalnızca publishable anahtar konur.", nameof(publishableKey));
            }

            Url = parsedUrl.GetLeftPart(UriPartial.Authority);
            PublishableKey = publishableKey.Trim();
        }

        public string Url { get; }

        public string PublishableKey { get; }

        /// <summary>{"url": "...", "publishableKey": "..."} biçimini okur.</summary>
        public static OnlineConfig Parse(string json)
        {
            try
            {
                JObject values = JObject.Parse(json);
                return new OnlineConfig((string?)values["url"] ?? string.Empty, (string?)values["publishableKey"] ?? string.Empty);
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("yawa-online.json okunamadı.", nameof(json), exception);
            }
        }

        // Eski tip anahtarlar JWT'dir ve yetkisi ortadaki bölümde yazar.
        private static bool HasServiceRole(string key)
        {
            string[] parts = key.Split('.');
            if (parts.Length != 3)
            {
                return false;
            }

            try
            {
                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=');
                return Encoding.UTF8.GetString(Convert.FromBase64String(payload)).Contains(ServiceRole);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
