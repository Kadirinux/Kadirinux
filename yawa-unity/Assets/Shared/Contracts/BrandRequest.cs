namespace Yawa.Shared.Contracts
{
    public sealed class BrandRequest
    {
        public const int MinNameLength = 2;
        public const int MaxNameLength = 20;

        private BrandRequest(string brandName, string productName, decimal basePrice)
        {
            BrandName = brandName;
            ProductName = productName;
            BasePrice = basePrice;
        }

        public string BrandName { get; }

        public string ProductName { get; }

        public decimal BasePrice { get; }

        /// <summary>Form girdisini doğrular; hata varsa oyuncuya gösterilecek mesajı verir.</summary>
        public static bool TryCreate(
            string? brandName,
            string? productName,
            decimal basePrice,
            out BrandRequest? request,
            out string error)
        {
            request = null;
            string trimmedBrand = (brandName ?? string.Empty).Trim();
            string trimmedProduct = (productName ?? string.Empty).Trim();

            if (!IsValidName(trimmedBrand))
            {
                error = $"Marka adı {MinNameLength} ile {MaxNameLength} harf arasında olmalı.";
                return false;
            }

            if (!IsValidName(trimmedProduct))
            {
                error = $"Ürün adı {MinNameLength} ile {MaxNameLength} harf arasında olmalı.";
                return false;
            }

            if (basePrice <= 0m)
            {
                error = "Taban fiyat sıfırdan büyük olmalı.";
                return false;
            }

            error = string.Empty;
            request = new BrandRequest(trimmedBrand, trimmedProduct, basePrice);
            return true;
        }

        // '<' engellenir: UI Toolkit etiketleri zengin metin olarak yorumlar.
        private static bool IsValidName(string name) =>
            name.Length >= MinNameLength && name.Length <= MaxNameLength && name.IndexOf('<') < 0;
    }
}
