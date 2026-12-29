using System;
using Yawa.Companions.Core;
using static Yawa.Companions.Core.Channel;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Müşteriler. Ortak iskelet ve hareket eşlikçilerden gelir; her birinin silueti ayrıdır ki
    /// oyuncu sırada bekleyeni daha yüzünü görmeden tanısın.
    /// </summary>
    internal sealed class CustomerArtist : CharacterArtist
    {
        private readonly struct Look
        {
            public Look(uint fur, uint furShade, uint light, uint cloth, uint clothShade, float half, float height, float headY, float eyeGap, float eyeSize)
            {
                Fur = Ink.Hex(fur);
                FurShade = Ink.Hex(furShade);
                Light = Ink.Hex(light);
                Cloth = Ink.Hex(cloth);
                ClothShade = Ink.Hex(clothShade);
                Half = half;
                Height = height;
                HeadY = headY;
                EyeGap = eyeGap;
                EyeSize = eyeSize;
            }

            public Ink Fur { get; }
            public Ink FurShade { get; }
            public Ink Light { get; }
            public Ink Cloth { get; }
            public Ink ClothShade { get; }
            public float Half { get; }
            public float Height { get; }

            /// <summary>Baş merkezinin yüksekliği.</summary>
            public float HeadY { get; }
            public float EyeGap { get; }
            public float EyeSize { get; }
        }

        private static readonly Ink Sweat = Ink.Hex(0xBFDCFF);
        private static readonly Ink Rose = Ink.Hex(0xF2716B);

        private readonly CustomerKind kind;
        private readonly bool isThief;
        private readonly Look look;
        private float sweat;
        private float twitch;

        private CustomerArtist(CustomerKind kind, bool isThief)
        {
            this.kind = kind;
            this.isThief = isThief;
            look = isThief
                ? new Look(0x8C8795, 0x5E5868, 0xF1EAE4, 0x2F3352, 0x1D2038, 84f, 250f, 178f, 30f, 14f)
                : kind switch
                {
                    CustomerKind.Dog => new Look(0xD9924E, 0xA8602C, 0xFFE8C7, 0x2B4FA8, 0x1B3279, 88f, 262f, 188f, 34f, 14f),
                    CustomerKind.Mouse => new Look(0xB9AFC4, 0x857892, 0xF6E4E4, 0xE07A1E, 0xA94E12, 70f, 214f, 146f, 27f, 13f),
                    CustomerKind.Goat => new Look(0xFBF1E2, 0xD2BBA4, 0xFFD9CF, 0xD62F3F, 0x931A35, 84f, 288f, 200f, 32f, 13f),
                    CustomerKind.Bear => new Look(0x8A5236, 0x5E3322, 0xE2B184, 0x2A8A62, 0x15573F, 118f, 292f, 208f, 36f, 11f),
                    CustomerKind.Cat => new Look(0x4A4660, 0x2E2A42, 0xFFF8EE, 0x8E2C5B, 0x5F1A3D, 80f, 270f, 190f, 34f, 16f),
                    CustomerKind.Hen => new Look(0xFFF6E8, 0xE3C9A6, 0xFFFFFF, 0x4FB82B, 0x2B7A24, 94f, 232f, 168f, 26f, 13f),
                    _ => new Look(0x3A3558, 0x231F3B, 0x5B5480, 0xC98B1F, 0x8E5C0D, 82f, 256f, 186f, 28f, 15f),
                };
        }

        public override float HalfWidth => look.Half;
        public override float Height => look.Height;
        public override Point MouthPosition => new Point(0f, -look.HeadY + 30f);

        public static CustomerArtist Create(CustomerKind kind) => new CustomerArtist(kind, false);
        public static CustomerArtist CreateThief() => new CustomerArtist(CustomerKind.Dog, true);

        /// <summary>İpuçlarını o karenin pozuna işler. Update'ten sonra, Draw'dan önce çağrılır.</summary>
        public void ApplyTell(Pose pose, Tell tell)
        {
            sweat = tell.Sweat;
            twitch = tell.Twitch;
            pose[Smile] = Maths.Lerp(pose[Smile], -0.95f, tell.Worry);
            pose[BrowRaise] += tell.Worry * 0.5f;
            pose[BrowAngle] = Maths.Lerp(pose[BrowAngle], kind == CustomerKind.Goat ? -1f : 0.75f, tell.Worry);
            pose[Shake] = Math.Max(pose[Shake], tell.Shake * 0.3f);
            pose[HeadY] += tell.Worry * 3f;
        }

        protected override void DrawCharacter()
        {
            DrawTail();
            DrawFeet();
            DrawBody();
            DrawHead();
            DrawArm(true);
            DrawArm(false);
        }

        private void DrawTail()
        {
            if (!isThief && kind != CustomerKind.Cat && kind != CustomerKind.Dog && kind != CustomerKind.Mouse) return;
            float wag = Motion.TailLag * 26f, side = look.Half;
            float width = isThief ? 30f : kind == CustomerKind.Mouse ? 7f : 17f;
            P.Begin().To(side * 0.6f, -34f).To(side * 1.25f, -40f).To(side * 1.5f + wag * 0.5f, -86f).To(side * 1.36f + wag, -128f).Curve()
                .Stroke(Line, width + 10f, (width * 0.8f) + 10f).Stroke(kind == CustomerKind.Mouse && !isThief ? Rose : look.Fur, width, width * 0.8f);
            if (!isThief) return;
            P.Begin().To(side * 1.42f, -66f).To(side * 1.49f + wag * 0.4f, -82f).Stroke(look.FurShade, width);
            P.Begin().To(side * 1.45f + wag * 0.8f, -108f).To(side * 1.38f + wag, -124f).Stroke(look.FurShade, width * 0.85f);
        }

        private void DrawFeet()
        {
            bool isBird = kind == CustomerKind.Hen || kind == CustomerKind.Crow;
            for (int side = -1; side <= 1; side += 2)
                P.Ellipse(side * look.Half * 0.42f, -7f, 25f, 12f).Solid(isBird ? Gold : look.Fur, isBird ? GoldDark : look.FurShade, 5f, Line, LineWidth);
        }

        private void DrawBody()
        {
            float half = look.Half, top = -(look.HeadY - 46f);
            P.Begin().To(-half * 0.58f, top).To(-half * 0.95f, top * 0.55f).To(-half * 0.94f, -26f).To(-half * 0.5f, -9f).To(half * 0.5f, -9f)
                .To(half * 0.94f, -26f).To(half * 0.95f, top * 0.55f).To(half * 0.58f, top).To(0f, top - 10f).Blob();
            P.Solid(look.Cloth, look.ClothShade, half * 0.2f, Line, LineWidth);
            float chest = top + 14f;
            switch (kind)
            {
                case CustomerKind.Dog when !isThief:
                    // Yelek ve gömlek.
                    P.Begin().To(-24f, chest - 14f).To(24f, chest - 14f).To(8f, -24f).To(-8f, -24f).Fill(White).Stroke(Line, 4.5f, -1f, true);
                    for (int i = 0; i < 3; i++) P.Ellipse(0f, chest + 16f + (i * 24f), 4f, 4f).Fill(Line);
                    break;
                case CustomerKind.Mouse:
                    // Göğsüne bastırdığı minik para kesesi.
                    P.Begin().To(-22f, -62f).To(22f, -62f).To(27f, -30f).To(0f, -22f).To(-27f, -30f).Solid(Paint.Pomegranate, Paint.PomegranateDark, 7f, Line, 5f);
                    P.Begin().To(-20f, -58f).To(20f, -58f).Stroke(Gold, 6f);
                    P.Ellipse(0f, -40f, 7f, 7f).Fill(Gold);
                    break;
                case CustomerKind.Goat:
                    for (int i = 0; i < 9; i++)
                    {
                        float x = ((i % 3) - 1) * 44f, y = chest + 26f + (i / 3 * 34f) + (i % 2 * 9f);
                        for (int petal = 0; petal < 5; petal++)
                            P.Ellipse(x + (Maths.Cos(petal * 1.257f) * 6f), y + (Maths.Sin(petal * 1.257f) * 6f), 4.4f, 4.4f).Fill(White);
                        P.Ellipse(x, y, 3.6f, 3.6f).Fill(Gold);
                    }

                    break;
                case CustomerKind.Bear:
                    // Tulum askıları ve cep.
                    P.Begin().To(-52f, chest - 12f).To(52f, chest - 12f).To(44f, chest + 34f).To(-44f, chest + 34f).Blob().Fill(look.Fur);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        P.Begin().To(side * 66f, chest - 8f).To(side * 50f, chest + 42f).Stroke(Line, 27f).Stroke(look.Cloth, 17f);
                        P.Ellipse(side * 50f, chest + 42f, 9f, 9f).Fill(Gold).Stroke(Line, 4.5f, -1f, true);
                    }

                    P.RoundRect(-34f, chest + 60f, 68f, 38f, 8f).Fill(look.ClothShade).Stroke(Line, 4.5f, -1f, true);
                    break;
                case CustomerKind.Cat:
                    // Kürk yaka ve altın zincir.
                    P.Begin().To(-22f, chest).To(22f, chest).To(13f, -20f).To(-13f, -20f).Fill(White).Stroke(Line, 4.5f, -1f, true);
                    for (int side = -1; side <= 1; side += 2)
                        P.Begin().To(side * 58f, chest - 6f).To(side * 34f, chest + 26f).To(side * 24f, chest + 74f).Curve().Stroke(Line, 34f, 24f).Stroke(Ink.Hex(0xFFE3B8), 24f, 15f);
                    P.Begin().To(-26f, chest + 34f).To(0f, chest + 52f).To(26f, chest + 34f).Curve().Stroke(Line, 9f).Stroke(Gold, 5f);
                    P.Ellipse(0f, chest + 56f, 10f, 10f).Fill(Gold).Stroke(Line, 4f, -1f, true);
                    break;
                case CustomerKind.Hen:
                    P.Begin().To(-46f, chest + 6f).To(46f, chest + 6f).To(54f, -34f).To(0f, -20f).To(-54f, -34f).Blob().Fill(look.Fur).Stroke(Line, 4.5f, -1f, true);
                    for (int i = 0; i < 5; i++) P.Begin().To(-28f + (i * 14f), chest + 34f + (i % 2 * 16f)).To(-22f + (i * 14f), chest + 42f + (i % 2 * 16f)).To(-16f + (i * 14f), chest + 34f + (i % 2 * 16f)).Curve().Stroke(look.FurShade, 4f);
                    break;
                case CustomerKind.Crow:
                    P.Begin().To(-26f, chest - 6f).To(26f, chest - 6f).To(18f, -22f).To(-18f, -22f).Fill(look.Fur).Stroke(Line, 4.5f, -1f, true);
                    for (int i = 0; i < 3; i++)
                    {
                        P.Begin().To(44f, chest + 22f + (i * 22f)).To(44f, chest + 32f + (i * 22f)).Stroke(Paint.Pomegranate, 9f);
                        P.Ellipse(44f, chest + 36f + (i * 22f), 7f, 7f).Fill(Gold).Stroke(Line, 3.4f, -1f, true);
                    }

                    break;
                default:
                    for (int i = 0; i < 4; i++) P.Begin().To(-half * 0.8f, chest + 18f + (i * 24f)).To(half * 0.8f, chest + 18f + (i * 24f)).Stroke(White.Fade(0.85f), 9f);
                    break;
            }
        }

        private void DrawHead()
        {
            float yaw = Pose[Yaw], face = yaw * 14f, y = -look.HeadY;
            P.Push().Move(Pose[HeadX], Pose[HeadY]).TurnAt(0f, y + 56f, Pose[HeadTilt]);
            if (isThief) DrawThiefHead(face, y);
            else
            {
                switch (kind)
                {
                    case CustomerKind.Dog: DrawDogHead(face, y); break;
                    case CustomerKind.Mouse: DrawMouseHead(face, y); break;
                    case CustomerKind.Goat: DrawGoatHead(face, y); break;
                    case CustomerKind.Bear: DrawBearHead(face, y); break;
                    case CustomerKind.Cat: DrawCatHead(face, y); break;
                    case CustomerKind.Hen: DrawHenHead(face, y); break;
                    default: DrawCrowHead(face, y); break;
                }
            }

            DrawSweat(y);
            P.Pop();
        }

        private void Ear(float side, float x, float y, float turn, float rx, float ry, Ink inner)
        {
            P.Push().TurnAt(side * x, y, side * (turn - (Motion.EarLag * 0.5f)));
            P.Ellipse(side * x, y, rx, ry).Solid(look.Fur, look.FurShade, rx * 0.35f, Line, LineWidth);
            P.Ellipse(side * x, y + (ry * 0.1f), rx * 0.55f, ry * 0.6f).Fill(inner);
            P.Pop();
        }

        /// <summary>Çene ve alın genişliğiyle biçimlenen baş; ufak farklar bütün silueti değiştirir.</summary>
        private void Skull(float y, float brow, float jaw, float up, float down) =>
            P.Begin().To(0f, y - up).To(-brow * 0.75f, y - (up * 0.78f)).To(-brow, y - (up * 0.1f)).To(-jaw, y + (down * 0.6f)).To(-jaw * 0.5f, y + down).To(0f, y + (down * 1.05f))
                .To(jaw * 0.5f, y + down).To(jaw, y + (down * 0.6f)).To(brow, y - (up * 0.1f)).To(brow * 0.75f, y - (up * 0.78f)).Blob()
                .Solid(look.Fur, look.FurShade, brow * 0.2f, Line, LineWidth);

        private void Eyes(float face, float y, Ink iris, Ink white, bool hasLid = false, float browWidth = 8f)
        {
            float gap = look.EyeGap, size = look.EyeSize;
            var style = new EyeStyle { White = white, Iris = iris, Pupil = Line, Lid = look.FurShade, IrisSize = 0.72f, PupilSize = 0.42f, HasLid = hasLid };
            for (int side = -1; side <= 1; side += 2)
            {
                // Seğirme yalnızca tek gözdedir; dikkatli oyuncu fark eder.
                float blink = side > 0 && twitch > 0f ? 1f - (twitch * 0.75f * Math.Max(0f, Maths.Sin(Motion.Time * 26f))) : 1f;
                P.Push().TurnAt(0f, 0f, 0f).Move(face + (side * gap), y).Scale(1f, blink);
                Eye(0f, 0f, size, size * 1.12f, style);
                P.Pop();
                Brow(face + (side * gap), y - (size * 1.75f), size * 0.95f, side, Line, browWidth);
            }
        }

        private void DrawDogHead(float face, float y)
        {
            Skull(y, 72f, 66f, 58f, 52f);
            P.Ellipse(face, y + 26f, 38f, 27f).Fill(look.Light);
            for (int side = -1; side <= 1; side += 2)
            {
                P.Push().TurnAt(side * 62f, y - 36f, side * (-0.12f - (Motion.EarLag * 0.6f)));
                P.Begin().To(side * 50f, y - 44f).To(side * 78f, y - 42f).To(side * 92f, y + 2f).To(side * 80f, y + 34f).To(side * 62f, y + 14f).Blob()
                    .Solid(Ink.Hex(0x8E4F2A), Ink.Hex(0x643219), 9f, Line, LineWidth);
                P.Pop();
            }

            Eyes(face, y - 12f, Ink.Hex(0x6B3A1E), White);
            DrawMouth(face, y + 28f, 17f);
            P.Ellipse(face, y + 11f, 12f, 8.5f).Fill(Line);
            P.Ellipse(face - 4f, y + 8f, 3.4f, 2f).Fill(White.Fade(0.8f));
            // Kasket.
            P.Begin().To(-66f, y - 40f).To(-54f, y - 76f).To(8f, y - 88f).To(62f, y - 70f).To(70f, y - 40f).To(0f, y - 50f).Blob()
                .Solid(Ink.Hex(0x7A8F3A), Ink.Hex(0x4F6122), 12f, Line, LineWidth);
            P.Begin().To(-74f + face, y - 38f).To(0f + face, y - 52f).To(74f + face, y - 38f).To(0f + face, y - 34f).Blob().Fill(Ink.Hex(0x4F6122)).Stroke(Line, LineWidth, -1f, true);
        }

        private void DrawMouseHead(float face, float y)
        {
            for (int side = -1; side <= 1; side += 2) Ear(side, 58f, y - 44f, 0.1f, 39f, 41f, Ink.Hex(0xF2A3A8));
            Skull(y, 54f, 40f, 46f, 40f);
            P.Ellipse(face, y + 22f, 23f, 17f).Fill(look.Light);
            Eyes(face, y - 6f, Line, White, false, 6f);
            DrawMouth(face, y + 24f, 10f);
            P.Ellipse(face, y + 12f, 8f, 6.5f).Fill(Rose).Stroke(Line, 4f, -1f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++) P.Begin().To(face + (side * 26f), y + 14f + (i * 8f)).To(face + (side * 58f), y + 8f + (i * 16f)).Stroke(Line, 3f, 1.4f);
                // Burnunun ucunda hesap gözlüğü.
                P.Ellipse(face + (side * look.EyeGap), y - 5f, 21f, 21f).Stroke(Ink.Hex(0x8E2C5B), 5f, -1f, true);
            }

            P.Begin().To(face - 7f, y - 6f).To(face + 7f, y - 6f).Stroke(Ink.Hex(0x8E2C5B), 5f);
        }

        private void DrawGoatHead(float face, float y)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                P.Begin().To(side * 26f, y - 50f).To(side * 40f, y - 82f).To(side * 66f, y - 92f).To(side * 84f, y - 76f).Curve()
                    .Stroke(Line, 28f, 12f).Stroke(Ink.Hex(0xC9A06A), 18f, 5f);
                Ear(side, 70f, y - 8f, 1.25f, 13f, 30f, look.Light);
            }

            Skull(y, 54f, 36f, 56f, 62f);
            // Yazma: alnı saran çiçekli örtü.
            P.Begin().To(-56f, y - 14f).To(-50f, y - 48f).To(0f, y - 66f).To(50f, y - 48f).To(56f, y - 14f).To(30f, y - 36f).To(0f, y - 42f).To(-30f, y - 36f).Blob()
                .Solid(Ink.Hex(0xFFC21A), Paint.TurmericDark, 8f, Line, LineWidth);
            for (int i = -2; i <= 2; i++) P.Ellipse(i * 19f, y - 50f + (Math.Abs(i) * 6f), 5f, 5f).Fill(Paint.Pomegranate);
            Eyes(face, y - 8f, Ink.Hex(0x3C7A3A), White);
            P.Ellipse(face, y + 38f, 29f, 22f).Fill(look.Light);
            DrawMouth(face, y + 40f, 14f);
            for (int side = -1; side <= 1; side += 2) P.Ellipse(face + (side * 9f), y + 25f, 3.6f, 5f).Fill(Line);
            float sway = Motion.CharmLag * 12f;
            P.Begin().To(-15f + face, y + 60f).To(15f + face, y + 60f).To(6f + face + sway, y + 88f).To(face + sway - 4f, y + 94f).To(-9f + face + sway, y + 84f).Blob()
                .Solid(look.Fur, look.FurShade, 6f, Line, LineWidth);
            for (int side = -1; side <= 1; side += 2) Cheek(face + (side * 38f), y + 14f, 11f, Rose);
        }

        private void DrawBearHead(float face, float y)
        {
            for (int side = -1; side <= 1; side += 2) Ear(side, 62f, y - 50f, 0f, 23f, 23f, look.Light);
            Skull(y, 86f, 80f, 60f, 56f);
            P.Ellipse(face, y + 24f, 44f, 31f).Fill(look.Light);
            Eyes(face, y - 14f, Line, White, true, 12f);
            DrawMouth(face, y + 38f, 14f);
            P.Ellipse(face, y + 5f, 17f, 11f).Fill(Line);
            P.Ellipse(face - 5f, y + 1f, 5f, 2.6f).Fill(White.Fade(0.8f));
            // Pala bıyık.
            for (int side = -1; side <= 1; side += 2)
                P.Begin().To(face + (side * 2f), y + 18f).To(face + (side * 30f), y + 18f).To(face + (side * 56f), y + 32f + (Pose[Smile] * -9f)).To(face + (side * 66f), y + 18f + (Pose[Smile] * -9f))
                    .To(face + (side * 46f), y + 38f).To(face + (side * 18f), y + 33f).Blob().Fill(Line);
        }

        private void DrawCatHead(float face, float y)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                P.Push().TurnAt(side * 48f, y - 34f, side * -Motion.EarLag * 0.4f);
                P.Begin().To(side * 22f, y - 46f).To(side * 62f, y - 98f).To(side * 74f, y - 20f).Solid(look.Fur, look.FurShade, 9f, Line, LineWidth);
                P.Begin().To(side * 40f, y - 48f).To(side * 58f, y - 78f).To(side * 63f, y - 36f).Fill(Ink.Hex(0xF2A3A8));
                P.Pop();
            }

            Skull(y, 74f, 62f, 54f, 46f);
            P.Begin().To(face, y - 20f).To(face - 26f, y + 14f).To(face - 34f, y + 38f).To(face, y + 48f).To(face + 34f, y + 38f).To(face + 26f, y + 14f).Blob().Fill(look.Light);
            Eyes(face, y - 6f, Ink.Hex(0xF2B51D), Ink.Hex(0xFFF3C4), true, 9f);
            DrawMouth(face, y + 26f, 14f);
            P.Begin().To(face - 8f, y + 12f).To(face + 8f, y + 12f).To(face, y + 20f).Blob().Fill(Rose).Stroke(Line, 4f, -1f, true);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++) P.Begin().To(face + (side * 36f), y + 20f + (i * 9f)).To(face + (side * 82f), y + 13f + (i * 17f)).Stroke(look.Light, 3.4f, 1.6f);
            // Tek gözlük ve fes.
            P.Ellipse(face + look.EyeGap, y - 6f, 24f, 25f).Stroke(Gold, 6f, -1f, true);
            P.Begin().To(face + 56f, y + 4f).To(68f, y + 34f).To(62f, y + 58f).Curve().Stroke(Gold, 3.4f);
            P.Begin().To(-31f, y - 44f).To(-24f, y - 98f).To(24f, y - 98f).To(31f, y - 44f).To(0f, y - 38f).Solid(Paint.Pomegranate, Paint.PomegranateDark, 11f, Line, LineWidth);
            float sway = Motion.CharmLag * 14f;
            P.Begin().To(0f, y - 99f).To(26f, y - 94f).To(32f + sway, y - 68f).Curve().Stroke(Line, 5f);
            P.Begin().To(32f + sway, y - 70f).To(33f + sway, y - 50f).Stroke(Line, 11f, 13f);
        }

        private void DrawHenHead(float face, float y)
        {
            for (int i = -1; i <= 1; i++) P.Ellipse((i * 19f) + face * 0.5f, y - 62f + (Math.Abs(i) * 9f), 15f, 20f - (Math.Abs(i) * 3f)).Solid(Paint.Pomegranate, Paint.PomegranateDark, 5f, Line, LineWidth);
            Skull(y, 58f, 62f, 54f, 56f);
            Eyes(face, y - 12f, Line, White, false, 7f);
            float open = Pose[Mouth] * 13f, frown = Math.Max(0f, -Pose[Smile]) * 5f;
            P.Begin().To(face - 17f, y + 12f + open).To(face + 17f, y + 12f + open).To(face, y + 30f + open).Blob().Solid(Paint.TurmericDark, Ink.Hex(0xA85B00), 4f, Line, 5f);
            P.Begin().To(face - 22f, y + 11f + frown).To(face, y - 2f).To(face + 22f, y + 11f + frown).To(face, y + 24f).Blob().Solid(Gold, GoldDark, 5f, Line, 5f);
            float sway = Motion.CharmLag * 9f;
            for (int side = -1; side <= 1; side += 2)
            {
                P.Ellipse(face + (side * 8f) + sway, y + 38f, 8f, 13f).Solid(Paint.Pomegranate, Paint.PomegranateDark, 4f, Line, 4.5f);
                Cheek(face + (side * 43f), y + 10f, 11f, Rose);
            }
        }

        private void DrawCrowHead(float face, float y)
        {
            Skull(y, 60f, 52f, 52f, 50f);
            P.Ellipse(face, y - 6f, 52f, 30f).Fill(look.Light);
            Eyes(face, y - 8f, Ink.Hex(0xF2B51D), White, true, 8f);
            float open = Pose[Mouth] * 12f;
            P.Begin().To(face - 13f, y + 16f + open).To(face + 13f, y + 16f + open).To(face + 3f, y + 40f + open).Blob().Fill(Ink.Hex(0xB36A00)).Stroke(Line, 5f, -1f, true);
            P.Begin().To(face - 20f, y + 12f).To(face, y - 2f).To(face + 20f, y + 12f).To(face + 13f, y + 34f).To(face + 3f, y + 46f).To(face - 7f, y + 30f).Blob().Solid(Gold, GoldDark, 6f, Line, 5f);
            // Geniş kenarlı antikacı şapkası.
            P.Ellipse(0f, y - 44f, 84f, 15f).Solid(Ink.Hex(0x1F6A4C), Paint.TileDark, 6f, Line, LineWidth);
            P.Begin().To(-44f, y - 46f).To(-36f, y - 92f).To(0f, y - 84f).To(36f, y - 92f).To(44f, y - 46f).To(0f, y - 40f).Solid(Ink.Hex(0x1F6A4C), Paint.TileDark, 11f, Line, LineWidth);
            P.Begin().To(-42f, y - 56f).To(0f, y - 50f).To(42f, y - 56f).Stroke(Gold, 9f);
            P.Begin().To(38f, y - 58f).To(58f, y - 88f).To(54f, y - 112f).Curve().Stroke(Line, 15f, 8f).Stroke(Paint.Pomegranate, 7f, 2f);
        }

        private void DrawThiefHead(float face, float y)
        {
            for (int side = -1; side <= 1; side += 2) Ear(side, 52f, y - 42f, 0.2f, 21f, 24f, look.Light);
            Skull(y, 72f, 56f, 50f, 46f);
            P.Begin().To(face - 72f, y - 16f).To(face - 30f, y - 28f).To(face, y - 14f).To(face + 30f, y - 28f).To(face + 72f, y - 16f).To(face + 58f, y + 14f).To(face + 20f, y + 12f).To(face, y + 4f)
                .To(face - 20f, y + 12f).To(face - 58f, y + 14f).Blob().Fill(Line);
            P.Ellipse(face, y + 24f, 27f, 19f).Fill(look.Light);
            Eyes(face, y - 6f, Line, White);
            DrawMouth(face, y + 27f, 15f);
            P.Ellipse(face, y + 12f, 10f, 7f).Fill(Line);
            P.Begin().To(-62f, y - 36f).To(-46f, y - 68f).To(0f, y - 80f).To(46f, y - 68f).To(62f, y - 36f).To(0f, y - 46f).Blob().Solid(look.Cloth, look.ClothShade, 11f, Line, LineWidth);
            P.Begin().To(-60f, y - 38f).To(0f, y - 48f).To(60f, y - 38f).Curve().Stroke(Line, 19f).Stroke(Paint.Pomegranate, 10f);
        }

        private void DrawSweat(float y)
        {
            if (sweat < 0.05f) return;
            for (int i = 0; i < 4; i++)
            {
                float phase = (Motion.Time * 0.9f) + (i * 0.27f);
                float t = phase - (float)Math.Floor(phase), side = i % 2 == 0 ? -1f : 1f;
                float size = 11f * sweat * Maths.Sin(Math.Min(1f, t * 1.6f) * 1.57f);
                float x = side * (look.Half * 0.62f + (i * 5f)), top = y - 34f + (i * 9f) + (t * 52f);
                P.Begin().To(x, top - (size * 1.5f)).To(x + size, top + (size * 0.4f)).To(x, top + (size * 1.2f)).To(x - size, top + (size * 0.4f)).Blob().Fill(Sweat).Stroke(Line, 4f, -1f, true);
                P.Ellipse(x - (size * 0.3f), top + (size * 0.2f), size * 0.22f, size * 0.34f).Fill(White);
            }
        }

        private void DrawArm(bool left)
        {
            float side = left ? -1f : 1f;
            Point hand = Hand(left);
            bool isBird = kind == CustomerKind.Hen || kind == CustomerKind.Crow;
            float width = kind == CustomerKind.Bear ? 38f : kind == CustomerKind.Mouse ? 19f : 27f;
            Arm(new Point(side * look.Half * 0.72f, -(look.HeadY - 70f)), hand, width, isBird && !isThief ? look.Fur : look.Cloth, look.Light, isBird ? 0f : 9f);
            Paw(hand, width * 0.68f, look.Fur, look.FurShade);
        }
    }
}
