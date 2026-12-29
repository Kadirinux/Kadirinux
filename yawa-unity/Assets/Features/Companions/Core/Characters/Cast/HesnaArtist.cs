using System;
using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    /// <summary>Hesna Hanım: hesabı şaşmayan kaplumbağa. Silueti geniş bir kubbe; korkunca başını çeker.</summary>
    internal sealed class HesnaArtist : CharacterArtist
    {
        private static readonly Ink Skin = Ink.Hex(0x8CC152);
        private static readonly Ink SkinShade = Ink.Hex(0x649733);
        private static readonly Ink Shell = Ink.Hex(0xB5532F);
        private static readonly Ink ShellShade = Ink.Hex(0x86381F);
        private static readonly Ink Tile = Ink.Hex(0xDB7B45);
        private static readonly Ink Belly = Ink.Hex(0xFFE2A6);
        private static readonly Ink BellyShade = Ink.Hex(0xE9BC6C);
        private static readonly Ink Shawl = Ink.Hex(0x8E4BA8);
        private static readonly Ink ShawlShade = Ink.Hex(0x67307D);
        private static readonly Ink Frame = Ink.Hex(0xE09600);

        private static readonly EyeStyle Eyes = new EyeStyle
        {
            White = White, Iris = Ink.Hex(0x7A4A1E), Pupil = Ink.Hex(0x33202A), Lid = SkinShade, IrisSize = 0.62f, PupilSize = 0.36f, HasLid = true
        };

        public override float HalfWidth => 104f;
        public override float Height => 262f;
        public override Point MouthPosition => new Point(0f, -184f);

        protected override void DrawCharacter()
        {
            float tuck = Maths.Clamp(Pose[Tuck]);
            DrawShell();
            for (int side = -1; side <= 1; side += 2)
            {
                P.Begin().To(side * 30f, -34f).To(side * 66f, -32f).To(side * 70f, -6f).To(side * 48f, 1f).To(side * 24f, -4f).Blob()
                    .Solid(Skin, SkinShade, 9f, Line, LineWidth);
                for (int i = 0; i < 3; i++) P.Ellipse(side * (36f + i * 12f), -3f, 4f, 3.4f).Fill(Belly);
            }

            // Boyun ve baş, karın kabuğunun arkasında kaldığı için içeri çekilme doğal görünür.
            P.Push().Move(Pose[HeadX], Pose[HeadY] + tuck * 74f);
            P.Begin().To(-22f, -200f).To(22f, -200f).To(27f, -110f).To(-27f, -110f).Fill(Skin).Shade(SkinShade, 12f).Stroke(Line, LineWidth, -1f, true);
            DrawHead();
            P.Pop();

            DrawBelly();
            DrawShawl();
            DrawArm(true);
            DrawArm(false);
        }

        private void DrawShell()
        {
            P.Begin().To(0f, -176f).To(-62f, -164f).To(-102f, -118f).To(-108f, -62f).To(-78f, -22f).To(0f, -12f).To(78f, -22f).To(108f, -62f).To(102f, -118f)
                .To(62f, -164f).Blob().Solid(Shell, ShellShade, 15f, Line, LineWidth);
            for (int side = -1; side <= 1; side += 2)
            {
                P.Begin().To(side * 72f, -146f).To(side * 92f, -118f).To(side * 80f, -100f).To(side * 62f, -108f).Fill(Tile);
                P.Begin().To(side * 82f, -90f).To(side * 98f, -96f).To(side * 98f, -58f).To(side * 80f, -56f).Fill(Tile);
            }
        }

        private void DrawBelly()
        {
            P.Begin().To(0f, -142f).To(-48f, -134f).To(-70f, -92f).To(-62f, -36f).To(0f, -20f).To(62f, -36f).To(70f, -92f).To(48f, -134f).Blob()
                .Solid(Belly, BellyShade, 15f, Line, LineWidth);
            P.Begin().To(-55f, -62f).To(0f, -54f).To(55f, -62f).Curve().Stroke(BellyShade, 4f);
            P.Begin().To(0f, -96f).To(0f, -28f).Stroke(BellyShade, 4f);
        }

        /// <summary>Örgü şal ve boncuklu iğne; ucu yürürken geç sallanır.</summary>
        private void DrawShawl()
        {
            for (int i = 0; i < 2; i++)
            {
                P.Push().TurnAt(6f, -112f, 0.16f - i * 0.42f + Motion.CharmLag * (0.35f + i * 0.1f));
                P.Begin().To(-9f, -116f).To(17f, -116f).To(21f, -66f).To(-13f, -66f).Solid(Shawl, ShawlShade, 8f, Line, LineWidth);
                P.Begin().To(-11f, -79f).To(19f, -79f).Stroke(Gold, 5f);
                for (int k = 0; k < 4; k++) P.Begin().To(-10f + k * 9.5f, -65f).To(-10f + k * 9.5f, -56f).Stroke(Shawl, 4f);
                P.Pop();
            }

            P.Begin().To(-60f, -146f).To(-30f, -128f).To(0f, -123f).To(30f, -128f).To(60f, -146f).To(64f, -128f).To(34f, -106f).To(0f, -99f).To(-34f, -106f)
                .To(-64f, -128f).Blob().Solid(Shawl, ShawlShade, 10f, Line, LineWidth);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 22f, y = -114f - Math.Abs(i) * Math.Abs(i) * 4.4f;
                P.Begin().To(x, y - 6f).To(x + 6f, y).To(x, y + 6f).To(x - 6f, y).Fill(Gold);
            }
        }

        private void DrawHead()
        {
            float yaw = Pose[Yaw], face = yaw * 14f;
            P.Push().TurnAt(0f, -168f, Pose[HeadTilt]);
            P.Begin().To(0f, -262f).To(-44f, -250f).To(-62f, -214f).To(-52f, -178f).To(-24f, -163f).To(24f, -163f).To(52f, -178f).To(62f, -214f).To(44f, -250f).Blob()
                .Solid(Skin, SkinShade, 14f, Line, LineWidth);
            P.Ellipse(-16f + face * 0.4f, -250f, 8f, 5f, -0.2f).Fill(SkinShade);
            P.Ellipse(10f + face * 0.4f, -253f, 6f, 4f, 0.2f).Fill(SkinShade);

            for (int side = -1; side <= 1; side += 2)
            {
                Cheek(face + side * 42f, -184f, 11f, Ink.Hex(0xF08A6C));
                Eye(face + side * 25f, -209f, 16f, 17f, Eyes);
                Brow(face + side * 27f, -242f, 13f, side, Ink.Hex(0x4C6E2A), 6.5f);
            }

            DrawGlasses(face);
            for (int side = -1; side <= 1; side += 2) P.Ellipse(face + side * 4f, -193f, 2f, 2.6f).Fill(Line);
            DrawMouth(face, -181f, 17f);
            P.Pop();
        }

        /// <summary>Altın çerçeve; camlar boş bırakılır, parlama ya da cam efekti kullanılmaz.</summary>
        private void DrawGlasses(float face)
        {
            float slip = Pose[Squash] * 14f;
            for (int side = -1; side <= 1; side += 2)
            {
                P.Ellipse(face + side * 25f, -208f + slip, 22f, 22f).Stroke(Line, 9.5f, -1f, true).Stroke(Frame, 4.5f, -1f, true);
                P.Begin().To(face + side * 47f, -211f + slip).To(side * 58f + face * 0.3f, -216f).Stroke(Line, 7f).Stroke(Frame, 3f);
            }

            P.Begin().To(face - 4f, -211f + slip).To(face, -214f + slip).To(face + 4f, -211f + slip).Curve().Stroke(Line, 7f).Stroke(Frame, 3f);
        }

        private void DrawArm(bool left)
        {
            float side = left ? -1f : 1f;
            Point hand = Hand(left);
            // Başını tutarken eller, kabuğa çekilen başı izler.
            float raised = Maths.Smooth((-hand.Y / Height - 0.6f) / 0.15f) * Maths.Clamp(Pose[Tuck]);
            hand = new Point(hand.X * (1f - raised * 0.18f), hand.Y + raised * 74f);
            Arm(new Point(side * 66f, -112f), hand, 27f, Skin, Skin);
            if (!left && Pose[Prop] > 0.5f) EffectPlayer.Coin(P, hand.X, hand.Y - 26f, 19f, 1f);
            Paw(hand, 18f, Skin, SkinShade);
        }
    }
}
