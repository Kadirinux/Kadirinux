using System;
using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    /// <summary>Fiyaka: her fiyata bir teklifi olan tilki. Silueti sivri üçgenler ve kocaman kuyruk.</summary>
    internal sealed class FiyakaArtist : CharacterArtist
    {
        private const int CoinFlip = 2;

        private static readonly Ink Fur = Ink.Hex(0xE8542B);
        private static readonly Ink FurShade = Ink.Hex(0xB93A1B);
        private static readonly Ink Cream = Ink.Hex(0xFFEBD0);
        private static readonly Ink CreamShade = Ink.Hex(0xEFC9A0);
        private static readonly Ink Sock = Ink.Hex(0x4A2B33);
        private static readonly Ink SockShade = Ink.Hex(0x331C24);
        private static readonly Ink Vest = Ink.Hex(0x7A3B8F);
        private static readonly Ink VestShade = Ink.Hex(0x582568);

        private static readonly EyeStyle Eyes = new EyeStyle
        {
            White = White, Iris = Ink.Hex(0xE09600), Pupil = Ink.Hex(0x33202A), Lid = FurShade, IrisSize = 0.68f, PupilSize = 0.36f, HasLid = true
        };

        public override float HalfWidth => 68f;
        public override float Height => 278f;
        public override Point MouthPosition => new Point(0f, -166f);

        protected override void DrawCharacter()
        {
            DrawTail();
            for (int side = -1; side <= 1; side += 2)
            {
                P.Begin().To(side * 23f, -54f).To(side * 25f, -14f).Stroke(Line, 35f).Stroke(Fur, 25f);
                P.Begin().To(side * 25f, -27f).To(side * 25f, -14f).Stroke(Sock, 25f);
                P.Ellipse(side * 31f, -8f, 23f, 11f).Solid(Sock, SockShade, 5f, Line, LineWidth);
            }

            P.Begin().To(-34f, -146f).To(-49f, -96f).To(-50f, -52f).To(0f, -36f).To(50f, -52f).To(49f, -96f).To(34f, -146f).To(0f, -154f).Blob()
                .Solid(Fur, FurShade, 14f, Line, LineWidth);
            P.Begin().To(-17f, -142f).To(17f, -142f).To(26f, -88f).To(17f, -50f).To(0f, -44f).To(-17f, -50f).To(-26f, -88f).Blob().Fill(Cream).Shade(CreamShade, 8f);
            DrawVest();
            DrawHead();
            DrawArm(true);
            DrawArm(false);
        }

        /// <summary>Kuyruk yedi boğumlu bir zincirdir; uca doğru gecikme büyür, kamçı gibi sallanır.</summary>
        private void DrawTail()
        {
            const int Joints = 7;
            float lag = Motion.TailLag, x = -26f, y = -52f, angle = 2.75f;
            var points = new Joint7();
            for (int i = 0; i < Joints; i++)
            {
                points.Set(i, new Point(x, y));
                angle += 0.19f + (lag * 0.13f + Maths.Sin(Motion.Time * 1.9f - i * 0.6f) * 0.05f) * (0.4f + i * 0.17f);
                x += Maths.Cos(angle) * 27f;
                y += Maths.Sin(angle) * 27f;
            }

            TailShape(points, 0, 7, LineWidth);
            P.Fill(Line);
            TailShape(points, 0, 7, 0f);
            P.Fill(Fur).Shade(FurShade, 13f, -0.6f, 0.8f);
            TailShape(points, 4, 7, -1f);
            P.Fill(Cream).Shade(CreamShade, 9f, -0.6f, 0.8f);
        }

        /// <summary>Yedi noktalık sabit dizi; her karede bellek ayırmamak için yapı olarak tutulur.</summary>
        private struct Joint7
        {
            private Point _a, _b, _c, _d, _e, _f, _g;

            public void Set(int index, Point value)
            {
                switch (index)
                {
                    case 0: _a = value; break;
                    case 1: _b = value; break;
                    case 2: _c = value; break;
                    case 3: _d = value; break;
                    case 4: _e = value; break;
                    case 5: _f = value; break;
                    default: _g = value; break;
                }
            }

            public Point Get(int index)
            {
                switch (index)
                {
                    case 0: return _a;
                    case 1: return _b;
                    case 2: return _c;
                    case 3: return _d;
                    case 4: return _e;
                    case 5: return _f;
                    default: return _g;
                }
            }
        }

        private static float TailWidth(int joint)
        {
            switch (joint)
            {
                case 0: return 11f;
                case 1: return 19f;
                case 2: return 26f;
                case 3: return 31f;
                case 4: return 31f;
                case 5: return 23f;
                default: return 5f;
            }
        }

        private void TailShape(in Joint7 points, int from, int to, float grow)
        {
            P.Begin();
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < to - from; k++)
                {
                    int i = pass == 0 ? from + k : to - 1 - k;
                    Point before = points.Get(Math.Max(0, i - 1)), after = points.Get(Math.Min(6, i + 1)), along = after - before;
                    float size = (TailWidth(i) + grow) / Math.Max(along.Length, 0.01f) * (pass == 0 ? 1f : -1f);
                    Point at = points.Get(i);
                    P.To(at.X - along.Y * size, at.Y + along.X * size);
                }

            P.Blob();
        }

        private void DrawVest()
        {
            for (int side = -1; side <= 1; side += 2)
                P.Begin().To(side * 20f, -148f).To(side * 39f, -138f).To(side * 53f, -94f).To(side * 53f, -56f).To(side * 24f, -46f).To(side * 13f, -62f)
                    .To(side * 25f, -100f).Solid(Vest, VestShade, side > 0 ? 9f : 3f, Line, LineWidth);
            for (int i = 0; i < 2; i++) P.Ellipse(-32f, -86f + i * 19f, 4.4f, 4.4f).Fill(Gold);

            // Papyon, başın altında kalır ama uçları görünür.
            P.Push().TurnAt(0f, -141f, Motion.CharmLag * 0.25f);
            for (int side = -1; side <= 1; side += 2)
                P.Begin().To(0f, -141f).To(side * 27f, -154f).To(side * 27f, -128f).Stroke(Line, LineWidth * 1.8f, -1f, true).Fill(Gold);
            P.Ellipse(0f, -141f, 7.5f, 8f).Stroke(Line, LineWidth, -1f, true).Fill(GoldDark);
            P.Pop();
        }

        private void DrawHead()
        {
            float yaw = Pose[Yaw], face = yaw * 15f;
            P.Push().Move(Pose[HeadX], Pose[HeadY]).TurnAt(0f, -152f, Pose[HeadTilt]);
            for (int side = -1; side <= 1; side += 2)
            {
                P.Push().TurnAt(side * 42f, -238f, side * (0.06f - Motion.EarLag * 0.75f));
                P.Begin().To(side * 14f, -244f).To(side * 34f, -282f).To(side * 57f, -312f).To(side * 68f, -270f).To(side * 66f, -222f).To(side * 38f, -224f).Blob()
                    .Solid(Fur, FurShade, 10f, Line, LineWidth);
                P.Begin().To(side * 31f, -247f).To(side * 53f, -290f).To(side * 57f, -238f).Fill(Cream);
                P.Begin().To(side * 44f, -291f).To(side * 57f, -309f).To(side * 64f, -286f).Fill(Sock);
                P.Pop();
            }

            P.Begin().To(0f, -252f).To(-44f, -246f).To(-70f, -212f).To(-80f, -178f).To(-44f, -160f).To(0f, -142f).To(44f, -160f).To(80f, -178f).To(70f, -212f)
                .To(44f, -246f).Blob().Solid(Fur, FurShade, 14f, Line, LineWidth);
            for (int side = -1; side <= 1; side += 2)
                P.Begin().To(face * 0.8f, -192f).To(side * 36f + face * 0.7f, -194f).To(side * 71f, -178f).To(side * 42f, -164f).To(side * 5f, -149f).To(face * 0.8f, -160f)
                    .Blob().Fill(Cream);
            P.Ellipse(face * 0.8f, -169f, 17f, 16f).Fill(Cream);

            for (int side = -1; side <= 1; side += 2)
            {
                Cheek(face + side * 50f, -178f, 9f, Ink.Hex(0xF08A6C));
                P.Push().TurnAt(face + side * 31f, -207f, side * -0.2f);
                Eye(face + side * 31f, -207f, 17f, 15.5f, Eyes);
                P.Pop();
                Brow(face + side * 31f, -231f, 13f, side, Sock, 6.5f);
            }

            DrawMouth(face * 1.2f, -170f, 17f);
            P.Begin().To(face * 1.3f - 11f, -189f).To(face * 1.3f + 11f, -189f).To(face * 1.3f, -176f).Blob().Stroke(Line, 4f, -1f, true).Fill(Sock);
            P.Ellipse(face * 1.3f - 4f, -186.5f, 2.6f, 1.6f).Fill(White);
            P.Pop();
        }

        private void DrawArm(bool left)
        {
            float side = left ? -1f : 1f;
            Point hand = Hand(left);
            Arm(new Point(side * 41f, -128f), hand, 20f, Fur, Sock, 24f);
            if (!left) DrawHeldCoin(hand);
            Paw(hand, 14.5f, Sock, SockShade);
        }

        private void DrawHeldCoin(Point hand)
        {
            float prop = Pose[Prop];
            if (prop < 0.5f) return;
            if (prop < CoinFlip - 0.5f)
            {
                EffectPlayer.Coin(P, hand.X, hand.Y - 25f, 19f, 1f);
                return;
            }

            // Yazı tura: 0,45-1,2 sn arasında para havada döner.
            float flight = Maths.Clamp((Motion.ClipTime - 0.45f) / 0.75f);
            float rise = 4f * flight * (1f - flight) * 120f;
            EffectPlayer.Coin(P, hand.X, hand.Y - 21f - rise, 16f, flight > 0f && flight < 1f ? Maths.Cos(flight * 19f) : 1f);
        }
    }
}
