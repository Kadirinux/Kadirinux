using System.Collections.Generic;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    /// <summary>Eşyanın nadirlik basamağı. Arayüzde renk ve yanındaki nokta sayısıyla gösterilir.</summary>
    public enum ItemTier
    {
        Common,
        Valuable,
        Rare,
        Legendary,
    }

    /// <summary>
    /// Basamak ürünün kendisine bağlıdır, anlık fiyatına değil: pazar dalgalanınca
    /// eşyanın çerçevesi renk değiştirseydi oyuncu rengi öğrenemezdi.
    /// </summary>
    public static class ItemTiers
    {
        private static readonly IReadOnlyDictionary<string, ItemTier> Known = new Dictionary<string, ItemTier>
        {
            ["ekmek"] = ItemTier.Common,
            ["elma"] = ItemTier.Common,
            ["telefon"] = ItemTier.Valuable,
            ["bilgisayar"] = ItemTier.Valuable,
            ["altin"] = ItemTier.Rare,
            ["araba"] = ItemTier.Rare,
        };

        public static ItemTier Get(string productId, ProductKind kind)
        {
            if (kind == ProductKind.Collection)
            {
                return ItemTier.Legendary;
            }

            // Oyuncunun kendi markası en az değerli sayılır; bilinmeyen standart mal ise sıradandır.
            ItemTier fallback = kind == ProductKind.Brand ? ItemTier.Valuable : ItemTier.Common;
            return Known.TryGetValue(productId, out ItemTier tier) ? tier : fallback;
        }
    }
}
