#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    public sealed class NewsTemplate
    {
        /// <summary>Piyasayı etkileyen haber: önce söylentisi çıkar.</summary>
        public NewsTemplate(string productId, NewsKind kind, string rumor, string headline, string falseAlarm)
        {
            ProductId = productId;
            Kind = kind;
            Rumor = rumor;
            Headline = headline;
            FalseAlarm = falseAlarm;
        }

        /// <summary>Kimsenin fiyatına dokunmayan çarşı haberi.</summary>
        public NewsTemplate(string headline)
        {
            Kind = NewsKind.Neutral;
            Headline = headline;
        }

        public string? ProductId { get; }
        public NewsKind Kind { get; }

        /// <summary>Bir gün önceden kulaktan kulağa dolaşan söz.</summary>
        public string Rumor { get; } = "";

        public string Headline { get; }

        /// <summary>Söylenti boşa çıkınca nedenini anlatan haber.</summary>
        public string FalseAlarm { get; } = "";
    }

    /// <summary>
    /// Haber havuzu. Taslakta don ve grev gibi kıtlık haberleri fiyatı düşürüyordu; burada
    /// haberin türü yönü belirler, böylece oyuncu başlığı okuyunca fiyatı tahmin edebilir.
    /// </summary>
    public static class NewsCatalog
    {
        // Her kasabalı, binasıyla ilgili malı bilir; sözü çarşı dedikodusundan daha sık çıkar.
        private static readonly Dictionary<string, string> experts = new Dictionary<string, string>
        {
            [ProductIds.BREAD] = "Nermin Teyze",
            [ProductIds.APPLE] = "Halil Usta",
            [ProductIds.PHONE] = "Eczacı Ece",
            [ProductIds.COMPUTER] = "Öğretmen Selin",
            [ProductIds.GOLD] = "Muhtar Rıza",
            [ProductIds.CAR] = "Kaptan Cemal",
        };

        public static readonly IReadOnlyList<NewsTemplate> Templates = new[]
        {
            new NewsTemplate(ProductIds.BREAD, NewsKind.Scarcity, "Değirmenin taşı çatlamış, un gelmeyebilir.", "Değirmen durdu, fırınlar un bulamıyor.", "Değirmenin taşı bir gecede onarıldı. Un geldi, ekmek bildiğin fiyatta."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.Glut, "Bu yıl başaklar dolu dolu, un ucuzlar.", "Rekor buğday hasadı! Un çuvalları depoya sığmıyor.", "Yağmur hasadı geciktirdi. Un bollaşmadı, ekmek ucuzlamadı."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.DemandBoom, "Yan kasabadan düğün alayı geliyormuş, ekmek yetmez.", "Düğün alayı geldi, fırınlarda kuyruk var.", "Düğün yan kasabada kuruldu. Kuyruk olmadı, ekmek yerinde."),
            new NewsTemplate(ProductIds.BREAD, NewsKind.DemandDrop, "Herkes diyete başlayacakmış, ekmek yiyen kalmaz.", "Kasaba diyette, ekmek raflarda kalıyor.", "Diyet bir öğün sürdü. Ekmek yine sofrada."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.Scarcity, "Yarın don var diyorlar, elma çiçeği dayanmaz.", "Don vurdu, elma bahçelerinde hasat yarıya indi.", "Bulutlar geceyi ılık tuttu, don olmadı. Elmalar sağlam."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.Glut, "Dallar elmadan yere değiyor, yakında kasalar taşar.", "Elma bol geldi, kasalar dolup taştı.", "Rüzgâr dalları erken silkeledi. Elma bollaşmadı."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.DemandBoom, "Doktor herkese günde bir elma yazacakmış.", "Doktor günde bir elma dedi, satışlar uçtu.", "Doktor elma yerine yürüyüş yazdı. Elmaya hücum olmadı."),
            new NewsTemplate(ProductIds.APPLE, NewsKind.DemandDrop, "Pazara bal gibi armut geliyormuş, elmaya bakan olmaz.", "Armut geldi, elmaya ilgi azaldı.", "Armut kamyonu yolda kaldı. Müşteri yine elmada."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.Scarcity, "Ekran fabrikasında arıza varmış, telefon gecikebilir.", "Ekran fabrikası durdu, telefon sevkiyatı gecikiyor.", "Fabrika arızayı aynı gün giderdi. Telefonlar yolda."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.Glut, "Üretici depoyu boşaltacakmış, telefon ucuzlar.", "Depolar telefon dolu, üretici stok eritiyor.", "Üretici indirimden vazgeçti. Telefon fiyatı yerinde."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.DemandBoom, "Yarın yeni telefon tanıtılacakmış, herkes isteyecek.", "Yeni telefon tanıtıldı, dükkân önünde sabahladılar.", "Tanıtım ertelendi. Dükkân önünde kuyruk olmadı."),
            new NewsTemplate(ProductIds.PHONE, NewsKind.DemandDrop, "Bataryaların ısındığı konuşuluyor, alan pişman olurmuş.", "Bataryalar ısınıyor, alıcılar telefondan kaçıyor.", "Usta baktı, bataryalar sağlam çıktı. Alıcı kaçmadı."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.Scarcity, "Çip gemisi rötar yapmış, bilgisayar bulunmayabilir.", "Çip kıtlığı başladı, bilgisayar üretimi yavaşladı.", "Çip gemisi vaktinde yanaştı. Bilgisayar eksilmedi."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.Glut, "Fabrika ikinci vardiyaya geçiyormuş, bilgisayar bollaşır.", "Fabrika iki vardiya çalışıyor, bilgisayar bollaştı.", "İkinci vardiya kurulamadı. Bilgisayar bollaşmadı."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.DemandBoom, "Okulda bilgisayar dersi açılacakmış, veliler arayışta.", "Bilgisayar dersi açıldı, bütün veliler sırada.", "Ders gelecek döneme kaldı. Veliler acele etmedi."),
            new NewsTemplate(ProductIds.COMPUTER, NewsKind.DemandDrop, "Yeni model çıkacakmış, eskisini alan olmaz.", "Yeni model yolda, kimse eldekini almıyor.", "Yeni model iptal oldu. Eldeki bilgisayarlar gözde."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.Scarcity, "Madenciler işi bırakacakmış, altın azalır.", "Madenciler grevde, külçe altın bulunmuyor.", "Madenciler anlaştı, grev olmadı. Altın bildiğin fiyatta."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.Glut, "Dağda yeni damar bulunmuş diyorlar, altın ucuzlar.", "Dev altın damarı bulundu, piyasaya külçe yağıyor.", "Damar dedikleri pirit çıktı. Altın ucuzlamadı."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.DemandBoom, "Düğün mevsimi erken açılacakmış, takı aranır.", "Düğün mevsimi açıldı, kuyumcular dolup taşıyor.", "Düğünler bahara kaldı. Kuyumcular sakin."),
            new NewsTemplate(ProductIds.GOLD, NewsKind.DemandDrop, "Herkes parasını tarlaya yatıracakmış, altın gözden düşer.", "Para tarlaya aktı, altın gözden düştü.", "Tarla satışı olmadı. Altın yerini korudu."),
            new NewsTemplate(ProductIds.CAR, NewsKind.Scarcity, "Limanda grev konuşuluyor, araba gemisi bekler.", "Limanda grev var, araba gemileri bekliyor.", "Liman işçisi anlaştı, gemi yanaştı. Araba eksilmedi."),
            new NewsTemplate(ProductIds.CAR, NewsKind.Glut, "Gemi dolusu araba geliyormuş, fiyat kırılır.", "Gemi yanaştı, bayiler araba dolu.", "Gemi başka limana gitti. Araba bollaşmadı."),
            new NewsTemplate(ProductIds.CAR, NewsKind.DemandBoom, "Köy yolu asfaltlanacakmış, herkes araba bakar.", "Yol asfaltlandı, bayilere akın var.", "Asfalt gelecek yıla kaldı. Araba soran artmadı."),
            new NewsTemplate(ProductIds.CAR, NewsKind.DemandDrop, "Akaryakıta zam geliyormuş, araba alan düşünür.", "Akaryakıt pahalandı, arabalar bayide kaldı.", "Zam gelmedi. Araba alan yine alıyor."),
            new NewsTemplate("Pazarda sakin bir gün, esnaf çay molasında."),
            new NewsTemplate("Belediye pazarın tentelerini yeniledi."),
            new NewsTemplate("Pazarın kedisi beş yavru doğurdu."),
        };

        public static string GetExpert(string productId) => experts.TryGetValue(productId, out string? name) ? name : "";

        public static NewsTemplate Find(string productId, NewsKind kind) =>
            Templates.First(template => template.ProductId == productId && template.Kind == kind);
    }
}
