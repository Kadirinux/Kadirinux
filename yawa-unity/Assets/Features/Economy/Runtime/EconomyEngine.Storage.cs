#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Depo sınırı: her malı biriktirmek mümkün olmasın, oyuncu neye yer ayıracağını seçsin.</summary>
    public sealed partial class EconomyEngine
    {
        public int GetSpace(string productId)
        {
            foreach (ProductDefinition definition in Config.Products)
            {
                if (definition.Id == productId)
                {
                    return definition.Space;
                }
            }

            return Config.BrandProductSpace;
        }

        /// <summary>Kasabada açılan her bina depoyu büyütür.</summary>
        public int GetStorageCapacity(Trader trader) =>
            Config.StorageCapacity + (Config.Dreams.Count(dream => IsDreamCompleted(trader, dream.Id)) * Config.StoragePerDream);

        /// <summary>Depodaki ve tezgâhtaki malların kapladığı yer.</summary>
        public int GetUsedStorage(Trader trader)
        {
            int used = 0;
            foreach (KeyValuePair<string, InventoryItem> entry in trader.Inventory)
            {
                used += GetSpace(entry.Key) * entry.Value.Quantity;
            }

            foreach (Listing listing in State.Listings)
            {
                if (listing.SellerId == trader.Id)
                {
                    used += GetSpace(listing.ProductId) * listing.Quantity;
                }
            }

            return used;
        }

        /// <summary>Bu maldan daha kaç adet sığar. Eski kayıtta depo taşmış olabilir; o zaman 0 döner.</summary>
        public int GetRoomFor(Trader trader, string productId)
        {
            int space = GetSpace(productId);
            if (space == 0)
            {
                return Config.MaxQuantityPerCommand;
            }

            return System.Math.Max(0, GetStorageCapacity(trader) - GetUsedStorage(trader)) / space;
        }

        private bool HasRoomFor(Trader trader, string productId, int quantity) => quantity <= GetRoomFor(trader, productId);
    }
}
