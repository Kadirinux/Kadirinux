using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    /// <summary>Tombik: kazandığını yanağında saklayan hamster esnaf. Silueti yuvarlak.</summary>
    internal sealed class TombikArtist : CharacterArtist
    {
        private static readonly Ink Fur = Ink.Hex(0xF2A541);
        private static readonly Ink FurShade = Ink.Hex(0xD07F22);
        private static readonly Ink Cream = Ink.Hex(0xFFEFD0);
        private static readonly Ink CreamShade = Ink.Hex(0xF0CF9C);
        private static readonly Ink Skin = Ink.Hex(0xF7A08C);
        private static readonly Ink SkinShade = Ink.Hex(0xDB7768);
        private static readonly Ink Apron = Ink.Hex(0x2F8F3A);
        private static readonly Ink ApronShade = Ink.Hex(0x1F6A2B);
        private static readonly Ink Bead = Ink.Hex(0x33202A);

        private static readonly EyeStyle Eyes = new EyeStyle { White = Bead, Iris = Bead, Pupil = Bead, IrisSize = 0.5f, PupilSize = 0.4f };

        public override float HalfWidth => 92f;
        public override float Height => 268f;
        public override Point MouthPosition => new Point(0f, -158f);

        protected override void DrawCharacter()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                P.Ellipse(side * 38f, -8f, 27f, 13f).Solid(Skin, SkinShade, 6f, Line, LineWidth);
                for (int toe = -1; toe <= 1; toe++)
                    P.Begin().To(side * 42f + toe * 9f, -5f).To(side * 43f + toe * 10f, 1f).Stroke(Line, 3f);
            }

            P.Begin().To(-58f, -138f).To(-90f, -82f).To(-84f, -28f).To(-46f, -9f).To(0f, -6f).To(46f, -9f).To(84f, -28f).To(90f, -82f).To(58f, -138f)
                .To(0f, -150f).Blob().Solid(Fur, FurShade, 18f, Line, LineWidth);
            DrawApron();
            DrawHead();
            DrawArm(true);
            DrawArm(false);
        }

        private void DrawApron()
        {
            P.Begin().To(-52f, -122f).To(0f, -112f).To(52f, -122f).To(66f, -70f).To(60f, -20f).To(0f, -12f).To(-60f, -20f).To(-66f, -70f).Blob()
                .Solid(Apron, ApronShade, 15f, Line, LineWidth);
            // Kese, gövdeden biraz geç sallanır; içindeki paralar kenardan görünür.
            P.Push().TurnAt(0f, -78f, Motion.CharmLag * 0.16f);
            for (int i = -1; i <= 1; i++) EffectPlayer.Coin(P, i * 18f, -66f - (i == 0 ? 7f : 0f), 14f, 1f);
            P.Begin().To(-38f, -62f).To(38f, -62f).To(33f, -26f).To(0f, -20f).To(-33f, -26f).Fill(Ink.Hex(0xFFC800)).Shade(GoldDark, 9f)
                .Stroke(Line, LineWidth, -1f, true);
            P.Begin().To(-29f, -53f).To(29f, -53f).Stroke(GoldDark, 3f);
            P.Pop();
        }

        private void DrawHead()
        {
            float yaw = Pose[Yaw], puff = Pose[Cheeks] * 17f + Pose[Mouth] * 2f, face = yaw * 15f;
            P.Push().Move(Pose[HeadX], Pose[HeadY]).TurnAt(0f, -135f, Pose[HeadTilt]);
            for (int side = -1; side <= 1; side += 2)
            {
                P.Push().TurnAt(side * 58f, -238f, side * (0.1f - Motion.EarLag * 0.5f));
                P.Ellipse(side * 62f - yaw * 5f, -250f, 27f, 28f).Solid(Fur, FurShade, 9f, Line, LineWidth);
                P.Ellipse(side * 62f - yaw * 5f, -247f, 15f, 16f).Fill(Skin).Shade(SkinShade, 6f, -0.2f, -0.98f);
                P.Pop();
            }

            P.Begin().To(0f, -266f).To(-54f, -256f).To(-88f, -212f).To(-98f - puff, -160f).To(-66f - puff * 0.6f, -119f).To(0f, -108f)
                .To(66f + puff * 0.6f, -119f).To(98f + puff, -160f).To(88f, -212f).To(54f, -256f).Blob()
                .Solid(Fur, FurShade, 17f, Line, LineWidth);

            // Alından buruna inen açık şerit ve iki dolgun yanak.
            P.Begin().To(face - 10f, -257f).To(face + 10f, -257f).To(face + 17f, -212f).To(face + 13f, -182f).To(face - 13f, -182f).To(face - 17f, -212f)
                .Blob().Fill(Cream);
            for (int side = -1; side <= 1; side += 2)
                P.Ellipse(face * 0.8f + side * (41f + puff * 0.75f), -147f, 43f + puff * 0.7f, 31f + puff * 0.3f).Fill(Cream).Shade(CreamShade, 8f);
            P.Ellipse(face, -156f, 27f, 27f).Fill(Cream);

            P.Begin().To(-13f, -262f).To(-12f, -276f).To(-1f, -287f).To(14f, -289f).To(6f, -280f).To(20f, -276f).To(13f, -262f).Blob()
                .Stroke(Line, LineWidth * 1.8f, -1f, true).Fill(Fur);
            P.Ellipse(0f, -258f, 15f, 7f).Fill(Fur);
            DrawPencil();

            for (int side = -1; side <= 1; side += 2)
            {
                Cheek(face + side * (66f + puff * 0.6f), -161f, 14f, Skin);
                Eye(face + side * 41f, -192f, 15f, 17f, Eyes);
                Brow(face + side * 42f, -222f, 12f, side, Bead, 6f);
            }

            // Kesici dişler ağız kapalıyken de görünür; Tombik'in imzası.
            float jaw = Pose[Mouth] * 5f;
            DrawMouth(face, -157f, 17f);
            P.RoundRect(face - 8f, -157f + jaw * 0.2f, 16f, 12f, 3f).Stroke(Line, 5f, -1f, true).Fill(White);
            P.Begin().To(face, -156f).To(face, -147f).Stroke(Line, 2.2f);
            P.Begin().To(face - 9f, -176f).To(face + 9f, -176f).To(face, -165f).Blob().Stroke(Line, 5f, -1f, true).Fill(Skin);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++)
                    P.Begin().To(face + side * 52f, -148f + i * 10f).To(face + side * (86f + puff), -151f + i * 15f).Stroke(Line, 2.6f, 1.2f);
            P.Pop();
        }

        /// <summary>Kulağının arkasındaki kurşun kalem; hesap yapmaya hep hazır.</summary>
        private void DrawPencil()
        {
            P.Push().Move(74f - Pose[Yaw] * 6f, -226f).Turn(-0.95f - Motion.EarLag * 0.2f);
            P.Begin().To(-30f, -6f).To(26f, -6f).To(41f, 0f).To(26f, 6f).To(-30f, 6f).Stroke(Line, 9f, -1f, true).Fill(Ink.Hex(0xFFC800));
            P.Begin().To(26f, -6f).To(41f, 0f).To(26f, 6f).Fill(Cream);
            P.Begin().To(35f, -2.4f).To(41f, 0f).To(35f, 2.4f).Fill(Line);
            P.Begin().To(-30f, -6f).To(-19f, -6f).To(-19f, 6f).To(-30f, 6f).Fill(Skin);
            P.Pop();
        }

        private void DrawArm(bool left)
        {
            float side = left ? -1f : 1f;
            Point hand = Hand(left);
            Arm(new Point(side * 68f, -112f), hand, 25f, Fur, Cream);
            if (!left && Pose[Prop] > 0.5f) EffectPlayer.Coin(P, hand.X, hand.Y - 24f, 19f, 1f);
            Paw(hand, 17f, Cream, CreamShade);
        }
    }
}
