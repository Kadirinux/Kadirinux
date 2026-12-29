using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>Efektin nereden nereye gideceği ve üstünde ne yazacağı. Ölçüler efekt katmanının birimindedir.</summary>
    public sealed class FeedbackScene
    {
        public float Width { get; set; } = 360f;

        public float Height { get; set; } = 720f;

        /// <summary>Basılan düğmenin ya da onunla ilgili ürün resminin ortası.</summary>
        public Point Origin { get; set; } = new Point(180f, 400f);

        public Point Purse { get; set; } = new Point(60f, 30f);

        public Point Followers { get; set; } = new Point(300f, 30f);

        public Point ShopTab { get; set; } = new Point(45f, 690f);

        public Point StorageTab { get; set; } = new Point(225f, 690f);

        /// <summary>ProductArt çizim anahtarı; ürün yoksa boş.</summary>
        public string IconKey { get; set; } = string.Empty;

        /// <summary>Hazır biçimlenmiş tutar ("12,50"). İşaretini efekt koyar; boşsa yazılmaz.</summary>
        public string AmountText { get; set; } = string.Empty;

        /// <summary>Marka adı, takipçi adı ya da sezon başlığı.</summary>
        public string Title { get; set; } = string.Empty;
    }
}
