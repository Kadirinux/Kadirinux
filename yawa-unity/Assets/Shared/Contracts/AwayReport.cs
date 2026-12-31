using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Shared.Contracts
{
    /// <summary>Oyuncu yokken tezgâhında olanlar. Boş satış listesi kötü haber değildir.</summary>
    public sealed class AwayReport
    {
        public AwayReport(TimeSpan away, IReadOnlyList<AwaySale> sales)
        {
            Away = away;
            Sales = sales;
        }

        /// <summary>Gerçek zamanda yokluk; satış üst sınırını aşmış olabilir.</summary>
        public TimeSpan Away { get; }

        public IReadOnlyList<AwaySale> Sales { get; }

        public decimal Total => Sales.Sum(sale => sale.Amount);
    }

    public sealed class AwaySale
    {
        public AwaySale(string productId, string productName, int quantity, decimal amount, decimal profit)
        {
            ProductId = productId;
            ProductName = productName;
            Quantity = quantity;
            Amount = amount;
            Profit = profit;
        }

        public string ProductId { get; }

        public string ProductName { get; }

        public int Quantity { get; }

        public decimal Amount { get; }

        public decimal Profit { get; }
    }
}
