using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Yawa.Town.Core
{
    /// <summary>Mahallede dokunulabilen bir yer.</summary>
    public sealed class TownPlace
    {
        internal TownPlace(string id, int column, int row, float turn, float signHeight, bool isLandmark)
        {
            Id = id;
            X = column * TownLayout.BLOCK;
            Z = row * TownLayout.BLOCK;
            Turn = turn;
            SignHeight = signHeight;
            IsLandmark = isLandmark;
        }

        /// <summary>Ürün dükkânında ürünün, sekme yerinde ekranın kimliği.</summary>
        public string Id { get; }

        public float X { get; }

        public float Z { get; }

        /// <summary>Y ekseninde dönüş, radyan.</summary>
        public float Turn { get; }

        /// <summary>Tabelanın durduğu yükseklik.</summary>
        public float SignHeight { get; }

        /// <summary>Ürün dükkânı değil, bir sekmenin mahalledeki yeri.</summary>
        public bool IsLandmark { get; }

        /// <summary>Yapının kendi noktasını (sağ, yukarı, ön) mahalledeki yerine çevirir.</summary>
        public Vector3 ToTown(Vector3 local) => Vector3.Transform(local, Matrix4x4.CreateRotationY(Turn)) + new Vector3(X, 0f, Z);
    }

    /// <summary>
    /// Mahallenin planı. Kamera (+x, +z) köşesinden baktığı için ürün dükkânları ekranda iki sütun,
    /// sekme yerleri ortadaki sütunda alt alta görünür.
    /// </summary>
    public static class TownLayout
    {
        public const float BLOCK = 10f;
        public const float MIDDLE = 1.5f * BLOCK;
        public const string SQUARE = "season";
        public const string SHOP = "shop";
        public const string DEPOT = "storage";

        private const float TO_X = MathF.PI / 2f;
        private const float TO_CAMERA = MathF.PI / 4f;

        public static readonly IReadOnlyList<TownPlace> Places = new[]
        {
            new TownPlace("elma", 0, 1, TO_X, 4.2f, false),
            new TownPlace("ekmek", 1, 0, 0f, 5.4f, false),
            new TownPlace("telefon", 1, 2, TO_X, 6.6f, false),
            new TownPlace("bilgisayar", 2, 1, 0f, 8.3f, false),
            new TownPlace("altin", 2, 3, TO_X, 6.2f, false),
            new TownPlace("araba", 3, 2, 0f, 4.5f, false),
            new TownPlace(SQUARE, 1, 1, TO_CAMERA, 3.4f, true),
            new TownPlace(SHOP, 2, 2, TO_CAMERA, 4.4f, true),
            new TownPlace(DEPOT, 3, 3, TO_CAMERA, 3f, true),
        };

        public static IReadOnlyList<Vector3> StallSlots => Landmarks.StallSlots;

        public static IReadOnlyList<Vector3> DepotSlots => Landmarks.DepotSlots;

        public static IReadOnlyList<Vector3> PodiumSlots => Landmarks.PodiumSlots;

        internal static TownPlace? FindAt(float x, float z) => Places.FirstOrDefault(place => place.X == x && place.Z == z);
    }
}
