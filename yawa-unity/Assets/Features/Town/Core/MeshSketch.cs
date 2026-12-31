using System;
using System.Collections.Generic;
using System.Numerics;

namespace Yawa.Town.Core
{
    /// <summary>
    /// Renkli basit cisimleri tek bir üçgen listesinde toplar. Unity ve web önizlemesi aynı listeyi çizer.
    /// Eksenler: x sağ, y yukarı, z öne; ölçüler yaklaşık metre. Sağ elli olduğu için Unity tarafı z'yi çevirir.
    /// </summary>
    public sealed class MeshSketch
    {
        private const float FULL_TURN = MathF.PI * 2f;

        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int> colors = new List<int>();
        private Matrix4x4 place = Matrix4x4.Identity;

        /// <summary>Her üç köşe bir üçgendir; köşeler paylaşılmaz.</summary>
        public IReadOnlyList<Vector3> Positions => positions;

        public IReadOnlyList<Vector3> Normals => normals;

        /// <summary>Köşe başına 0xRRGGBB.</summary>
        public IReadOnlyList<int> Colors => colors;

        /// <summary>Bundan sonraki cisimlerin oturacağı yer, yön ve ölçek.</summary>
        public void At(float x, float z, float turn = 0f, float y = 0f, float scale = 1f) =>
            place = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, y, z);

