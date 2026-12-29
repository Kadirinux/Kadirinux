namespace Yawa.Companions.Core
{
    /// <summary>Eşlikçinin ekranda nerede duracağı. Birim, panel pikselidir.</summary>
    public static class CompanionPlacement
    {
        /// <summary>Konuşan en uzun karakter, üç satırlık balon ve isim etiketi.</summary>
        public const float NeededHeight = 260f;

        /// <summary>Üstte bildirim ve "Öğreticiyi geç" düğmesi durur.</summary>
        public const float TopReserve = 64f;

        /// <summary>
        /// Karakter sekme çubuğunun üstünde durur; dokunulacak öğe oradaysa onun üst kenarına çıkar.
        /// Öğenin üstünde yer kalmıyorsa false döner: örtmektense saklanır.
        /// </summary>
        /// <param name="obstacleTop">Örtülmemesi gereken öğenin üst kenarı (yukarıdan); yoksa null.</param>
        /// <param name="obstacleBottom">Aynı öğenin alt kenarı.</param>
        public static bool TryGetBottomInset(float panelHeight, float defaultInset, float? obstacleTop, float? obstacleBottom, out float inset)
        {
            inset = defaultInset;
            if (obstacleTop == null || obstacleBottom == null) return true;
            float floor = panelHeight - defaultInset;
            bool overlaps = obstacleTop.Value < floor && obstacleBottom.Value > floor - NeededHeight;
            if (!overlaps) return true;
            inset = panelHeight - obstacleTop.Value;
            return obstacleTop.Value - TopReserve >= NeededHeight;
        }
    }
}
