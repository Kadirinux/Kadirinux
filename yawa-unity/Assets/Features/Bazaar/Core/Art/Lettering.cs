using System;
using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Core
{
    public enum Align { Left, Center, Right }

    /// <summary>
    /// Yazıyı şekil olarak çizer. Böylece harfler tabelayla birlikte eğilir, zıplar, kontur alır ve
    /// Unity ile önizlemede birebir aynı görünür. Harf ağları Tools/FontBake ile üretilir.
    /// </summary>
    public sealed class Lettering
    {
        private const float Units = 2000f;

        private sealed class Shape
        {
            public Shape(Point[] points, int[] ringEnds, ushort[] triangles)
            {
                Points = points;
                RingEnds = ringEnds;
                Triangles = triangles;
            }

            public Point[] Points { get; }
            public int[] RingEnds { get; }
            public ushort[] Triangles { get; }
        }

        private readonly struct Glyph
        {
            public Glyph(float advance, Shape face, Shape outline)
            {
                Advance = advance;
                Face = face;
                Outline = outline;
            }

            public float Advance { get; }
            public Shape Face { get; }
            public Shape Outline { get; }
        }

        private readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
        private readonly Dictionary<(string, int), string[]> wrapped = new Dictionary<(string, int), string[]>();
        private readonly float space;

        /// <summary>İki yazı tipinin aynı metni depoda karışmasın diye.</summary>
        private readonly int salt;

        private Lettering(string data)
        {
            salt = data.Length * 7919;
            byte[] bytes = Convert.FromBase64String(data);
            int at = 0;
            int count = ReadNumber(bytes, ref at);
            space = ReadNumber(bytes, ref at) / Units;
            for (int index = 0; index < count; index++)
            {
                var character = (char)ReadNumber(bytes, ref at);
                float advance = ReadNumber(bytes, ref at) / Units;
                glyphs[character] = new Glyph(advance, ReadShape(bytes, ref at), ReadShape(bytes, ref at));
            }
        }

        /// <summary>Elle boyanmış tabela yazısı: başlık, sayı ve düğmeler.</summary>
        public static Lettering Sign { get; } = new Lettering(GlyphData.Display);

        /// <summary>Balon ve açıklama yazısı.</summary>
        public static Lettering Talk { get; } = new Lettering(GlyphData.Body);

        /// <summary>Yazılmak istenip tipte bulunmayan harfler. Testler bunun boş kaldığını denetler.</summary>
        internal static HashSet<char> Missing { get; } = new HashSet<char>();

        public bool Has(char character) => character == ' ' || glyphs.ContainsKey(character);

        public float Measure(string text, float size)
        {
            float width = 0f;
            foreach (char character in text)
            {
                if (glyphs.TryGetValue(character, out Glyph glyph))
                {
                    width += glyph.Advance;
                    continue;
                }

                width += space;
                if (character != ' ')
                {
                    Missing.Add(character);
                }
            }

            return width * size;
        }

        /// <param name="y">Satırın taban çizgisi.</param>
        public void Draw(Painter p, string text, float x, float y, float size, Ink color, Align align = Align.Left)
        {
            p.Push().Move(x - Shift(text, size, align), y);
            Prints.Draw(p, text, Prints.Pack(color) ^ salt, size, 0f, scratch => Fill(scratch, text, size, color));
            p.Pop();
        }

        private void Fill(Painter p, string text, float size, Ink color)
        {
            foreach ((Glyph glyph, float left) in Lay(text, 0f, size, Align.Left))
            {
                Stamp(p, glyph.Face, left, 0f, size, color);
            }
        }

        private float Shift(string text, float size, Align align) => align == Align.Left ? 0f : Measure(text, size) * (align == Align.Center ? 0.5f : 1f);

        /// <summary>Kalın konturlu, alt dudaklı yazı.</summary>
        public void DrawBold(Painter p, string text, float x, float y, float size, Ink face, Ink edge, Align align = Align.Center, float lip = 0.07f)
        {
            p.Push().Move(x - Shift(text, size, align), y);
            Prints.Draw(p, text, (Prints.Pack(face) * 31) ^ Prints.Pack(edge) ^ salt, size, 1f + lip, scratch =>
            {
                foreach ((Glyph glyph, float left) in Lay(text, 0f, size, Align.Left))
                {
                    Stamp(scratch, glyph.Outline, left, size * lip, size, edge);
                    Stamp(scratch, glyph.Outline, left, 0f, size, edge);
                }

                Fill(scratch, text, size, face);
            });
            p.Pop();
        }

        /// <summary>Satırlara böler, y ilk satırın taban çizgisidir. Dönen değer satır sayısıdır.</summary>
        public int DrawBlock(Painter p, string text, float x, float y, float size, float width, float lineHeight, Ink color, Align align = Align.Left)
        {
            string[] lines = Wrap(text, size, width);
            for (int index = 0; index < lines.Length; index++)
            {
                Draw(p, lines[index], x, y + (index * lineHeight), size, color, align);
            }

            return lines.Length;
        }

        public string[] Wrap(string text, float size, float width)
        {
            (string, int) key = (text, (int)(width / size * 100f));
            if (wrapped.TryGetValue(key, out string[]? known))
            {
                return known;
            }

            var lines = new List<string>();
            string line = string.Empty;
            foreach (string word in text.Split(' '))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Measure(longer, size) > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = longer;
                }
            }

            lines.Add(line);
            return wrapped[key] = lines.ToArray();
        }

        /// <summary>Sığmayan yazıyı küçültür; uzun isim tabeladan taşmaz.</summary>
        public float Fit(string text, float size, float width) => Math.Min(size, size * width / Math.Max(1f, Measure(text, size)));

        private IEnumerable<(Glyph Glyph, float Left)> Lay(string text, float x, float size, Align align)
        {
            float left = x - (align == Align.Left ? 0f : Measure(text, size) * (align == Align.Center ? 0.5f : 1f));
            foreach (char character in text)
            {
                if (glyphs.TryGetValue(character, out Glyph glyph))
                {
                    yield return (glyph, left);
                    left += glyph.Advance * size;
                }
                else
                {
                    left += space * size;
                }
            }
        }

        private static void Stamp(Painter p, Shape shape, float x, float y, float size, Ink color) =>
            p.Push().Move(x, y).Scale(size, size).Mesh(shape.Points, shape.RingEnds, shape.Triangles, color).Pop();

        private static Shape ReadShape(byte[] bytes, ref int at)
        {
            var points = new List<Point>();
            var ends = new int[bytes[at++]];
            for (int ring = 0; ring < ends.Length; ring++)
            {
                for (int left = ReadNumber(bytes, ref at); left > 0; left--)
                {
                    float x = (short)ReadNumber(bytes, ref at) / Units, y = (short)ReadNumber(bytes, ref at) / Units;
                    points.Add(new Point(x, y));
                }

                ends[ring] = points.Count;
            }

            var triangles = new ushort[ReadNumber(bytes, ref at)];
            for (int index = 0; index < triangles.Length; index++)
            {
                triangles[index] = (ushort)ReadNumber(bytes, ref at);
            }

            return new Shape(points.ToArray(), ends, triangles);
        }

        private static int ReadNumber(byte[] bytes, ref int at)
        {
            int value = bytes[at] | (bytes[at + 1] << 8);
            at += 2;
            return value;
        }
    }
}
