using System;

namespace Yawa.Companions.Core
{
    /// <summary>Bir kez çizilip çok kez basılan kalıp: yazı, eşya, tente.</summary>
    public sealed class Print
    {
        internal Print(Point[] points, Ink[] colors, ushort[] indices)
        {
            Points = points;
            Colors = colors;
            Indices = indices;
        }

        internal Point[] Points { get; }
        internal Ink[] Colors { get; }
        internal ushort[] Indices { get; }
    }

    /// <summary>
    /// Vektör şekilleri köşe renkli üçgenlere çevirir. Karakterler doku kullanmadığı için her
    /// ekran yoğunluğunda keskin kalır ve tek bir ağ (mesh) olarak çizilir.
    /// Şekil kurma zinciri: <c>Begin().To(..).To(..).Blob().Fill(renk)</c>.
    /// Kare başına bellek ayırmamak için bütün diziler yeniden kullanılır.
    /// </summary>
    public sealed class Painter
    {
        public const int MaxVertices = 65000;
        private const int MaxPathPoints = 512;
        private const int SplineSteps = 6;
        private const int MaxTransformDepth = 24;

        public Point[] Positions { get; private set; } = new Point[4096];
        public Ink[] Colors { get; private set; } = new Ink[4096];
        public ushort[] Indices { get; private set; } = new ushort[12288];
        public int VertexCount { get; private set; }
        public int IndexCount { get; private set; }

        /// <summary>Bir ekran pikselinin çizim uzayındaki boyu; kenar yumuşatma genişliğini belirler.</summary>
        public float PixelSize { get; set; } = 1f;

        private readonly Point[] _path = new Point[MaxPathPoints];
        private readonly Point[] _scratch = new Point[MaxPathPoints];
        private readonly Point[] _normals = new Point[MaxPathPoints];
        private readonly Point[] _clip = new Point[MaxPathPoints];
        private readonly int[] _ring = new int[MaxPathPoints];
        private readonly Matrix[] _stack = new Matrix[MaxTransformDepth];
        private int _count;
        private int _clipCount;
        private int _depth;
        private Matrix _matrix = Matrix.Identity;

        private struct Matrix
        {
            public float A, B, C, D, E, F;
            public static readonly Matrix Identity = new Matrix { A = 1f, D = 1f };
            public Point Apply(float x, float y) => new Point(A * x + C * y + E, B * x + D * y + F);
            public float Scale => (float)Math.Sqrt(Math.Abs(A * D - B * C));

            public Matrix Then(float a, float b, float c, float d, float e, float f) => new Matrix
            {
                A = A * a + C * b, B = B * a + D * b,
                C = A * c + C * d, D = B * c + D * d,
                E = A * e + C * f + E, F = B * e + D * f + F
            };
        }

        public void Clear()
        {
            VertexCount = 0;
            IndexCount = 0;
            _count = 0;
            _clipCount = 0;
            _depth = 0;
            _matrix = Matrix.Identity;
        }

        // ---------------------------------------------------------------- dönüşümler

        public Painter Push()
        {
            if (_depth >= MaxTransformDepth) throw new InvalidOperationException("Dönüşüm yığını doldu.");
            _stack[_depth++] = _matrix;
            return this;
        }

        public Painter Pop()
        {
            if (_depth == 0) throw new InvalidOperationException("Push çağrılmadan Pop çağrıldı.");
            _matrix = _stack[--_depth];
            return this;
        }

        public Painter Move(float x, float y)
        {
            _matrix = _matrix.Then(1f, 0f, 0f, 1f, x, y);
            return this;
        }

        public Painter Turn(float radians)
        {
            float cos = Maths.Cos(radians), sin = Maths.Sin(radians);
            _matrix = _matrix.Then(cos, sin, -sin, cos, 0f, 0f);
            return this;
        }

        public Painter Scale(float x, float y)
        {
            _matrix = _matrix.Then(x, 0f, 0f, y, 0f, 0f);
            return this;
        }

