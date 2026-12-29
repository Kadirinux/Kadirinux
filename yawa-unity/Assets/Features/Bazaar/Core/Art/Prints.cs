using System;
using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Değişmeyen çizimlerin kalıp deposu. Zayıf telefonda kare süresinin çoğu harf ve eşya köşelerini yeniden
    /// hesaplamaya giderdi; kalıp yalnızca taşınır.
    /// </summary>
    internal static class Prints
    {
        private const int MaxPrints = 500;

        private static readonly Dictionary<(string, int, float, float), Print> Known = new Dictionary<(string, int, float, float), Print>();
        private static readonly Painter Scratch = new Painter();

        public static void Draw(Painter p, string name, int variant, float width, float height, Action<Painter> draw)
        {
            (string, int, float, float) key = (name, variant, width, height);
            if (!Known.TryGetValue(key, out Print? print) || Scratch.PixelSize != p.PixelSize)
            {
                // Sayaç gibi sürekli değişen yazılar depoyu şişirmesin.
                if (Known.Count > MaxPrints || Scratch.PixelSize != p.PixelSize)
                {
                    Known.Clear();
                }

                Scratch.PixelSize = p.PixelSize;
                Scratch.Clear();
                draw(Scratch);
                print = Scratch.Copy();
                Known[key] = print;
            }

            p.Stamp(print);
        }

        public static int Pack(Ink ink) =>
            ((int)(ink.A * 255f) << 24) | ((int)(ink.R * 255f) << 16) | ((int)(ink.G * 255f) << 8) | (int)(ink.B * 255f);
    }
}