        /// <summary>Tabanı y'de duran kutu.</summary>
        public void Box(int color, float width, float height, float depth, float x, float y, float z, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            Matrix4x4 matrix = Locate(x, y + (height / 2f), z, yaw, pitch, roll);
            var half = new Vector3(width / 2f, height / 2f, depth / 2f);
            foreach (Vector3 normal in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
            {
                Vector3 side = Math.Abs(normal.Y) > 0.5f ? Vector3.UnitX : Vector3.UnitY;
                Vector3 other = Vector3.Cross(normal, side);
                AddQuad(
                    matrix,
                    color,
                    (normal - side - other) * half,
                    (normal + side - other) * half,
                    (normal + side + other) * half,
                    (normal - side + other) * half,
                    normal);
            }
        }

        /// <summary>Tabanı y'de duran silindir; üst yarıçap 0 ise koni.</summary>
        public void Tube(int color, float topRadius, float bottomRadius, float height, float x, float y, float z, int sides = 14, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            Matrix4x4 matrix = Locate(x, y + (height / 2f), z, yaw, pitch, roll);
            float slope = (bottomRadius - topRadius) / height;
            var top = new Vector3(0f, height / 2f, 0f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 from = OnCircle(i / (float)sides), to = OnCircle((i + 1) / (float)sides);
                Vector3 fromNormal = Vector3.Normalize(from + new Vector3(0f, slope, 0f)), toNormal = Vector3.Normalize(to + new Vector3(0f, slope, 0f));
                Vector3 a = (from * bottomRadius) - top, b = (to * bottomRadius) - top, c = (to * topRadius) + top, d = (from * topRadius) + top;
                AddTriangle(matrix, color, a, b, c, fromNormal, toNormal, toNormal);
                AddTriangle(matrix, color, a, c, d, fromNormal, toNormal, fromNormal);
                AddTriangle(matrix, color, top, d, c, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY);
                AddTriangle(matrix, color, -top, b, a, -Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitY);
            }
        }

        /// <summary>Merkezi verilen noktada, yarıçapları ayrı ayarlanabilen yuvarlak.</summary>
        public void Ball(int color, Vector3 radius, float x, float y, float z, float yaw = 0f, float pitch = 0f, float roll = 0f, int sides = 14)
        {
            Matrix4x4 matrix = Locate(x, y, z, yaw, pitch, roll);
            int rings = sides / 2;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = OnSphere(i, ring, sides, rings), b = OnSphere(i + 1, ring, sides, rings);
                    Vector3 c = OnSphere(i + 1, ring + 1, sides, rings), d = OnSphere(i, ring + 1, sides, rings);
                    // Elipsin yüzey yönü yarıçapa bölünerek bulunur; yoksa basık cisimler yanlış ışıklanır.
                    AddTriangle(matrix, color, a * radius, c * radius, b * radius, ToNormal(a, radius), ToNormal(c, radius), ToNormal(b, radius));
                    AddTriangle(matrix, color, a * radius, d * radius, c * radius, ToNormal(a, radius), ToNormal(d, radius), ToNormal(c, radius));
                }
            }
        }

        public void Ball(int color, float radius, float x, float y, float z, int sides = 14) =>
            Ball(color, new Vector3(radius), x, y, z, sides: sides);

        /// <summary>
        /// Yandan görünüşü verilen, dikey eksende döndürülmüş tek parça gövde. Üst üste binen toplardan farklı
        /// olarak boğum yapmaz. Çizgi alttan üste gider; X yarıçap, Y yüksekliktir.
        /// </summary>
        /// <param name="paint">Noktanın yüzey yönüne ve yüksekliğine göre rengi.</param>
        public void Lathe(Func<Vector3, float, int> paint, IReadOnlyList<Vector2> outline, float x, float y, float z, int sides = 28)
        {
            Matrix4x4 matrix = Locate(x, y, z, 0f, 0f, 0f);
            (Vector3 Point, Vector3 Normal) At(int side, int step)
            {
                // Yüzey yönü komşu iki noktadan bulunur; uçlarda dümdüz yukarı ya da aşağı bakar.
                Vector2 along = outline[Math.Min(step + 1, outline.Count - 1)] - outline[Math.Max(step - 1, 0)];
                Vector3 outward = OnCircle(side / (float)sides);
                bool isTip = outline[step].X <= 0f;
                Vector3 normal = isTip ? new Vector3(0f, step == 0 ? -1f : 1f, 0f) : Vector3.Normalize((outward * along.Y) - new Vector3(0f, along.X, 0f));
                return ((outward * outline[step].X) + new Vector3(0f, outline[step].Y, 0f), normal);
            }

            for (int step = 0; step < outline.Count - 1; step++)
            {
                for (int side = 0; side < sides; side++)
                {
                    (Vector3 Point, Vector3 Normal) a = At(side, step), b = At(side + 1, step), c = At(side + 1, step + 1), d = At(side, step + 1);
                    AddPainted(matrix, paint, a, b, c);
                    AddPainted(matrix, paint, a, c, d);
                }
            }
        }

        private void AddPainted(Matrix4x4 matrix, Func<Vector3, float, int> paint, params (Vector3 Point, Vector3 Normal)[] corners)
        {
            if (Vector3.Cross(corners[1].Point - corners[0].Point, corners[2].Point - corners[0].Point).LengthSquared() < 1e-12f)
            {
                return;
            }

            foreach ((Vector3 point, Vector3 normal) in corners)
            {
                AddVertex(matrix, paint(normal, point.Y), point, normal);
            }
        }

        /// <summary>Kesintisiz halka; +z'ye bakar.</summary>
        public void Ring(int color, float radius, float thickness, float x, float y, float z, float yaw = 0f, int sides = 28)
        {
            const int EDGES = 8;
            Matrix4x4 matrix = Locate(x, y, z, yaw, 0f, 0f);
            for (int i = 0; i < sides; i++)
            {
                for (int k = 0; k < EDGES; k++)
                {
                    (Vector3 a, Vector3 aNormal) = OnRing(i / (float)sides, k / (float)EDGES, radius, thickness);
                    (Vector3 b, Vector3 bNormal) = OnRing((i + 1) / (float)sides, k / (float)EDGES, radius, thickness);
                    (Vector3 c, Vector3 cNormal) = OnRing((i + 1) / (float)sides, (k + 1) / (float)EDGES, radius, thickness);
                    (Vector3 d, Vector3 dNormal) = OnRing(i / (float)sides, (k + 1) / (float)EDGES, radius, thickness);
                    AddTriangle(matrix, color, a, b, c, aNormal, bNormal, cNormal);
                    AddTriangle(matrix, color, a, c, d, aNormal, cNormal, dNormal);
                }
            }
        }

        /// <summary>Sıra sıra kiremitli kırma çatı.</summary>
        public void Roof(int color, int shade, float width, float depth, float height, float x, float y, float z)
        {
            const int ROWS = 5;
            const float TOP_SHRINK = 0.82f;
            for (int row = 0; row < ROWS; row++)
            {
                float rise = row / (float)ROWS, size = 1f - (rise * TOP_SHRINK);
                Box(row % 2 == 0 ? shade : color, width * size, (height / ROWS) + 0.02f, depth * size, x, y + (height * rise), z);
            }
        }

        public void Awning(int color, int stripe, float width, float depth, float x, float y, float z)
        {
            const int STRIPES = 6;
            const float SLOPE = 0.42f;
            for (int i = 0; i < STRIPES; i++)
            {
                Box(i % 2 == 0 ? stripe : color, width / STRIPES, 0.07f, depth, x - (width / 2f) + ((i + 0.5f) * width / STRIPES), y, z, 0f, SLOPE);
            }
        }

        private static (Vector3 Point, Vector3 Normal) OnRing(float share, float edge, float radius, float thickness)
        {
            var outward = new Vector3(MathF.Cos(share * FULL_TURN), MathF.Sin(share * FULL_TURN), 0f);
            Vector3 normal = (outward * MathF.Cos(edge * FULL_TURN)) + (Vector3.UnitZ * MathF.Sin(edge * FULL_TURN));
            return ((outward * radius) + (normal * thickness), normal);
        }

        private static Vector3 OnCircle(float share) => new Vector3(MathF.Sin(share * FULL_TURN), 0f, MathF.Cos(share * FULL_TURN));

        private static Vector3 OnSphere(int side, int ring, int sides, int rings)
        {
            float down = ring / (float)rings * MathF.PI;
            return (OnCircle(side / (float)sides) * MathF.Sin(down)) + new Vector3(0f, MathF.Cos(down), 0f);
        }

        private static Vector3 ToNormal(Vector3 point, Vector3 radius) => Vector3.Normalize(point / radius);

        private Matrix4x4 Locate(float x, float y, float z, float yaw, float pitch, float roll) =>
            Matrix4x4.CreateFromYawPitchRoll(yaw, pitch, roll) * Matrix4x4.CreateTranslation(x, y, z) * place;

        private void AddQuad(Matrix4x4 matrix, int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            AddTriangle(matrix, color, a, b, c, normal, normal, normal);
            AddTriangle(matrix, color, a, c, d, normal, normal, normal);
        }

        private void AddTriangle(Matrix4x4 matrix, int color, Vector3 a, Vector3 b, Vector3 c, Vector3 normalA, Vector3 normalB, Vector3 normalC)
        {
            // Kutuplarda ve koni ucunda iki köşe üst üste gelir; alanı olmayan üçgen çizilmez.
            if (Vector3.Cross(b - a, c - a).LengthSquared() < 1e-12f)
            {
                return;
            }

            AddVertex(matrix, color, a, normalA);
            AddVertex(matrix, color, b, normalB);
            AddVertex(matrix, color, c, normalC);
        }

        private void AddVertex(Matrix4x4 matrix, int color, Vector3 position, Vector3 normal)
        {
            positions.Add(Vector3.Transform(position, matrix));
            normals.Add(Vector3.Normalize(Vector3.TransformNormal(normal, matrix)));
            colors.Add(color);
        }
    }
}