        /// <summary>Verilen noktayı eksen alarak döndürür.</summary>
        public Painter TurnAt(float x, float y, float radians) => Move(x, y).Turn(radians).Move(-x, -y);

        // ---------------------------------------------------------------- yol kurma

        public Painter Begin()
        {
            _count = 0;
            return this;
        }

        public Painter To(float x, float y)
        {
            if (_count < MaxPathPoints) _path[_count++] = _matrix.Apply(x, y);
            return this;
        }

        public Painter To(Point p) => To(p.X, p.Y);

        /// <summary>Noktaları kapalı ve yumuşak bir eğriye (Catmull-Rom) çevirir.</summary>
        public Painter Blob() => Spline(true);

        /// <summary>Noktaları açık ve yumuşak bir eğriye çevirir.</summary>
        public Painter Curve() => Spline(false);

        private Painter Spline(bool closed)
        {
            int n = _count;
            if (n < 3) return this;
            Array.Copy(_path, _scratch, n);
            _count = 0;
            int spans = closed ? n : n - 1;
            for (int i = 0; i < spans; i++)
            {
                Point a = _scratch[closed ? (i + n - 1) % n : Math.Max(0, i - 1)];
                Point b = _scratch[i];
                Point c = _scratch[(i + 1) % n];
                Point d = _scratch[closed ? (i + 2) % n : Math.Min(n - 1, i + 2)];
                for (int s = 0; s < SplineSteps && _count < MaxPathPoints; s++)
                {
                    float t = s / (float)SplineSteps, t2 = t * t, t3 = t2 * t;
                    _path[_count++] = (b * 2f + (c - a) * t + (a * 2f - b * 5f + c * 4f - d) * t2
                                       + (b * 3f - a - c * 3f + d) * t3) * 0.5f;
                }
            }

            if (!closed && _count < MaxPathPoints) _path[_count++] = _scratch[n - 1];
            return this;
        }

        public Painter Ellipse(float x, float y, float rx, float ry, float rotation = 0f)
        {
            Begin();
            float size = Math.Max(rx, ry) * _matrix.Scale / Math.Max(PixelSize, 0.001f);
            int steps = (int)Maths.Clamp(size * 0.7f + 10f, 12f, 44f);
            float cos = Maths.Cos(rotation), sin = Maths.Sin(rotation);
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Maths.Tau / steps, u = Maths.Cos(angle) * rx, v = Maths.Sin(angle) * ry;
                To(x + u * cos - v * sin, y + u * sin + v * cos);
            }

            return this;
        }

        public Painter RoundRect(float x, float y, float width, float height, float radius)
        {
            const int CornerSteps = 7;
            radius = Math.Min(radius, Math.Min(width, height) * 0.5f);
            Begin();
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 1 || corner == 2 ? x + radius : x + width - radius;
                float cy = corner < 2 ? y + height - radius : y + radius;
                for (int i = 0; i <= CornerSteps; i++)
                {
                    float angle = (corner + i / (float)CornerSteps) * Maths.Tau / 4f;
                    To(cx + Maths.Cos(angle) * radius, cy + Maths.Sin(angle) * radius);
                }
            }

