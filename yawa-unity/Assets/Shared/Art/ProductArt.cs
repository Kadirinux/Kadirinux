using System;
using System.Collections.Generic;

namespace Yawa.Shared.Art
{
    /// <summary>Taslaktaki emojilerin yerini alan ürün çizimleri. Ürün kimlikleri taslakla aynıdır.</summary>
    public static class ProductArt
    {
        private const string Outline = "#3C3C3C";

        private static readonly Dictionary<string, Action<IIconCanvas>> Painters = new Dictionary<string, Action<IIconCanvas>>
        {
            ["elma"] = DrawApple,
            ["ekmek"] = DrawBread,
            ["telefon"] = DrawPhone,
            ["bilgisayar"] = DrawComputer,
            ["altin"] = DrawGoldBar,
            ["araba"] = DrawCar,
            ["altin_tac"] = DrawCrown,
            ["elmas_kilic"] = DrawSword,
            ["ejderha_yumurtasi"] = DrawDragonEgg,
        };

        public static IEnumerable<string> KnownProductIds => Painters.Keys;

        /// <summary>Çizimi olmayan ürünler (oyuncu markaları) koli olarak gösterilir.</summary>
        public static void Draw(string productId, IIconCanvas canvas)
        {
            Action<IIconCanvas> painter = Painters.TryGetValue(productId, out Action<IIconCanvas>? known) ? known : DrawCrate;
            painter(canvas);
        }

        private static void DrawApple(IIconCanvas canvas)
        {
            canvas.RoundRect("#7A4B2A", 47, 8, 7, 24, 3);
            canvas.Polygon("#58CC02", 54, 22, 62, 10, 80, 8, 74, 22, 62, 27);
            canvas.Circle("#D93636", 36, 57, 27);
            canvas.Circle("#D93636", 64, 57, 27);
            canvas.RoundRect("#D93636", 26, 55, 48, 37, 18);
            canvas.Circle("#FF5A5A", 37, 54, 22);
            canvas.Circle("#FF5A5A", 61, 54, 22);
            canvas.RoundRect("#FF5A5A", 28, 54, 42, 32, 15);
            canvas.Circle("#FFB3A8", 30, 47, 6);
        }

        private static void DrawBread(IIconCanvas canvas)
        {
            canvas.RoundRect("#A8641F", 8, 32, 84, 50, 25);
            canvas.RoundRect("#E09A45", 8, 26, 84, 48, 24);
            canvas.Polygon("#F8D79A", 27, 36, 35, 34, 43, 60, 35, 63);
            canvas.Polygon("#F8D79A", 47, 35, 55, 33, 63, 59, 55, 62);
            canvas.Polygon("#F8D79A", 67, 37, 75, 36, 80, 55, 73, 60);
        }

        private static void DrawPhone(IIconCanvas canvas)
        {
            canvas.RoundRect("#24303F", 26, 8, 48, 86, 10);
            canvas.RoundRect("#3E5168", 26, 5, 48, 84, 10);
            canvas.RoundRect("#FFE9A6", 32, 15, 36, 58, 4);
            canvas.Polygon("#58CC02", 32, 60, 44, 44, 52, 54, 68, 32, 68, 73, 32, 73);
            canvas.Circle("#FAF9F5", 50, 81, 4);
        }

        private static void DrawComputer(IIconCanvas canvas)
        {
            canvas.RoundRect("#8C8577", 40, 66, 20, 18, 2);
            canvas.RoundRect("#6E685C", 26, 82, 48, 9, 4);
            canvas.RoundRect("#B9B2A3", 8, 14, 84, 58, 8);
            canvas.RoundRect("#E9E4D8", 8, 10, 84, 58, 8);
            canvas.RoundRect("#2F4A3A", 16, 18, 68, 42, 4);
            canvas.RoundRect("#8EE04B", 23, 26, 30, 5, 2);
            canvas.RoundRect("#8EE04B", 23, 36, 44, 5, 2);
            canvas.RoundRect("#8EE04B", 23, 46, 20, 5, 2);
        }

