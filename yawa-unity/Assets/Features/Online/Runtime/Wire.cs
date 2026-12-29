using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Yawa.Online.Wire
{
    // Sunucudaki yawa_* fonksiyonlarının JSON karşılıkları. Alan adları 20261229000600_api.sql ile aynıdır.

    internal static class WireJson
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            FloatParseHandling = FloatParseHandling.Decimal,
            NullValueHandling = NullValueHandling.Ignore,
        };
    }

    internal sealed class TokenReply
    {
        [JsonProperty("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonProperty("expires_in")]
        public int ExpiresInSeconds { get; set; }
    }

    internal sealed class CommandReply
    {
        public bool Ok { get; set; }

        public string Error { get; set; } = string.Empty;

        public string Id { get; set; } = string.Empty;

        public decimal Amount { get; set; }
    }

    internal sealed class SnapshotReply
    {
        public bool Ok { get; set; }

        public string Error { get; set; } = string.Empty;

        public bool Registered { get; set; }

        public bool NeedsCheckIn { get; set; }

        public MeRow Me { get; set; } = new MeRow();

        public SeasonRow Season { get; set; } = new SeasonRow();

        public MarketSettings Settings { get; set; } = new MarketSettings();

        public List<ProductRow> Products { get; set; } = new List<ProductRow>();

        public List<ListingRow> Listings { get; set; } = new List<ListingRow>();

        public List<InventoryRow> Inventory { get; set; } = new List<InventoryRow>();

        public List<OrderRow> Orders { get; set; } = new List<OrderRow>();

        public List<OfferRow> Offers { get; set; } = new List<OfferRow>();

        public List<CommentRow> Comments { get; set; } = new List<CommentRow>();

        public SideGameRow SideGame { get; set; } = new SideGameRow();

        public List<TraderRow> Traders { get; set; } = new List<TraderRow>();

        public List<NewsRow> News { get; set; } = new List<NewsRow>();

        public List<EventRow> Events { get; set; } = new List<EventRow>();

        public long LastEventId { get; set; }
    }

    internal sealed class MeRow
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal Balance { get; set; }

        public decimal TotalAssets { get; set; }

        public int Rank { get; set; }

        public bool IsNew { get; set; }
    }

    internal sealed class SeasonRow
    {
        public int Number { get; set; }

        public decimal HoursPassed { get; set; }

        public decimal HoursTotal { get; set; }

        public bool IsShowcaseOpen { get; set; }
    }

    internal sealed class MarketSettings
    {
        [JsonProperty("listing_fee_rate")]
        public decimal ListingFeeRate { get; set; }

        [JsonProperty("min_listing_fee")]
        public decimal MinListingFee { get; set; }

        [JsonProperty("min_listing_price_ratio")]
        public decimal MinListingPriceRatio { get; set; }

        [JsonProperty("max_listing_price_ratio")]
        public decimal MaxListingPriceRatio { get; set; }

        [JsonProperty("min_offer_ratio")]
        public decimal MinOfferRatio { get; set; }

        [JsonProperty("always_buy_price_ratio")]
        public decimal AlwaysBuyPriceRatio { get; set; }

        [JsonProperty("never_buy_price_ratio")]
        public decimal NeverBuyPriceRatio { get; set; }

        [JsonProperty("new_trader_min_ratio")]
        public decimal NewTraderMinRatio { get; set; }

        [JsonProperty("new_trader_max_ratio")]
        public decimal NewTraderMaxRatio { get; set; }

        [JsonProperty("brand_required_balance")]
        public decimal BrandRequiredBalance { get; set; }

        [JsonProperty("brand_fee")]
        public decimal BrandFee { get; set; }

        [JsonProperty("min_brand_price")]
        public decimal MinBrandPrice { get; set; }

        [JsonProperty("max_brand_price")]
        public decimal MaxBrandPrice { get; set; }
    }

    internal sealed class ProductRow
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string IconKey { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public decimal? SupplyPrice { get; set; }

        public int SupplyLeft { get; set; }

        public int MarketSupply { get; set; }

        public int DailyDemand { get; set; }

        public List<decimal> History { get; set; } = new List<decimal>();
    }

    internal sealed class ListingRow
    {
        public string Id { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public string SellerId { get; set; } = string.Empty;

        public string SellerName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
    }

    internal sealed class InventoryRow
    {
        public string ProductId { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal AverageCost { get; set; }
    }

    internal sealed class OrderRow
    {
        public string Id { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal Reward { get; set; }

        public bool IsCompleted { get; set; }
    }

    internal sealed class OfferRow
    {
        public string Id { get; set; } = string.Empty;

        public string ListingId { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string BuyerName { get; set; } = string.Empty;

        public string SellerName { get; set; } = string.Empty;

        public bool IsMine { get; set; }

        public int HoursLeft { get; set; }
    }

    internal sealed class TraderRow
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal TotalAssets { get; set; }

        public bool IsFollowed { get; set; }

        public bool IsFollower { get; set; }

        public bool IsBlocked { get; set; }

        public bool IsBot { get; set; }
    }

    internal sealed class NewsRow
    {
        public string Headline { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public string Kind { get; set; } = string.Empty;
    }

    internal sealed class EventRow
    {
        public long Id { get; set; }

        public string Type { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal Amount { get; set; }

        public decimal Profit { get; set; }

        public string TraderName { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;
    }

    internal sealed class CommentRow
    {
        public string Id { get; set; } = string.Empty;

        public string ListingId { get; set; } = string.Empty;

        public string AuthorId { get; set; } = string.Empty;

        public string AuthorName { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public string ReplyToId { get; set; } = string.Empty;
    }

    internal sealed class SideGameRow
    {
        /// <summary>64 bitlik sayı; JSON sayısında basamak kaybetmesin diye metin gelir.</summary>
        public ulong Seed { get; set; }

        public decimal Remaining { get; set; }

        public decimal Limit { get; set; }
    }
}