            return this;
        }

        // ---------------------------------------------------------------- boyama

        /// <summary>Geçerli dışbükey yolu maske yapar; sonraki dolgular bunun içinde kalır.</summary>
        public Painter ClipHere()
        {
            Array.Copy(_path, _clip, _count);
            _clipCount = _count;
            return this;
        }

        public Painter EndClip()
        {
            _clipCount = 0;
            return this;
        }

        public Painter Fill(Ink color)
        {
            if (_clipCount > 2)
            {
                // Yol bozulmasın diye kesilmiş kopya üzerinde çalışılır.
                int count = ClipPath();
                FillPolygon(_scratch, count, color);
            }
            else
            {
                FillPolygon(_path, _count, color);
            }

            return this;
        }

        /// <summary>Dışbükey yolu yukarıdan aşağıya iki renk arasında geçişle doldurur; gökyüzü ve ışık içindir.</summary>
        public Painter FillFade(Ink top, Ink bottom, float topY, float bottomY)
        {
            int n = _count, start = VertexCount;
            if (n < 3 || !Reserve(n, n * 3)) return this;
            float from = _matrix.Apply(0f, topY).Y, to = _matrix.Apply(0f, bottomY).Y;
            for (int i = 0; i < n; i++) AddVertex(_path[i], Ink.Mix(top, bottom, Maths.Clamp((_path[i].Y - from) / (to - from))));
            for (int i = 1; i < n - 1; i++) AddTriangle(start, start + i, start + i + 1);
            return this;
        }

        /// <summary>Ortadan kenara sönen ışık. Gölge değil, lamba ve ödül parıltısı içindir.</summary>
        public Painter Glow(float x, float y, float radius, Ink color)
        {
            const int Steps = 28;
            int start = VertexCount;
            if (!Reserve(1 + Steps * 2, Steps * 9)) return this;
            AddVertex(_matrix.Apply(x, y), color);
            for (int i = 0; i < Steps; i++)
            {
                float angle = i * Maths.Tau / Steps, cos = Maths.Cos(angle) * radius, sin = Maths.Sin(angle) * radius;
                AddVertex(_matrix.Apply(x + cos * 0.45f, y + sin * 0.45f), color.Fade(0.42f));
                AddVertex(_matrix.Apply(x + cos, y + sin), color.Fade(0f));
            }

            for (int i = 0; i < Steps; i++)
            {
                int a = start + 1 + i * 2, b = start + 1 + (i + 1) % Steps * 2;
                AddTriangle(start, a, b);
                AddQuad(a, b, b + 1, a + 1);
            }

            return this;
        }

        /// <summary>Önceden üçgenlenmiş şekli (harf) geçerli dönüşümle boyar. Halkalar kenar yumuşatması için gerekir.</summary>
        public Painter Mesh(Point[] points, int[] ringEnds, ushort[] triangles, Ink color)
        {
            int n = points.Length, start = VertexCount;
            if (n < 3 || !Reserve(n * 2, triangles.Length + n * 6)) return this;
            float feather = PixelSize * 0.5f, mirror = _matrix.A * _matrix.D - _matrix.B * _matrix.C < 0f ? -1f : 1f;
            int from = 0;
            foreach (int end in ringEnds)
            {
                int size = end - from;
                Point previous = _matrix.Apply(points[end - 1].X, points[end - 1].Y), current = _matrix.Apply(points[from].X, points[from].Y);
                for (int i = 0; i < size; i++)
                {
                    Point raw = points[from + (i + 1) % size], next = _matrix.Apply(raw.X, raw.Y), along = next - previous;
                    float k = feather * mirror / Math.Max(along.Length, 1e-5f);
                    var outward = new Point(-along.Y * k, along.X * k);
                    AddVertex(current - outward, color);
                    AddVertex(current + outward, color.Fade(0f));
                    previous = current;
                    current = next;
                }

                for (int i = 0; i < size; i++)
                {
                    int a = start + (from + i) * 2, b = start + (from + (i + 1) % size) * 2;
                    AddQuad(a, b, b + 1, a + 1);
                }

                from = end;
            }

            for (int i = 0; i < triangles.Length; i += 3)
                AddTriangle(start + triangles[i] * 2, start + triangles[i + 1] * 2, start + triangles[i + 2] * 2);
            return this;
        }

        /// <summary>Şu ana dek çizilenlerin kopyasını alır; <see cref="Stamp"/> ile istenen yere yeniden basılır.</summary>
        public Print Copy()
        {
            var points = new Point[VertexCount];
            var colors = new Ink[VertexCount];
            var indices = new ushort[IndexCount];
            Array.Copy(Positions, points, VertexCount);
            Array.Copy(Colors, colors, VertexCount);
            Array.Copy(Indices, indices, IndexCount);
            return new Print(points, colors, indices);
        }

        /// <summary>Hazır kalıbı geçerli dönüşümle basar. Şekli yeniden hesaplamaktan birkaç kat ucuzdur.</summary>
        public Painter Stamp(Print print)
        {
            Point[] from = print.Points;
            int n = from.Length, count = print.Indices.Length, start = VertexCount, first = IndexCount;
            if (!Reserve(n, count)) return this;
            float a = _matrix.A, b = _matrix.B, c = _matrix.C, d = _matrix.D, e = _matrix.E, f = _matrix.F;
            Point[] to = Positions;
            for (int i = 0; i < n; i++)
            {
                float x = from[i].X, y = from[i].Y;
                to[start + i] = new Point(a * x + c * y + e, b * x + d * y + f);
            }

            Array.Copy(print.Colors, 0, Colors, start, n);
            ushort[] source = print.Indices, target = Indices;
            for (int i = 0; i < count; i++) target[first + i] = (ushort)(source[i] + start);
            VertexCount += n;
            IndexCount += count;
            return this;
        }

        /// <summary>
        /// Şeklin ışıktan uzak kenarına düz renkli bir hilal boyar. Bulanık gölge yerine
        /// çizgi film usulü iki tonlu hacim verir. (dirX, dirY) hilalin baktığı yöndür.
        /// </summary>
        public Painter Shade(Ink color, float width, float dirX = 0.55f, float dirY = 0.83f)
        {
            int n = _count;
            if (n < 3) return this;
            ComputeNormals(_path, n);
            width *= _matrix.Scale;
            float feather = PixelSize;
            int start = VertexCount;
            if (!Reserve(n * 3, n * 12)) return this;
            for (int i = 0; i < n; i++)
            {
                float facing = Maths.Clamp(_normals[i].X * dirX + _normals[i].Y * dirY);
                float depth = width * Maths.Smooth(facing * 1.15f);
                AddVertex(_path[i], color);
                AddVertex(_path[i] - _normals[i] * depth, color);
                AddVertex(_path[i] - _normals[i] * (depth + (depth > 0.01f ? feather : 0f)), color.Fade(0f));
            }

            for (int i = 0; i < n; i++)
            {
                int a = start + i * 3, b = start + (i + 1) % n * 3;
                AddQuad(a, b, b + 1, a + 1);
                AddQuad(a + 1, b + 1, b + 2, a + 2);
            }

            return this;
        }

        /// <summary>Yol boyunca çizgi çeker. İki kalınlık farklıysa çizgi uca doğru incelir.</summary>
        public Painter Stroke(Ink color, float width, float endWidth = -1f, bool closed = false)
        {
            int n = _count;
            if (n < 2) return this;
            if (endWidth < 0f) endWidth = width;
            float scale = _matrix.Scale, feather = PixelSize;
            int start = VertexCount;
            if (!Reserve(n * 4, n * 18)) return this;
            for (int i = 0; i < n; i++)
            {
                Point before = _path[closed ? (i + n - 1) % n : Math.Max(0, i - 1)];
                Point after = _path[closed ? (i + 1) % n : Math.Min(n - 1, i + 1)];
                Point along = after - before;
                float length = Math.Max(along.Length, 1e-5f);
                var side = new Point(-along.Y / length, along.X / length);
                float half = Maths.Lerp(width, endWidth, i / (float)(n - 1)) * scale * 0.5f;
                AddVertex(_path[i] + side * (half + feather * 0.5f), color.Fade(0f));
                AddVertex(_path[i] + side * Math.Max(0f, half - feather * 0.5f), color);
                AddVertex(_path[i] - side * Math.Max(0f, half - feather * 0.5f), color);
                AddVertex(_path[i] - side * (half + feather * 0.5f), color.Fade(0f));
            }

            int spans = closed ? n : n - 1;
            for (int i = 0; i < spans; i++)
            {
                int a = start + i * 4, b = start + (i + 1) % n * 4;
                for (int lane = 0; lane < 3; lane++) AddQuad(a + lane, b + lane, b + lane + 1, a + lane + 1);
            }

            if (!closed)
            {
                Dot(_path[0], width * scale * 0.5f, color);
                Dot(_path[n - 1], endWidth * scale * 0.5f, color);
            }

            return this;
        }

        /// <summary>Kapalı şekli kalın dış çizgisi ve hilal gölgesiyle birlikte tek seferde boyar.</summary>
        public Painter Solid(Ink fill, Ink shade, float shadeWidth, Ink outline, float outlineWidth)
        {
            Fill(fill);
            Shade(shade, shadeWidth);
            return Stroke(outline, outlineWidth, -1f, true);
        }

        // ---------------------------------------------------------------- iç işler

        private void Dot(Point center, float radius, Ink color)
        {
            if (radius <= PixelSize * 0.3f) return;
            const int Steps = 12;
            int start = VertexCount;
            if (!Reserve(1 + Steps * 2, Steps * 9)) return;
            float inner = Math.Max(0f, radius - PixelSize * 0.5f), outer = radius + PixelSize * 0.5f;
            AddVertex(center, color);
            for (int i = 0; i < Steps; i++)
            {
                float angle = i * Maths.Tau / Steps;
                var direction = new Point(Maths.Cos(angle), Maths.Sin(angle));
                AddVertex(center + direction * inner, color);
                AddVertex(center + direction * outer, color.Fade(0f));
            }

            for (int i = 0; i < Steps; i++)
            {
                int a = start + 1 + i * 2, b = start + 1 + (i + 1) % Steps * 2;
                AddTriangle(start, a, b);
                AddQuad(a, b, b + 1, a + 1);
            }
        }

        private void FillPolygon(Point[] points, int n, Ink color)
        {
            if (n < 3) return;
            ComputeNormals(points, n);
            float feather = PixelSize * 0.5f;
            int start = VertexCount;
            if (!Reserve(n * 2, n * 9)) return;
            for (int i = 0; i < n; i++)
            {
                AddVertex(points[i] - _normals[i] * feather, color);
                AddVertex(points[i] + _normals[i] * feather, color.Fade(0f));
            }

            for (int i = 0; i < n; i++)
            {
                int a = start + i * 2, b = start + (i + 1) % n * 2;
                AddQuad(a, b, b + 1, a + 1);
            }

            Triangulate(points, n, start);
        }

        /// <summary>Dışbükeyse yelpaze, değilse kulak kesme yöntemiyle içini doldurur.</summary>
        private void Triangulate(Point[] points, int n, int start)
        {
            float winding = SignedArea(points, n) >= 0f ? 1f : -1f;
            bool convex = true;
            for (int i = 0; i < n && convex; i++)
                convex = Cross(points[i], points[(i + 1) % n], points[(i + 2) % n]) * winding >= -1e-3f;

            if (convex)
            {
                for (int i = 1; i < n - 1; i++) AddTriangle(start, start + i * 2, start + (i + 1) * 2);
                return;
            }

            for (int i = 0; i < n; i++) _ring[i] = i;
            int left = n, cursor = 0, misses = 0;
            while (left > 3 && misses <= left)
            {
                int ia = _ring[(cursor + left - 1) % left], ib = _ring[cursor % left], ic = _ring[(cursor + 1) % left];
                if (IsEar(points, left, ia, ib, ic, winding))
                {
                    AddTriangle(start + ia * 2, start + ib * 2, start + ic * 2);
                    int at = cursor % left;
                    for (int i = at; i < left - 1; i++) _ring[i] = _ring[i + 1];
                    left--;
                    cursor = at % left;
                    misses = 0;
                }
                else
                {
                    cursor = (cursor + 1) % left;
                    misses++;
                }
            }

            // Kendini kesen bir yol kaldıysa boşluk bırakmak yerine kalanı yelpazeyle kapat.
            for (int i = 1; i < left - 1; i++)
                AddTriangle(start + _ring[0] * 2, start + _ring[i] * 2, start + _ring[i + 1] * 2);
        }

        private bool IsEar(Point[] points, int left, int ia, int ib, int ic, float winding)
        {
            Point a = points[ia], b = points[ib], c = points[ic];
            if (Cross(a, b, c) * winding <= 0f) return false;
            for (int i = 0; i < left; i++)
            {
                int k = _ring[i];
                if (k == ia || k == ib || k == ic) continue;
                Point p = points[k];
                if (Cross(a, b, p) * winding >= 0f && Cross(b, c, p) * winding >= 0f && Cross(c, a, p) * winding >= 0f)
                    return false;
            }

            return true;
        }

        /// <summary>Sutherland-Hodgman: geçerli yolu dışbükey maskeyle keser, sonucu _scratch'e yazar.</summary>
        private int ClipPath()
        {
            Array.Copy(_path, _scratch, _count);
            int count = _count;
            float winding = SignedArea(_clip, _clipCount) >= 0f ? 1f : -1f;
            for (int edge = 0; edge < _clipCount && count > 0; edge++)
            {
                Point a = _clip[edge], b = _clip[(edge + 1) % _clipCount];
                Array.Copy(_scratch, _normals, count);
                int written = 0;
                for (int i = 0; i < count; i++)
                {
                    Point current = _normals[i], next = _normals[(i + 1) % count];
                    float dc = Cross(a, b, current) * winding, dn = Cross(a, b, next) * winding;
                    if (dc >= 0f && written < MaxPathPoints) _scratch[written++] = current;
                    if (dc >= 0f != dn >= 0f && written < MaxPathPoints)
                        _scratch[written++] = Point.Lerp(current, next, dc / (dc - dn));
                }

                count = written;
            }

            return count;
        }

        private void ComputeNormals(Point[] points, int n)
        {
            float sign = SignedArea(points, n) >= 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                Point along = points[(i + 1) % n] - points[(i + n - 1) % n];
                float length = Math.Max(along.Length, 1e-5f);
                _normals[i] = new Point(along.Y / length * sign, -along.X / length * sign);
            }
        }

        private static float SignedArea(Point[] points, int n)
        {
            float area = 0f;
            for (int i = 0, j = n - 1; i < n; j = i++) area += points[j].X * points[i].Y - points[i].X * points[j].Y;
            return area;
        }

        private static float Cross(Point a, Point b, Point c) =>
            (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

        private bool Reserve(int vertices, int indices)
        {
            if (VertexCount + vertices > MaxVertices) return false;
            if (VertexCount + vertices > Positions.Length)
            {
                int size = Math.Max(Positions.Length * 2, VertexCount + vertices);
                Point[] positions = Positions;
                Ink[] colors = Colors;
                Array.Resize(ref positions, size);
                Array.Resize(ref colors, size);
                Positions = positions;
                Colors = colors;
            }

            if (IndexCount + indices > Indices.Length)
            {
                ushort[] grown = Indices;
                Array.Resize(ref grown, Math.Max(Indices.Length * 2, IndexCount + indices));
                Indices = grown;
            }

            return true;
        }

        private void AddVertex(Point position, Ink color)
        {
            Positions[VertexCount] = position;
            Colors[VertexCount++] = color;
        }

        private void AddTriangle(int a, int b, int c)
        {
            // UI Toolkit yalnızca saat yönündeki üçgenleri çizer; yönü burada eşitliyoruz.
            if (Cross(Positions[a], Positions[b], Positions[c]) < 0f) (b, c) = (c, b);
            Indices[IndexCount++] = (ushort)a;
            Indices[IndexCount++] = (ushort)b;
            Indices[IndexCount++] = (ushort)c;
        }

        private void AddQuad(int a, int b, int c, int d)
        {
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }
    }
}
