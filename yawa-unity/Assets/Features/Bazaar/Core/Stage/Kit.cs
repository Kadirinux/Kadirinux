using System;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    internal enum Tone { Main, Quiet, Go, Danger }

    /// <summary>
    /// Arayüz parçaları. Hepsi tezgâhın kendi malzemesidir: tahta, kumaş, karton etiket, deri kese.
    /// Sarı yalnızca ekranın tek ana düğmesinde kullanılır.
    /// </summary>
    internal static class Kit
    {
        public const float Lip = 8f;
        private const float OutlineWidth = 3.4f;

        private static CharacterArtist? tombik;
        private static CompanionAnimator? tombikMotion;

        // ---------------------------------------------------------------- düğme

        public static bool Button(Stage stage, Painter p, string id, Box box, string text, Tone tone = Tone.Main, float size = 26f, string note = "")
        {
            bool isClicked = stage.Touch.Add(id, box);
            Pressable(stage, p, box, stage.Touch.GetPress(id), tone, () =>
            {
                float fitted = Lettering.Sign.Fit(text, size, box.Width - 28f), y = box.CenterY + (fitted * 0.33f) - (note.Length > 0 ? 9f : 0f);
                if (tone == Tone.Quiet)
                {
                    Lettering.Sign.Draw(p, text, box.CenterX, y, fitted, Paint.Line, Align.Center);
                }
                else
                {
                    Lettering.Sign.DrawBold(p, text, box.CenterX, y, fitted, Paint.White, Paint.Line);
                }

                if (note.Length > 0)
                {
                    Lettering.Talk.Draw(p, note, box.CenterX, box.Bottom - 13f, Lettering.Talk.Fit(note, 14f, box.Width - 24f), tone == Tone.Main || tone == Tone.Quiet ? Paint.Line : Paint.White, Align.Center);
                }
            });
            if (isClicked)
            {
                stage.Sound(SoundCue.Tap);
                stage.Haptic(HapticCue.Tick);
            }

            return isClicked;
        }

        /// <summary>Kalın dudaklı gövde; basılınca yüzü dudağın içine çöker.</summary>
        public static void Pressable(Stage stage, Painter p, Box box, float press, Tone tone, Action drawFace)
        {
            (Ink face, Ink lip, Ink glint) = tone switch
            {
                Tone.Main => (Paint.Turmeric, Paint.TurmericDark, Paint.TurmericLight),
                Tone.Go => (Paint.Leaf, Paint.LeafDark, Paint.LeafLight),
                Tone.Danger => (Paint.Pomegranate, Paint.PomegranateDark, Paint.PomegranateLight),
                _ => (Paint.Paper, Paint.PaperDark, Paint.White),
            };
            float radius = Math.Min(22f, box.Height * 0.36f);
            p.RoundRect(box.X, box.Y + Lip, box.Width, box.Height, radius).Fill(lip).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.Push().Move(0f, press * Lip);
            p.RoundRect(box.X, box.Y, box.Width, box.Height, radius).Fill(face);
            // Üst kenarda ışık şeridi: düğme düz bir dikdörtgen değil, cilalı bir taş gibi durur.
            p.RoundRect(box.X + 7f, box.Y + 5f, box.Width - 14f, Math.Min(16f, box.Height * 0.26f), 8f).Fill(glint);
            p.RoundRect(box.X, box.Y, box.Width, box.Height, radius).Stroke(Paint.Line, OutlineWidth, -1f, true);
            drawFace();
            p.Pop();
        }

        /// <summary>Köşedeki yuvarlak küçük düğme: geri, ses.</summary>
        public static bool Round(Stage stage, Painter p, string id, float x, float y, Action<Painter> icon)
        {
            const float R = 21f;
            bool isClicked = stage.Touch.Add(id, new Box(x - R, y - R, R * 2f, R * 2f));
            p.Ellipse(x, y + 5f, R, R).Fill(Paint.PaperDark).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.Push().Move(x, y + (stage.Touch.GetPress(id) * 5f));
            p.Ellipse(0f, 0f, R, R).Fill(Paint.Paper).Stroke(Paint.Line, OutlineWidth, -1f, true);
            icon(p);
            p.Pop();
            if (isClicked)
            {
                stage.Sound(SoundCue.Tap);
                stage.Haptic(HapticCue.Tick);
            }

            return isClicked;
        }

        public static void BackIcon(Painter p) => p.Begin().To(4f, -9f).To(-6f, 0f).To(4f, 9f).Stroke(Paint.Line, 5.5f);

        // ---------------------------------------------------------------- tente ve göstergeler

        /// <summary>Üst kenardaki çizgili tente. Her ekranın çatısıdır, göstergeler buna asılır.</summary>
        public static void Awning(Painter p, float bottom) => Prints.Draw(p, nameof(Awning), 0, bottom, 0f, scratch => PaintAwning(scratch, bottom));

        private static void PaintAwning(Painter p, float bottom)
        {
            const int Stripes = 9;
            const float Cell = Stage.Width / Stripes;
            for (int layer = 0; layer < 2; layer++)
            {
                for (int index = 0; index < Stripes; index++)
                {
                    float x = index * Cell, drop = layer == 0 ? 5f : 0f;
                    Ink color = layer == 0 ? Paint.Line : index % 2 == 0 ? Paint.Pomegranate : Paint.White;
                    p.RoundRect(x, -20f, Cell, bottom + 8f, 0f).Fill(color);
                    p.Ellipse(x + (Cell / 2f), bottom - 12f + drop, Cell / 2f, 14f).Fill(color);
                    if (layer == 1)
                    {
                        p.RoundRect(x, bottom - 20f, Cell, 7f, 0f).Fill(index % 2 == 0 ? Paint.PomegranateDark : Paint.PaperDark);
                    }
                }
            }
        }

        public static void Hud(Stage stage, Painter p, Season season)
        {
            float top = stage.AwningBottom;
            Cord(p, 58f, top);
            Purse(stage, p, stage.Purse.X, stage.Purse.Y);

            // Takvim: gün.
            Cord(p, 190f, top);
            p.RoundRect(163f, top + 4f, 54f, 40f, 6f).Solid(Paint.White, Paint.PaperDark, 5f, Paint.Line, OutlineWidth);
            p.RoundRect(163f, top + 4f, 54f, 14f, 4f).Fill(Paint.Pomegranate).Stroke(Paint.Line, OutlineWidth, -1f, true);
            Lettering.Talk.Draw(p, "GÜN", 190f, top + 15.5f, 12f, Paint.White, Align.Center);
            Lettering.Sign.Draw(p, season.Mode == GameMode.Season ? $"{season.Day}/{Season.DayCount}" : season.Mode == GameMode.Race ? "1/1" : $"{season.Day}", 190f, top + 37f, 18f, Paint.Line, Align.Center);

            if (season.HasRent)
            {
                int left = season.NextRentDay - season.Day;
                bool isUrgent = left == 0;
                Cord(p, 298f, top);
                p.Push().TurnAt(298f, top, isUrgent && !stage.ReducedMotion ? Maths.Sin(stage.Time * 5f) * 0.05f : 0.02f);
                p.Begin().To(248f, top + 12f).To(258f, top + 3f).To(348f, top + 3f).To(348f, top + 45f).To(258f, top + 45f).To(248f, top + 36f)
                    .Solid(isUrgent ? Paint.Pomegranate : Paint.Paper, isUrgent ? Paint.PomegranateDark : Paint.PaperDark, 5f, Paint.Line, OutlineWidth);
                Ink ink = isUrgent ? Paint.White : Paint.Line;
                Lettering.Talk.Draw(p, left == 0 ? "KİRA BUGÜN" : $"KİRA • {left} GÜN", 301f, top + 17f, 12f, ink, Align.Center);
                Lettering.Sign.Draw(p, $"{season.NextRent}", 301f, top + 38f, 20f, ink, Align.Center);
                p.Pop();
            }
        }

        private static void Cord(Painter p, float x, float top) => p.Begin().To(x, top - 12f).To(x, top + 8f).Stroke(Paint.Line, 3f);

        private static void Purse(Stage stage, Painter p, float x, float y)
        {
            float bump = stage.PurseBump * 0.14f;
            string money = $"{stage.ShownMoney}";
            float width = Math.Max(48f, Lettering.Sign.Measure(money, 22f) + 38f);
            p.RoundRect(x - 2f, y - 13f, width, 32f, 10f).Solid(Paint.TileDark, Paint.Line, 4f, Paint.Line, OutlineWidth);
            Lettering.Sign.Draw(p, money, x + 24f, y + 11f, 22f, Paint.TurmericLight);
            p.Push().Move(x, y + 2f).Scale(1f + bump, 1f - (bump * 0.5f));
            p.Begin().To(-9f, -12f).To(-22f, 6f).To(-17f, 21f).To(0f, 24f).To(17f, 21f).To(22f, 6f).To(9f, -12f).Blob().Solid(Paint.Wood, Paint.WoodDark, 7f, Paint.Line, OutlineWidth);
            p.Begin().To(-11f, -13f).To(-14f, -22f).To(-4f, -18f).To(4f, -23f).To(14f, -20f).To(11f, -13f).Blob().Fill(Paint.WoodLight).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.Begin().To(-11f, -11f).To(11f, -11f).Stroke(Paint.Turmeric, 5f);
            EffectPlayer.Coin(p, 0f, 7f, 9f, 1f);
            p.Pop();
        }

        // ---------------------------------------------------------------- tezgâh

        /// <summary>Tezgâh tahtası ve altındaki boyalı ön yüz.</summary>
        public static void Counter(Painter p, float y, float height) => Prints.Draw(p, nameof(Counter), 0, y, height, scratch => PaintCounter(scratch, y, height));

        private static void PaintCounter(Painter p, float y, float height)
        {
            p.RoundRect(0f, y + 20f, Stage.Width, height - y, 0f).Fill(Paint.Tile);
            for (int index = 0; index < 7; index++)
            {
                float x = 26f + (index * 52f);
                p.Begin().To(x, y + 24f).To(x, height).Stroke(Paint.TileDark, 3f);
            }

            p.RoundRect(0f, y + 20f, Stage.Width, 12f, 0f).Fill(Paint.TileDark);
            p.RoundRect(-10f, y, Stage.Width + 20f, 24f, 5f).Fill(Paint.Wood).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.RoundRect(-10f, y + 2f, Stage.Width + 20f, 7f, 3f).Fill(Paint.WoodLight);
            p.RoundRect(-10f, y + 17f, Stage.Width + 20f, 6f, 0f).Fill(Paint.WoodDark);
        }

        /// <summary>Nadirliğiyle boyanmış kasa. Boş göz çöküktür, dolu göz yükselir.</summary>
        public static void Crate(Painter p, Box box, Rarity rarity, float press)
        {
            p.Push().Move(box.X, box.Y);
            Prints.Draw(p, nameof(Crate), ((int)rarity * 16) + (int)(press * 8f), box.Width, box.Height, scratch => PaintCrate(scratch, new Box(0f, 0f, box.Width, box.Height), rarity, press));
            p.Pop();
        }

        private static void PaintCrate(Painter p, Box box, Rarity rarity, float press)
        {
            const float Radius = 13f, Drop = 6f;
            p.RoundRect(box.X, box.Y + Drop, box.Width, box.Height, Radius).Fill(Paint.Lip(rarity)).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.Push().Move(0f, press * Drop);
            p.RoundRect(box.X, box.Y, box.Width, box.Height, Radius).Fill(Paint.Face(rarity));
            p.RoundRect(box.X + 6f, box.Y + 5f, box.Width - 12f, 10f, 5f).Fill(Paint.Glint(rarity));
            p.RoundRect(box.X, box.Y, box.Width, box.Height, Radius).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.Pop();
        }

        /// <summary>Bugün aranan malın kırmızı mührü.</summary>
        public static void WantedBadge(Painter p, float x, float y, float radius, string text)
        {
            const int Teeth = 12;
            p.Begin();
            for (int index = 0; index < Teeth * 2; index++)
            {
                float angle = index * Maths.Tau / (Teeth * 2), r = radius * (index % 2 == 0 ? 1.12f : 0.94f);
                p.To(x + (Maths.Cos(angle) * r), y + (Maths.Sin(angle) * r));
            }

            p.Fill(Paint.Pomegranate).Stroke(Paint.Line, 3f, -1f, true);
            if (text.Length == 0)
            {
                Wares.Star(p, x, y, radius * 0.8f, Paint.TurmericLight);
                return;
            }

            Lettering.Talk.Draw(p, text, x, y + (radius * 0.24f), radius * 0.66f, Paint.White, Align.Center);
        }

        public static void EmptyCrate(Painter p, Box box)
        {
            p.RoundRect(box.X, box.Y + 4f, box.Width, box.Height, 13f).Fill(Paint.TileDark);
            p.RoundRect(box.X + 3f, box.Y + 9f, box.Width - 6f, box.Height - 8f, 11f).Fill(Ink.Mix(Paint.TileDark, Paint.Line, 0.35f));
        }

        public static void TeaGlass(Painter p, float x, float y, float size, bool isFull)
        {
            p.Push().Move(x, y);
            Prints.Draw(p, nameof(TeaGlass), isFull ? 1 : 0, size, 0f, scratch => PaintTeaGlass(scratch, size, isFull));
            p.Pop();
        }

        private static void PaintTeaGlass(Painter p, float size, bool isFull)
        {
            p.Push().Scale(size, size);
            p.Ellipse(0f, 0f, 15f, 4.5f).Fill(Paint.White).Stroke(Paint.Line, 2.8f, -1f, true);
            p.Begin().To(-10f, -29f).To(-7f, -18f).To(-10f, -8f).To(-6f, -2f).To(6f, -2f).To(10f, -8f).To(7f, -18f).To(10f, -29f).Blob();
            p.Fill(isFull ? Ink.Hex(0xD9481C) : Ink.Hex(0xE9F0F5));
            if (isFull)
            {
                p.Begin().To(-6f, -9f).To(-4f, -17f).To(-6f, -23f).Curve().Stroke(Ink.Hex(0xFF9A4D), 3f);
            }

            p.Begin().To(-10f, -29f).To(-7f, -18f).To(-10f, -8f).To(-6f, -2f).To(6f, -2f).To(10f, -8f).To(7f, -18f).To(10f, -29f).Blob().Stroke(Paint.Line, 2.8f, -1f, true);
            p.Ellipse(0f, -28f, 10f, 3f).Fill(isFull ? Ink.Hex(0xF27A3C) : Paint.White).Stroke(Paint.Line, 2.6f, -1f, true);
            p.Pop();
        }

        // ---------------------------------------------------------------- kâğıt ve söz

        public static void Panel(Painter p, Box box, float radius = 18f)
        {
            p.RoundRect(box.X, box.Y + 6f, box.Width, box.Height, radius).Fill(Paint.PaperDark).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.RoundRect(box.X, box.Y, box.Width, box.Height, radius).Fill(Paint.Paper).Stroke(Paint.Line, OutlineWidth, -1f, true);
        }

        public static void Bubble(Painter p, Box box, Point tip, float time, bool isShout = false)
        {
            p.Push().Move(box.X, box.Y);
            BubbleArtist.Draw(p, box.Width, box.Height, new Point(tip.X - box.X, tip.Y - box.Y), isShout ? BubbleStyle.Shout : BubbleStyle.Speech, CharacterDefinition.Get(CompanionId.Tombik), 0f, false, time);
            p.Pop();
        }

        /// <summary>Tezgâhın bizim tarafımızda duran Tombik ve sözü. Yol gösterme hep aynı yerden gelir.</summary>
        public static void Coach(Stage stage, Painter p, string text, float y, float height = 62f)
        {
            const float Left = 84f;
            tombik ??= CharacterArtist.Create(CompanionId.Tombik);
            tombikMotion ??= new CompanionAnimator(CharacterDefinition.Get(CompanionId.Tombik)) { ReducedMotion = stage.ReducedMotion };
            tombikMotion.NotifyActivity();
            tombikMotion.Update(stage.FrameSeconds);
            p.Push().Move(43f, y + height + 34f).Scale(0.42f, 0.42f);
            tombik.Draw(p, tombikMotion, false);
            p.Pop();
            var box = new Box(Left, y, Stage.Width - Left - 12f, height);
            Bubble(p, box, new Point(Left - 14f, y + (height * 0.55f)), stage.Time);
            float size = 15.5f, line = 17.5f;
            int lines = Lettering.Talk.Wrap(text, size, box.Width - 24f).Length;
            if (lines > 3)
            {
                size = 13.5f;
                line = 15f;
                lines = Lettering.Talk.Wrap(text, size, box.Width - 24f).Length;
            }

            Lettering.Talk.DrawBlock(p, text, box.X + 13f, box.CenterY + 5f - ((lines - 1) * line / 2f), size, box.Width - 24f, line, Paint.Line);
        }

        /// <summary>Defterden koparılmış not: tanınan müşterinin sırrı.</summary>
        public static void Note(Painter p, string text, float y, float height = 46f)
        {
            p.Push().TurnAt(180f, y + (height / 2f), -0.012f);
            p.RoundRect(16f, y + 4f, 328f, height, 4f).Fill(Paint.TileDark);
            p.RoundRect(16f, y, 328f, height, 4f).Fill(Paint.White);
            p.Begin().To(38f, y).To(38f, y + height).Stroke(Paint.PomegranateLight, 2f);
            for (float line = y + 16f; line < y + height - 4f; line += 15f)
            {
                p.Begin().To(18f, line).To(342f, line).Stroke(Ink.Hex(0xCBD8F2), 1.4f);
            }

            int lines = Lettering.Talk.Wrap(text, 15f, 288f).Length;
            Lettering.Talk.DrawBlock(p, text, 48f, y + (height / 2f) + 5f - ((lines - 1) * 8f), 15f, 288f, 16f, Paint.NavyDark);
            p.Pop();
        }

        /// <summary>Tabela: başlıklar düz yazı değil, asılı tahtadır.</summary>
        public static void Board(Painter p, string text, float x, float y, float size, float maxWidth = 300f)
        {
            size = Lettering.Sign.Fit(text, size, maxWidth - 40f);
            float width = Lettering.Sign.Measure(text, size) + 44f, height = size * 1.75f;
            p.RoundRect(x - (width / 2f), y - (height / 2f) + 6f, width, height, 12f).Fill(Paint.WoodDark).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.RoundRect(x - (width / 2f), y - (height / 2f), width, height, 12f).Fill(Paint.Wood).Stroke(Paint.Line, OutlineWidth, -1f, true);
            p.RoundRect(x - (width / 2f) + 7f, y - (height / 2f) + 4f, width - 14f, 6f, 3f).Fill(Paint.WoodLight);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Ellipse(x + (side * ((width / 2f) - 12f)), y, 3.4f, 3.4f).Fill(Paint.Turmeric).Stroke(Paint.Line, 2f, -1f, true);
            }

            Lettering.Sign.DrawBold(p, text, x, y + (size * 0.34f), size, Paint.White, Paint.Line);
        }

        /// <summary>Kabaran işaret eli: öğreticide dokunulacak yeri gösterir.</summary>
        public static void Hand(Stage stage, Painter p, float x, float y)
        {
            float tap = stage.ReducedMotion ? 0f : Math.Abs(Maths.Sin(stage.Time * 4f)) * 12f;
            float ring = stage.ReducedMotion ? 0.4f : (stage.Time * 1.3f) % 1f;
            p.Ellipse(x, y, 14f + (ring * 22f), 14f + (ring * 22f)).Stroke(Paint.White.Fade(1f - ring), 5f, -1f, true);
            p.Push().Move(x + 4f, y + 6f + tap).Turn(-0.35f);
            p.Begin().To(-7f, 4f).To(-6f, -2f).To(0f, -5f).To(6f, -2f).To(7f, 22f).To(20f, 24f).To(24f, 34f).To(20f, 56f).To(-6f, 56f).To(-20f, 34f).To(-16f, 27f).To(-7f, 34f).Blob()
                .Solid(Paint.White, Paint.PaperDark, 6f, Paint.Line, 4f);
            p.RoundRect(-9f, 54f, 32f, 14f, 4f).Solid(Paint.Pomegranate, Paint.PomegranateDark, 5f, Paint.Line, 4f);
            p.Pop();
        }

        /// <summary>İnip kalkan kepenk: sahne geçişi.</summary>
        public static void Shutter(Painter p, float height, float closed)
        {
            if (closed <= 0f)
            {
                return;
            }

            float bottom = height * closed;
            const float Slat = 34f;
            for (float y = bottom; y > -Slat; y -= Slat)
            {
                p.RoundRect(0f, y - Slat, Stage.Width, Slat, 0f).Fill(Paint.TileLight);
                p.RoundRect(0f, y - Slat, Stage.Width, 8f, 0f).Fill(Ink.Mix(Paint.TileLight, Paint.LeafLight, 0.35f));
                p.RoundRect(0f, y - 6f, Stage.Width, 6f, 0f).Fill(Paint.TileDark);
            }

            p.RoundRect(-10f, bottom - 14f, Stage.Width + 20f, 20f, 4f).Solid(Paint.Wood, Paint.WoodDark, 7f, Paint.Line, OutlineWidth);
            p.RoundRect(150f, bottom - 12f, 60f, 24f, 8f).Solid(Paint.Turmeric, Paint.TurmericDark, 6f, Paint.Line, OutlineWidth);
        }
    }
}
