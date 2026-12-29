using System;
using System.IO;
using Newtonsoft.Json;

namespace Yawa.Online
{
    /// <summary>Telefonda saklanan oturum. Misafir hesapta yenileme belirteci kaybolursa hesap da kaybolur.</summary>
    public sealed class OnlineAccount
    {
        public string AccessToken { get; set; } = string.Empty;

        public string RefreshToken { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }

        /// <summary>Oyuncuya gösterilen son haber; oyun kapalıyken olanlar açılışta buradan devam eder.</summary>
        public long? LastEventId { get; set; }
    }

    public interface IAccountStore
    {
        OnlineAccount? Load();

        void Save(OnlineAccount account);

        void Clear();
    }

    /// <summary>Oturumu uygulamanın özel klasöründe tutar; diğer uygulamalar bu klasörü okuyamaz.</summary>
    public sealed class FileAccountStore : IAccountStore
    {
        private const string TemporarySuffix = ".tmp";

        private readonly string filePath;

        public FileAccountStore(string filePath)
        {
            this.filePath = filePath;
        }

        public OnlineAccount? Load()
        {
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                OnlineAccount? account = JsonConvert.DeserializeObject<OnlineAccount>(File.ReadAllText(filePath));
                return string.IsNullOrEmpty(account?.RefreshToken) ? null : account;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public void Save(OnlineAccount account)
        {
            // Yazarken telefon kapanırsa eski oturum sağlam kalsın diye önce yan dosyaya yazılır.
            string temporaryPath = filePath + TemporarySuffix;
            File.WriteAllText(temporaryPath, JsonConvert.SerializeObject(account));
            if (File.Exists(filePath))
            {
                File.Replace(temporaryPath, filePath, null);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }
        }

        public void Clear() => File.Delete(filePath);
    }
}
