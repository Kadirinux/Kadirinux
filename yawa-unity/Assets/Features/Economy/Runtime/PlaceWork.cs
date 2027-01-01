#nullable enable
namespace Yawa.Economy
{
    /// <summary>
    /// Açılan yerin oyuncu için yaptığı iş. Hiçbiri kendiliğinden işlemez: oyuncu yere gider ve işini yaptırır,
    /// böylece kasaba seyredilen bir resim değil, ticaretin alet çantası olur.
    /// </summary>
    public enum PlaceWork
    {
        None,

        /// <summary>Bedava ekmek pişirir.</summary>
        Bake,

        /// <summary>Ekmeği elmayla takas eder.</summary>
        Swap,

        /// <summary>Seçilen malın toptan fiyatını o günlüğüne indirir.</summary>
        CallWholesaler,

        /// <summary>Bir gün boyunca müşterilerin bir kısmını önce oyuncunun tezgâhına gönderir.</summary>
        HandOutFlyers,

        /// <summary>Seçilen malın gününü ilan eder: bir gün boyunca isteyeni ve fiyatı artar.</summary>
        DeclareDay,

        /// <summary>Malı komşu köye götürüp piyasanın üstünde satar; para kamyon dönünce gelir.</summary>
        SendTruck,

        /// <summary>Öteki yerler günde bir kez daha çalışır. Kendi düğmesi yoktur.</summary>
        WorkTwice,
    }

    /// <summary>Bir yeri açan ticaret işinin türü. Mal ya da para verilmez, oyuncu her zamanki alım satımıyla ilerler.</summary>
    public enum DeedKind
    {
        /// <summary>Bu maldan satılan adet; kârı önemsizdir.</summary>
        SellGoods,

        /// <summary>Kârlı satışlardan kazanılan toplam; zarar ilerlemeyi geri almaz.</summary>
        EarnProfit,

        DeliverOrders,

        /// <summary>Kabul edilen pazarlık; oyuncu alıcı da satıcı da olabilir.</summary>
        StrikeDeals,
    }

    public sealed class Deed
    {
        public Deed(DeedKind kind, int target, string productId = "")
        {
            Kind = kind;
            Target = target;
            ProductId = productId;
        }

        public DeedKind Kind { get; }

        public int Target { get; }

        /// <summary>Boşsa her mal sayılır.</summary>
        public string ProductId { get; }

        /// <summary>Kayıttaki adı. Sıradan bağımsızdır ki işler yeniden dizilince ilerleme karışmasın.</summary>
        public string Key => ProductId.Length == 0 ? Kind.ToString() : $"{Kind}:{ProductId}";
    }
}
