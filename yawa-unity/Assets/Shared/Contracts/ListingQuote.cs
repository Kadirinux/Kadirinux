namespace Yawa.Shared.Contracts
{
    public enum SaleOutlook
    {
        Quick,
        Slow,
        Unlikely,
    }

    public sealed class ListingQuote
    {
        public ListingQuote(decimal fee, decimal profit, SaleOutlook outlook)
        {
            Fee = fee;
            Profit = profit;
            Outlook = outlook;
        }

        public decimal Fee { get; }

        /// <summary>Bütün adetler satılırsa kalan kâr; zararsa eksi.</summary>
        public decimal Profit { get; }

        public SaleOutlook Outlook { get; }
    }
}
