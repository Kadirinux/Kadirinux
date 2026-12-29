#nullable enable
using System.Collections.Generic;

namespace Yawa.Economy
{
    public sealed class NewsTemplate
    {
        public NewsTemplate(string? productId, NewsKind kind, string headline)
        {
            ProductId = productId;
            Kind = kind;
            Headline = headline;
        }

        public string? ProductId { get; }
        public NewsKind Kind { get; }
        public string Headline { get; }
    }

    /// <summary>
    /// Haber havuzu. Taslakta don ve grev gibi kıtlık haberleri fiyatı düşürüyordu; burada
    /// haberin türü yönü belirler, böylece oyuncu başlığı okuyunca fiyatı tahmin edebilir.
    /// </summary>
    public static class NewsCatalog
    {
        public static readonly IReadOnlyList<NewsTemplate> Templates = new[]
        {
            new NewsTemplate(ProductIds.BREAD, NewsKind.Scarcity, "Buğday tarlaları yandı, fırınlar un bulamıyor."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.Glut, "Rekor buğday hasadı! Un çuvalları depoya sığmıyor."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.DemandBoom, "Ekşi maya modası başladı, fırınlarda kuyruk var."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.DemandDrop, "Herkes diyette, ekmek raflarda kalıyor."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.Scarcity, "Don vurdu, elma bahçelerinde hasat yarıya indi."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.Glut, "Dallar elmadan kırılıyor, kasalar dolup taştı."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.DemandBoom, "Doktorlar günde bir elma öneriyor, satışlar uçtu."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.DemandDrop, "Çocuklar armuda döndü, elmaya ilgi azaldı."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.Scarcity, "Ekran fabrikası durdu, telefon sevkiyatı gecikiyor."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.Glut, "Depolar telefon dolu, üreticiler stok eritiyor."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.DemandBoom, "Yeni telefon tanıtıldı, mağaza önünde sabahladılar."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.DemandDrop, "Bataryalar ısınıyor, alıcılar telefondan kaçıyor."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.Scarcity, "Çip krizi büyüdü, bilgisayar üretimi yavaşladı."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.Glut, "Çip bolluğu yaşanıyor, bilgisayar üretimi ikiye katlandı."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.DemandBoom, "Okullar açılıyor, herkes bilgisayar peşinde."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.DemandDrop, "Yeni model yolda, kimse eski bilgisayarı almıyor."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.Scarcity, "Madenciler grevde, külçe altın bulunmuyor."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.Glut, "Dev altın madeni bulundu, piyasaya külçe yağıyor."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.DemandBoom, "Düğün sezonu açıldı, kuyumcular dolup taşıyor."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.DemandDrop, "Yatırımcı borsaya koştu, altın gözden düştü."),
            new NewsTemplate(ProductIds.CAR, NewsKind.Scarcity, "Limanda grev var, araba gemileri bekliyor."),
            new NewsTemplate(ProductIds.CAR, NewsKind.Glut, "Fabrika hedefi aştı, bayiler araba dolu."),
            new NewsTemplate(ProductIds.CAR, NewsKind.DemandBoom, "Taşıt kredisi ucuzladı, bayilere akın var."),
            new NewsTemplate(ProductIds.CAR, NewsKind.DemandDrop, "Akaryakıt pahalandı, arabalar bayide kaldı."),
            new NewsTemplate(null, NewsKind.Neutral, "Pazarda sakin bir gün, esnaf çay molasında."),
            new NewsTemplate(null, NewsKind.Neutral, "Belediye pazarın tentelerini yeniledi."),
            new NewsTemplate(null, NewsKind.Neutral, "Pazarın kedisi beş yavru doğurdu."),
        };
    }
}
