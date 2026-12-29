using System;
using System.Linq;
using System.Numerics;

namespace Yawa.Town.Core
{
    /// <summary>Kameranın baktığı nokta ve ekrana sığan genişlik.</summary>
    public readonly struct TownFrame
    {
        /// <summary>Bütün mahallenin göründüğü pazar bakışı.</summary>
        public const string MARKET = "market";

        /// <summary>Kameranın yere eğimi, radyan.</summary>
        public const float TILT = 50f * MathF.PI / 180f;

        private const float MARKET_NUDGE = 2.2f;
        private const float LEAST_FREE_SHARE = 0.15f;

        private TownFrame(Vector3 focus, float width, float lift)
        {
            Focus = focus;
            Width = width;
            Lift = lift;
        }

        public Vector3 Focus { get; }

        /// <summary>Ekran genişliğine sığan metre.</summary>
        public float Width { get; }

        /// <summary>Odağı, üst çubukla alt pencere arasındaki boşluğun ortasına getiren kaydırma (metre).</summary>
        public float Lift { get; }

        /// <param name="viewId">Sekmenin kimliği.</param>
        /// <param name="aspect">Ekran boyunun enine oranı.</param>
        /// <param name="topShare">Üst çubuğun kapladığı pay (0-1).</param>
        /// <param name="bottomShare">Alt pencerenin kapladığı pay (0-1).</param>
        public static TownFrame For(string viewId, float aspect, float topShare, float bottomShare)
        {
            if (!(aspect > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(aspect), "Ekran oranı pozitif olmalı.");
            }

            (Vector3 focus, float wide, float tall) = viewId switch
            {
                MARKET => (new Vector3(TownLayout.MIDDLE + MARKET_NUDGE, 0f, TownLayout.MIDDLE + MARKET_NUDGE), 21.5f, 34f),
                TownLayout.SHOP => (At(TownLayout.SHOP, 0.45f, 1.2f), 9.6f, 6f),
                TownLayout.DEPOT => (At(TownLayout.DEPOT, 0f, 0.6f), 7.6f, 5.4f),
                TownLayout.SQUARE => (At(TownLayout.SQUARE, 0f, 1.2f), 8f, 5.8f),
                _ => throw new ArgumentException($"Bilinmeyen bakış: {viewId}", nameof(viewId)),
            };
            float free = Math.Max(LEAST_FREE_SHARE, 1f - topShare - bottomShare);
            float width = Math.Max(wide, tall / (aspect * free));
            return new TownFrame(focus, width, (topShare - bottomShare) / 2f * aspect * width);
        }

        public static TownFrame Lerp(TownFrame from, TownFrame to, float share) => new TownFrame(
            Vector3.Lerp(from.Focus, to.Focus, share),
            from.Width + ((to.Width - from.Width) * share),
            from.Lift + ((to.Lift - from.Lift) * share));

        private static Vector3 At(string placeId, float side, float up) =>
            TownLayout.Places.First(place => place.Id == placeId).ToTown(new Vector3(side, up, 0f));
    }
}