        private static void DrawGoldBar(IIconCanvas canvas)
        {
            canvas.Polygon("#C98B00", 6, 80, 20, 44, 80, 44, 94, 80);
            canvas.Polygon("#FFC800", 6, 74, 20, 38, 80, 38, 94, 74);
            canvas.Polygon("#FFE27A", 20, 38, 30, 24, 72, 24, 80, 38);
            canvas.RoundRect("#E5A400", 32, 50, 36, 12, 4);
        }

        private static void DrawCar(IIconCanvas canvas)
        {
            canvas.Polygon("#C96A00", 22, 46, 34, 24, 68, 24, 82, 46);
            canvas.Polygon("#FFF3D1", 30, 44, 38, 30, 49, 30, 49, 44);
            canvas.Polygon("#FFF3D1", 54, 44, 54, 30, 65, 30, 74, 44);
            canvas.RoundRect("#C96A00", 5, 46, 90, 30, 10);
            canvas.RoundRect("#FF9600", 5, 42, 90, 28, 10);
            canvas.RoundRect("#FFE27A", 84, 48, 9, 9, 4);
            foreach (float centerX in new[] { 27f, 73f })
            {
                canvas.Circle(Outline, centerX, 73, 13);
                canvas.Circle("#E2DFD7", centerX, 73, 6);
            }
        }

        private static void DrawCrown(IIconCanvas canvas)
        {
            canvas.Polygon("#E5A400", 10, 32, 30, 52, 50, 18, 70, 52, 90, 32, 82, 82, 18, 82);
            canvas.Polygon("#FFC800", 10, 28, 30, 48, 50, 14, 70, 48, 90, 28, 82, 72, 18, 72);
            canvas.Circle("#FFE27A", 10, 27, 6);
            canvas.Circle("#FFE27A", 50, 13, 6);
            canvas.Circle("#FFE27A", 90, 27, 6);
            canvas.Circle("#FF4B4B", 50, 58, 7);
            canvas.Circle("#58CC02", 31, 61, 5);
            canvas.Circle("#58CC02", 69, 61, 5);
        }

        private static void DrawSword(IIconCanvas canvas)
        {
            canvas.Polygon("#9FB2C6", 84, 6, 94, 16, 46, 66, 34, 54);
            canvas.Polygon("#DCE7F2", 84, 6, 89, 11, 40, 60, 34, 54);
            canvas.Polygon("#E5A400", 24, 46, 32, 42, 58, 68, 54, 76);
            canvas.Polygon("#7A4B2A", 34, 58, 42, 66, 22, 86, 14, 78);
            canvas.Circle("#CE82FF", 16, 84, 9);
        }

        private static void DrawDragonEgg(IIconCanvas canvas)
        {
            canvas.Circle("#7D46B8", 50, 62, 32);
            canvas.Polygon("#7D46B8", 20, 52, 30, 26, 42, 10, 50, 6, 58, 10, 70, 26, 80, 52);
            canvas.Circle("#CE82FF", 48, 60, 27);
            canvas.Polygon("#CE82FF", 23, 50, 32, 28, 42, 15, 49, 12, 56, 16, 65, 30, 73, 50);
            canvas.Polygon("#FFC800", 48, 30, 57, 42, 48, 54, 39, 42);
            canvas.Polygon("#FFC800", 34, 54, 41, 64, 34, 74, 27, 64);
            canvas.Polygon("#FFC800", 61, 54, 68, 64, 61, 74, 54, 64);
        }

        private static void DrawCrate(IIconCanvas canvas)
        {
            canvas.RoundRect("#8F5A24", 12, 20, 76, 70, 8);
            canvas.RoundRect("#D69A55", 12, 15, 76, 68, 8);
            canvas.RoundRect("#B67A38", 12, 38, 76, 6, 0);
            canvas.RoundRect("#F6E3BF", 40, 15, 20, 38, 2);
        }
    }
}
