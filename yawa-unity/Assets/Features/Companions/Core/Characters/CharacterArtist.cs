using System;
using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    /// <summary>
    /// Bütün karakterlerin ortak çizim iskeleti: kilim, gövde dönüşümü, göz, kaş, ağız ve kollar.
    /// Uzay: (0,0) ayakların ortası, yukarısı eksi, boy yaklaşık 300 birim.
    /// </summary>
    public abstract class CharacterArtist
    {
        protected static readonly Ink Line = Ink.Hex(0x3A2430);
        protected static readonly Ink White = Ink.Hex(0xFFFCF5);
        protected static readonly Ink Gold = Ink.Hex(0xFFC800);
        protected static readonly Ink GoldDark = Ink.Hex(0xE09600);
        private static readonly Ink MouthInside = Ink.Hex(0x7A1F33);
        private static readonly Ink Tongue = Ink.Hex(0xF27A7F);
        private static readonly Ink RugRed = Ink.Hex(0xC8372D);
        private static readonly Ink RugDark = Ink.Hex(0x8E2320);
        private static readonly Ink RugCream = Ink.Hex(0xFFE9C2);

        protected const float LineWidth = 5.5f;

        protected Painter P { get; private set; }
        protected Pose Pose { get; private set; }
        protected CompanionAnimator Motion { get; private set; }

        /// <summary>El konumlarının ölçeği: gövdenin yarı genişliği ve toplam boy.</summary>
        public abstract float HalfWidth { get; }
        public abstract float Height { get; }

        /// <summary>Balon kuyruğunun gösterdiği nokta (dinlenme pozunda).</summary>
        public abstract Point MouthPosition { get; }

        /// <summary>Son çizimde karakterin (efektler hariç) yerden yüksekliği; balon bunun üstünde durur.</summary>
        public float DrawnHeight { get; private set; }

        public static CharacterArtist Create(CompanionId id)
        {
            switch (id)
            {
                case CompanionId.Tombik: return new TombikArtist();
                case CompanionId.Telas: return new TelasArtist();
                case CompanionId.Hesna: return new HesnaArtist();
                case CompanionId.Fiyaka: return new FiyakaArtist();
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }

        public void Draw(Painter painter, CompanionAnimator motion, bool withRug = true)
        {
            P = painter;
            Motion = motion;
            Pose = motion.Pose;
            if (withRug) DrawRug();
            motion.Effects.Draw(P, motion.Time, HalfWidth, Height, true);
            float squash = Pose[Squash];
            float shake = Pose[Shake] * Maths.Sin(motion.Time * 75f) * 7f;
            P.Push().Move(Pose[X] + shake, Pose[Y]).Turn(Pose[Lean]).Scale(1f + squash * 0.7f, 1f - squash);
            int first = P.VertexCount;
            DrawCharacter();
            P.Pop();
            DrawnHeight = MeasureHeight(first);
            motion.Effects.Draw(P, motion.Time, HalfWidth, Height, false);
        }

        protected abstract void DrawCharacter();

        /// <summary>
        /// Zıplama, uzama, kep ve kalkan kollar ayrı ayrı hesaplanmak yerine çizilenden ölçülür;
        /// böylece yeni bir hareket eklendiğinde balon yine yüzü örtmez.
        /// </summary>
        private float MeasureHeight(int firstVertex)
        {
            float top = 0f;
            for (int i = firstVertex; i < P.VertexCount; i++) top = Math.Min(top, P.Positions[i].Y);
            return -top;
        }

        // ---------------------------------------------------------------- ortak parçalar

        /// <summary>Bulanık yer gölgesi yerine karakterin üstünde durduğu küçük kilim.</summary>
        private void DrawRug()
        {
            // Karakter aşağıdan girerken kilim kapalıdır, ayakları yere değerken açılır.
            float open = Maths.OutBack(1f - Maths.Clamp(Pose[Y] / 90f));
            if (open < 0.03f) return;
            float sag = Maths.Clamp(Pose[Squash], 0f, 0.3f) * 10f;
            float half = (HalfWidth + 46f) * open * (1f + Maths.Clamp(Pose[Squash], 0f, 0.3f) * 0.12f);
            const float Back = -17f, Front = 15f;
            float skew = half * 0.13f;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    float t = (i + 0.5f) / 5f, y = Maths.Lerp(Back, Front, t);
                    float edge = side * (half - skew * (1f - t));
                    P.Begin().To(edge, y).To(edge + side * 13f, y + 3f).Stroke(RugCream, 4f);
                }

            P.Begin().To(-half + skew, Back).To(half - skew, Back).To(half, Front + sag).To(-half, Front + sag);
            P.Fill(RugRed);
            P.ClipHere();
            for (int i = -4; i <= 4; i++)
            {
                float x = i * half * 0.25f, w = half * 0.105f;
                P.Begin().To(x * 0.94f, Back + 5f).To(x + w, (Back + Front) * 0.5f).To(x * 1.03f, Front - 5f)
                    .To(x - w, (Back + Front) * 0.5f).Fill(i % 2 == 0 ? RugCream : Gold);
            }

            P.EndClip();
            P.Begin().To(-half, Front + sag).To(half, Front + sag).To(half - 1f, Front + sag + 7f).To(-half + 1f, Front + sag + 7f).Fill(RugDark);
        }

        /// <summary>Gövde koordinatındaki elin çizim uzayındaki yeri.</summary>
        protected Point Hand(bool left) => new Point(
            (left ? Pose[LeftHandX] : Pose[RightHandX]) * HalfWidth,
            -(left ? Pose[LeftHandY] : Pose[RightHandY]) * Height);

        /// <summary>Omuzdan ele giden yumuşak kol; dirsek dışa ve aşağı bükülür.</summary>
        protected void Arm(Point shoulder, Point hand, float width, Ink color, Ink cuff, float cuffLength = 0f)
        {
            Point along = hand - shoulder;
            float length = Math.Max(along.Length, 1f);
            float side = shoulder.X < 0f ? -1f : 1f;
            // Kol kısaldıkça dirsek daha çok kırılır; böylece boyu sabitmiş gibi görünür.
            float bend = Maths.Clamp((Height * 0.42f - length) * 0.55f, 5f, 46f);
            Point elbow = Point.Lerp(shoulder, hand, 0.52f) + new Point(side * bend * 0.6f, bend * 0.25f);
            P.Begin().To(shoulder).To(elbow).To(hand).Curve().Stroke(Line, width + LineWidth * 1.8f, width * 0.74f + LineWidth * 1.4f);
            P.Stroke(color, width, width * 0.74f);
            if (cuffLength <= 0f) return;
            Point back = elbow - hand;
            Point start = hand + back * (cuffLength / Math.Max(back.Length, 1f));
            P.Begin().To(start).To(hand).Stroke(cuff, width * 0.86f, width * 0.74f);
        }

        protected void Paw(Point at, float radius, Ink color, Ink shade)
        {
            P.Ellipse(at.X, at.Y, radius, radius * 0.94f).Solid(color, shade, radius * 0.4f, Line, LineWidth);
            for (int i = -1; i <= 1; i += 2)
                P.Begin().To(at.X + i * radius * 0.3f, at.Y + radius * 0.35f).To(at.X + i * radius * 0.34f, at.Y + radius * 0.75f)
                    .Stroke(Line, 3f);
        }

        protected struct EyeStyle
        {
            public Ink White;
            public Ink Iris;
            public Ink Pupil;
            public Ink Lid;
            public float IrisSize;
            public float PupilSize;
            public bool HasLid;
        }

        protected void Eye(float x, float y, float rx, float ry, in EyeStyle style)
        {
            float happy = Pose[EyeHappy], coin = Pose[EyeCoin];
            float open = Pose[EyeOpen] * (1f - Maths.Clamp(happy * 1.3f));
            P.Push().Move(x, y);
            if (coin > 0.4f && Pose[EyeOpen] > 0.3f)
            {
                float pulse = Maths.Lerp(0.6f, 1f, Maths.Smooth((coin - 0.4f) / 0.6f)) * (1.08f + Maths.Sin(Motion.Time * 16f) * 0.06f);
                EffectPlayer.Coin(P, 0f, 0f, Math.Max(rx, ry) * 1.12f * pulse, 1f);
            }
            else if (happy > 0.55f)
            {
                P.Begin().To(-rx, ry * 0.35f).To(-rx * 0.5f, -ry * 0.32f).To(0f, -ry * 0.55f).To(rx * 0.5f, -ry * 0.32f).To(rx, ry * 0.35f)
                    .Curve().Stroke(Line, 7f);
            }
            else if (open < 0.14f)
            {
                P.Begin().To(-rx, 0f).To(0f, ry * 0.32f).To(rx, 0f).Curve().Stroke(Line, 6.5f);
            }
            else
            {
                if (style.HasLid) P.Ellipse(0f, 0f, rx, ry).Solid(style.Lid, style.Lid, 0f, Line, LineWidth);
                EyeOpening(rx, ry, open);
                P.Fill(style.White).ClipHere();
                float gx = Pose[GazeX] * rx * 0.34f + Pose[Yaw] * rx * 0.12f, gy = Pose[GazeY] * ry * 0.3f;
                float iris = Math.Min(rx, ry) * style.IrisSize, pupil = Math.Min(rx, ry) * style.PupilSize;
                P.Ellipse(gx, gy, iris, iris * 1.06f).Fill(style.Iris);
                P.Ellipse(gx, gy, pupil, pupil * 1.08f).Fill(style.Pupil);
                P.Ellipse(gx - rx * 0.24f, gy - ry * 0.32f, rx * 0.25f, ry * 0.23f).Fill(White);
                P.Ellipse(gx + rx * 0.26f, gy + ry * 0.3f, rx * 0.11f, ry * 0.1f).Fill(White);
                P.EndClip();
                EyeOpening(rx, ry, open);
                P.Stroke(Line, LineWidth, -1f, true);
            }

            P.Pop();
        }

        private void EyeOpening(float rx, float ry, float open)
        {
            const int Steps = 26;
            float top = ry * open, bottom = ry * Math.Min(1f, open + 0.35f) * (1f - Pose[Squint] * 0.6f);
            P.Begin();
            for (int i = 0; i < Steps; i++)
            {
                float angle = i * Maths.Tau / Steps, sin = Maths.Sin(angle);
                P.To(Maths.Cos(angle) * rx, sin * (sin < 0f ? top : bottom));
            }
        }

        /// <param name="side">-1 sol, 1 sağ. Pozitif BrowAngle iç ucu indirir (kızgın), negatif kaldırır (üzgün).</param>
        protected void Brow(float x, float y, float half, float side, Ink color, float width)
        {
            float lift = -Pose[BrowRaise] * 11f, angle = Pose[BrowAngle] * 9f;
            P.Begin().To(x - side * half, y + lift + angle).To(x, y + lift - 4f).To(x + side * half, y + lift - angle * 0.6f + 2f)
                .Curve().Stroke(color, width, width * 0.7f);
        }

        protected void DrawMouth(float x, float y, float size)
        {
            float open = Pose[Mouth], smile = Pose[Smile], wide = Pose[MouthWide];
            float half = size * (1f + 0.35f * wide + 0.18f * Math.Max(0f, smile));
            float corner = -smile * size * 0.32f;
            P.Push().Move(x, y);
            if (open < 0.09f)
            {
                P.Begin().To(-half, corner).To(-half * 0.45f, smile * size * 0.24f).To(half * 0.45f, smile * size * 0.24f).To(half, corner)
                    .Curve().Stroke(Line, 5.5f);
            }
            else
            {
                float depth = open * size * 1.5f, lip = Math.Max(0f, smile) * size * 0.05f;
                P.Begin().To(-half, corner).To(-half * 0.4f, lip).To(half * 0.4f, lip).To(half, corner)
                    .To(half * 0.66f, depth * 0.72f + corner * 0.3f).To(0f, depth).To(-half * 0.66f, depth * 0.72f + corner * 0.3f).Blob();
                P.Fill(MouthInside);
                P.Ellipse(0f, depth * 0.76f, half * 0.5f, depth * 0.22f).Fill(Tongue);
                P.Begin().To(-half, corner).To(-half * 0.4f, lip).To(half * 0.4f, lip).To(half, corner)
                    .To(half * 0.66f, depth * 0.72f + corner * 0.3f).To(0f, depth).To(-half * 0.66f, depth * 0.72f + corner * 0.3f).Blob();
                P.Stroke(Line, 5f, -1f, true);
            }

            P.Pop();
        }

        protected void Cheek(float x, float y, float radius, Ink color) =>
            P.Ellipse(x, y, radius * (1f + Pose[Cheeks] * 0.3f), radius * 0.66f).Fill(color.Fade(0.45f + 0.55f * Maths.Clamp(Pose[Blush])));

        /// <summary>Katlanmış gazete; başlık çizgileri ve küçük bir fiyat oku taşır.</summary>
        protected void Newspaper(Point at, float angle)
        {
            Ink paper = Ink.Hex(0xFFF6E0), shade = Ink.Hex(0xE3CDA4), print = Ink.Hex(0x6B5560);
            P.Push().Move(at.X, at.Y).Turn(angle);
            P.RoundRect(-34f, -62f, 68f, 78f, 5f).Solid(paper, shade, 9f, Line, LineWidth);
            P.RoundRect(-25f, -53f, 50f, 11f, 2f).Fill(Ink.Hex(0xC2272D));
            for (int i = 0; i < 3; i++) P.Begin().To(-24f, -31f + i * 10f).To(i == 2 ? -4f : 0f, -31f + i * 10f).Stroke(print, 3.5f);
            bool rising = Pose[Smile] >= 0f;
            Ink arrow = Ink.Hex(rising ? 0x46A302u : 0xEA2B2Bu);
            float y0 = rising ? -8f : -32f, y1 = rising ? -32f : -8f, back = rising ? 9f : -9f;
            P.Begin().To(8f, y0).To(23f, y1).Stroke(arrow, 5f);
            P.Begin().To(12f, y1 + back * 0.25f).To(23f, y1).To(24f, y1 + back * 1.2f).Stroke(arrow, 5f);
            P.Pop();
        }
    }
}
