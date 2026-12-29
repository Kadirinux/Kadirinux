using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    /// <summary>Telaş: her haberi ilk yetiştiren martı. Silueti ince ve uzun.</summary>
    internal sealed class TelasArtist : CharacterArtist
    {
        private static readonly Ink Feather = Ink.Hex(0xFFFAEE);
        private static readonly Ink FeatherShade = Ink.Hex(0xDCD3CF);
        private static readonly Ink Wing = Ink.Hex(0x9C9AA6);
        private static readonly Ink WingShade = Ink.Hex(0x77747F);
        private static readonly Ink WingTip = Ink.Hex(0x3F3A46);
        private static readonly Ink Beak = Ink.Hex(0xFFAE00);
        private static readonly Ink BeakShade = Ink.Hex(0xDD8100);
        private static readonly Ink Cap = Ink.Hex(0xD9363B);
        private static readonly Ink CapShade = Ink.Hex(0xA81F28);
        private static readonly Ink Bag = Ink.Hex(0x9A5B2E);
        private static readonly Ink BagShade = Ink.Hex(0x74411E);

        private static readonly EyeStyle Eyes = new EyeStyle
        {
            White = White, Iris = Ink.Hex(0x33202A), Pupil = Ink.Hex(0x33202A), Lid = FeatherShade, IrisSize = 0.42f, PupilSize = 0.4f, HasLid = true
        };

        public override float HalfWidth => 66f;
        public override float Height => 300f;
        public override Point MouthPosition => new Point(18f, -212f);

        protected override void DrawCharacter()
        {
            DrawLegs();
            // Kuyruk teleği
            P.Push().TurnAt(-40f, -62f, Motion.TailLag * 0.35f);
            P.Begin().To(-34f, -88f).To(-92f, -58f).To(-98f, -44f).To(-80f, -42f).To(-34f, -46f).Blob().Solid(Wing, WingShade, 8f, Line, LineWidth);
            P.Pop();

            P.Begin().To(-30f, -196f).To(-50f, -140f).To(-60f, -88f).To(-42f, -44f).To(0f, -32f).To(44f, -44f).To(60f, -88f).To(48f, -140f).To(30f, -196f)
                .To(0f, -206f).Blob().Solid(Feather, FeatherShade, 16f, Line, LineWidth);
            for (int i = -1; i <= 1; i++)
                P.Begin().To(i * 17f - 6f, -72f - (i == 0 ? 10f : 0f)).To(i * 17f, -66f - (i == 0 ? 10f : 0f)).To(i * 17f + 6f, -72f - (i == 0 ? 10f : 0f))
                    .Curve().Stroke(FeatherShade, 4f);
            DrawBag();
            DrawHead();
            DrawWing(true);
            DrawWing(false);
        }

        private void DrawLegs()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 22f;
                P.Begin().To(x, -42f).To(x + side * 2f, -8f).Stroke(Line, 15f).Stroke(Beak, 7f);
                P.Begin().To(x, -12f).To(x + 26f, -2f).To(x + 12f, 1f).To(x, 3f).To(x - 12f, 1f).To(x - 24f, -2f)
                    .Stroke(Line, LineWidth * 1.6f, -1f, true).Fill(Beak);
            }
        }

        private void DrawBag()
        {
            P.Begin().To(-37f, -170f).To(0f, -128f).To(42f, -92f).Curve().Stroke(Line, 15f).Stroke(Bag, 8f);
            P.Push().TurnAt(40f, -100f, Motion.CharmLag * 0.4f);
            P.Push().Move(40f, -96f).Turn(0.12f);
            P.RoundRect(-19f, -21f, 17f, 32f, 3f).Stroke(Line, 7f, -1f, true).Fill(Ink.Hex(0xFFF6E0));
            P.RoundRect(-3f, -26f, 17f, 36f, 3f).Stroke(Line, 7f, -1f, true).Fill(Ink.Hex(0xFFF6E0));
            P.Pop();
            P.RoundRect(14f, -96f, 54f, 42f, 8f).Solid(Bag, BagShade, 9f, Line, LineWidth);
            P.Begin().To(14f, -92f).To(68f, -92f).To(62f, -73f).To(41f, -67f).To(20f, -73f).Fill(Ink.Hex(0xB97340)).Stroke(Line, 4.5f, -1f, true);
            P.Ellipse(41f, -69f, 5f, 5f).Fill(Gold);
            P.Pop();
        }

        private void DrawHead()
        {
            float yaw = Pose[Yaw], face = yaw * 17f;
            P.Push().Move(Pose[HeadX], Pose[HeadY]).TurnAt(0f, -182f, Pose[HeadTilt]);
            P.Begin().To(0f, -286f).To(-40f, -272f).To(-55f, -234f).To(-44f, -198f).To(-20f, -184f).To(20f, -184f).To(44f, -198f).To(55f, -234f).To(40f, -272f)
                .Blob().Solid(Feather, FeatherShade, 13f, Line, LineWidth);

            for (int side = -1; side <= 1; side += 2)
            {
                Cheek(face + side * 38f, -212f, 9f, Ink.Hex(0xF7A08C));
                Eye(face + side * 21f, -238f, 18f, 20f, Eyes);
            }

            DrawBeak(face, yaw);
            DrawCap(yaw);
            // Kaşlar şapkanın üstüne çizilir ki şaşkınlık uzaktan da okunsun.
            for (int side = -1; side <= 1; side += 2) Brow(face + side * 23f, -267f, 11f, side, Line, 6.5f);
            P.Pop();
        }

        private void DrawBeak(float face, float yaw)
        {
            float open = Pose[Mouth] * 21f, round = 1f - Pose[MouthWide] * 0.1f, reach = 27f + yaw * 7f * (yaw < 0f ? -1f : 1f);
            float lean = face * 1.25f, smile = Pose[Smile] * 5f;
            // Alt gaga önce, üst gaga sonra; ağız açıldıkça yalnızca alt parça iner.
            P.Begin().To(lean - 19f, -216f).To(lean + 19f, -216f).To(lean + 11f, -203f + open).To(lean, -197f + open * 1.15f).To(lean - 11f, -203f + open).Blob()
                .Solid(open > 3f ? Ink.Hex(0x7A1F33) : BeakShade, BeakShade, 0f, Line, LineWidth);
            if (open > 3f)
                P.Ellipse(lean, -203f + open * 0.95f, 11f, 4f + open * 0.14f).Fill(BeakShade);
            P.Begin().To(lean - reach * round, -214f - smile).To(lean - 14f, -229f).To(lean, -235f).To(lean + 14f, -229f).To(lean + reach * round, -214f - smile)
                .To(lean + 10f, -207f).To(lean, -200f).To(lean - 10f, -207f).Blob().Solid(Beak, BeakShade, 7f, Line, LineWidth);
            P.Ellipse(lean, -205f, 5f, 4f).Fill(Cap);
            for (int side = -1; side <= 1; side += 2) P.Ellipse(lean + side * 6f, -225f, 2.2f, 1.6f).Fill(Line);
        }

        private void DrawCap(float yaw)
        {
            P.Push().TurnAt(0f, -266f, -0.1f + Motion.EarLag * -0.18f).Move(0f, -15f - System.Math.Max(0f, Motion.EarLag) * 9f);
            P.Begin().To(-48f, -264f).To(-56f, -292f).To(-26f, -314f).To(22f, -313f).To(52f, -292f).To(48f, -264f).To(0f, -270f).Blob()
                .Solid(Cap, CapShade, 13f, Line, LineWidth);
            for (int side = -1; side <= 1; side += 2)
                P.Begin().To(0f, -313f).To(side * 20f, -293f).To(side * 24f, -272f).Curve().Stroke(CapShade, 4f);
            P.Ellipse(0f, -315f, 7f, 5f).Stroke(Line, 5f, -1f, true).Fill(Cap);
            P.Begin().To(-44f + yaw * 14f, -270f).To(yaw * 14f, -281f).To(44f + yaw * 14f, -270f).To(36f + yaw * 16f, -258f).To(yaw * 16f, -264f)
                .To(-36f + yaw * 16f, -258f).Blob().Solid(CapShade, CapShade, 0f, Line, LineWidth);
            P.Pop();
        }

        private void DrawWing(bool left)
        {
            float side = left ? -1f : 1f;
            var shoulder = new Point(side * 43f, -160f);
            Point hand = Hand(left), along = hand - shoulder;
            float length = System.Math.Max(along.Length, 46f);
            if (!left && Pose[Prop] > 0.5f) Newspaper(new Point(hand.X, hand.Y - 8f), 0.14f + Motion.CharmLag * 0.3f);
            // Kanat, x ekseni omuzdan ele bakacak biçimde yerel uzayda çizilir. side ile çarpım tüyleri aşağıda tutar.
            P.Push().Move(shoulder.X, shoulder.Y).Turn((float)System.Math.Atan2(along.Y, along.X)).Scale(1f, side);
            P.Begin().To(-9f, -12f).To(length * 0.45f, -19f).To(length * 0.86f, -13f).To(length + 13f, 0f).To(length * 0.9f, 15f)
                .To(length * 0.66f, 27f).To(length * 0.3f, 25f).To(-9f, 13f).Blob().Solid(Wing, WingShade, 8f, Line, LineWidth);
            for (int i = 0; i < 3; i++)
                P.Ellipse(length * (1.02f - i * 0.15f), 1f + i * 9f, 19f, 6.5f, 0.12f).Stroke(Line, 5f, -1f, true).Fill(WingTip);
            for (int i = 0; i < 2; i++)
                P.Begin().To(length * (0.3f + i * 0.2f), 2f).To(length * (0.4f + i * 0.2f), 14f).Stroke(WingShade, 4f);
            P.Pop();
        }
    }
}
