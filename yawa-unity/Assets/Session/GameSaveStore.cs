using System;
using System.IO;
using Newtonsoft.Json;

namespace Yawa.Session
{
    /// <summary>Tek oyunculu ilerlemeyi telefondaki dosyada saklar.</summary>
    public sealed class GameSaveStore
    {
        private const string TemporarySuffix = ".tmp";
        private const string BrokenSuffix = ".bozuk";

        private readonly string filePath;

        public GameSaveStore(string filePath)
        {
            this.filePath = filePath;
        }

        public void Write(GameSave save)
        {
            // Yazarken telefon kapanırsa eski kayıt sağlam kalsın diye önce yan dosyaya yazılır.
            string temporaryPath = filePath + TemporarySuffix;
            File.WriteAllText(temporaryPath, JsonConvert.SerializeObject(save));
            if (File.Exists(filePath))
            {
                File.Replace(temporaryPath, filePath, null);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }
        }

        /// <summary>
        /// Kayıtlı oyunu açar. Kayıt yoksa null döner. Okunamayan kayıt silinmez, kenara
        /// taşınır; hata <paramref name="problem"/> ile bildirilir ki loglanabilsin.
        /// </summary>
        public EconomyGameSession? LoadSession(out Exception? problem)
        {
            problem = null;
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                GameSave? save = JsonConvert.DeserializeObject<GameSave>(File.ReadAllText(filePath));
                if (save == null || save.Version != GameSave.CurrentVersion)
                {
                    throw new InvalidDataException("Kayıt boş veya sürümü tanınmıyor.");
                }

                return EconomyGameSession.Load(save);
            }
            catch (Exception exception) when (
                exception is JsonException || exception is InvalidDataException || exception is ArgumentException)
            {
                problem = exception;
                string brokenPath = filePath + BrokenSuffix;
                File.Delete(brokenPath);
                File.Move(filePath, brokenPath);
                return null;
            }
        }
    }
}
