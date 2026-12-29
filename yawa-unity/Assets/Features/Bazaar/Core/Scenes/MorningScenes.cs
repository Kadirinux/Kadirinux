using System;
using System.Linq;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Sabah: üç yönlü tabela. Kazanç ile tehlike aynı tabelada yan yana yazar ki seçim gerçek bir seçim olsun.</summary>
    internal sealed class StreetScene : IScene
    {
        private readonly Stage stage;
        private readonly Season season;
        private readonly CharacterArtist gull = CharacterArtist.Create(CompanionId.Telas);
        private readonly CompanionAnimator gullMotion;

        public StreetScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
            stage.SnapMoney(season.Money);
            gullMotion = new CompanionAnimator(CharacterDefinition.Get(CompanionId.Telas)) { ReducedMotion = stage.ReducedMotion };
            gullMotion.Play(Reaction.Appear);
            gullMotion.SnapToClip();
            if (season.Mode == GameMode.Season)
            {
                stage.Profile.Unfinished = season.CreateSave();
                stage.Save();
            }
        }

        internal Season Season => season;
        public string BackKey => $"street{stage.Height}{stage.SafeTop}";
        public float Heat => 0f;

        public void DrawBack(Painter p)
        {
            Backdrop.Draw(p, StreetId.Neighbourhood, stage.Height, stage.Height * 0.62f);
            // Parke taşlı meydan.
            float floor = stage.Height * 0.62f;
            p.RoundRect(0f, floor, Stage.Width, stage.Height - floor, 0f).Fill(Ink.Hex(0xC98B62));
            for (int row = 0; row < 9; row++)
            {
                for (int column = -1; column < 8; column++)
                {
                    float x = (column * 52f) + (row % 2 * 26f), y = floor + 6f + (row * 34f);
                    p.RoundRect(x, y, 48f, 29f, 10f).Fill(Ink.Hex((row + column) % 3 == 0 ? 0xDDA277u : 0xD4976Bu));
                }
            }
        }

        public void Update(float seconds)
        {
            gullMotion.NotifyActivity();
            gullMotion.Update(seconds);
            stage.SettleMoney(season.Money, seconds);
        }

        public bool Back()
        {
            stage.Go(new TitleScene(stage));
            return true;
        }

        public void Draw(Painter p)
        {
            bool isLesson = !stage.Profile.HasSeenTutorial && season.Mode == GameMode.Season;
            float top = stage.HudBottom + 34f, news = stage.Bottom - 92f, room = news - top - 24f, gap = Math.Min(128f, room / 3f), height = gap - 18f;
            p.RoundRect(168f, top - 22f, 24f, news - top + 50f, 6f).Solid(Paint.Wood, Paint.WoodDark, 9f, Paint.Line, 4f);
            p.Ellipse(180f, top - 24f, 17f, 15f).Solid(Paint.Turmeric, Paint.TurmericDark, 6f, Paint.Line, 4f);
            for (int index = 0; index < Catalog.AllStreets.Count; index++)
            {
                DrawSign(p, Catalog.AllStreets[index], new Box(18f, top + (index * gap), 324f, height), index);
            }

            if (isLesson)
            {
                Kit.Coach(stage, p, "Ben Tombik! Yedi günde esnaf olacaksın. Tezgâhı kuracağın yere dokun.", news + 12f, 68f);
                Kit.Hand(stage, p, 286f, top + (height * 0.6f));
            }
            else
            {
                DrawNews(p, news);
            }

            Kit.Awning(p, stage.AwningBottom);
            Kit.Hud(stage, p, season);
        }

        private void DrawSign(Painter p, Street street, Box box, int index)
        {
            string id = "street" + index;
            bool isOpen = season.IsOpen(street.Id);
            if (isOpen && stage.Touch.Add(id, box))
            {
                stage.Sound(SoundCue.Stamp);
                stage.Haptic(HapticCue.Confirm);
                season.ChooseStreet(street.Id);
                stage.Go(new StockScene(stage, season));
            }

            (Ink face, Ink lip) = street.Id switch
            {
                StreetId.Neighbourhood => (Paint.Leaf, Paint.LeafDark),
                StreetId.Harbour => (Paint.Navy, Paint.NavyDark),
                _ => (Paint.Pomegranate, Paint.PomegranateDark),
            };
            if (!isOpen)
            {
                (face, lip) = (Ink.Hex(0x9C8A86), Ink.Hex(0x6B5A5C));
            }

            float press = stage.Touch.GetPress(id) * Kit.Lip, side = index % 2 == 0 ? 1f : -1f;
            p.Push().TurnAt(180f, box.CenterY, side * 0.016f);
            for (int layer = 0; layer < 2; layer++)
            {
                float y = box.Y + (layer == 0 ? Kit.Lip : press), tip = 26f;
                if (side > 0f)
                {
                    p.Begin().To(box.X, y).To(box.Right - tip, y).To(box.Right, y + (box.Height / 2f)).To(box.Right - tip, y + box.Height).To(box.X, y + box.Height);
                }
                else
                {
                    p.Begin().To(box.X + tip, y).To(box.Right, y).To(box.Right, y + box.Height).To(box.X + tip, y + box.Height).To(box.X, y + (box.Height / 2f));
                }

                p.Fill(layer == 0 ? lip : face).Stroke(Paint.Line, 4f, -1f, true);
            }

            p.Push().Move(0f, press);
            float left = box.X + (side > 0f ? 16f : 34f), icon = Math.Min(84f, box.Height - 14f);
            p.Ellipse(left + (icon / 2f), box.CenterY, icon / 2f, icon / 2f).Fill(isOpen ? Paint.Paper : Ink.Hex(0xC9BBB4)).Stroke(Paint.Line, 3.4f, -1f, true);
            DrawIcon(p, street.Id, left + (icon / 2f), box.CenterY, icon * 0.72f, isOpen);
            float x = left + icon + 14f;
            Lettering.Sign.DrawBold(p, street.Name, x, box.CenterY - 12f, 28f, Paint.White, Paint.Line, Align.Left);
            if (isOpen)
            {
                Mark(p, x + 8f, box.CenterY + 9f, true);
                Lettering.Talk.Draw(p, street.Promise, x + 22f, box.CenterY + 14f, 15.5f, Paint.White);
                Mark(p, x + 8f, box.CenterY + 29f, false);
                Lettering.Talk.Draw(p, street.Risk, x + 22f, box.CenterY + 34f, 15.5f, Paint.White);
            }
            else
            {
                Lettering.Talk.Draw(p, $"{street.FirstDay}. gün açılır", x, box.CenterY + 18f, 16f, Paint.White);
            }

            p.Pop();
            p.Pop();
        }

        private static void Mark(Painter p, float x, float y, bool isGood)
        {
            p.Ellipse(x, y, 8f, 8f).Fill(isGood ? Paint.LeafLight : Paint.Turmeric).Stroke(Paint.Line, 2.4f, -1f, true);
            if (isGood)
            {
                p.Begin().To(x - 4f, y).To(x - 1f, y + 3.4f).To(x + 4f, y - 3f).Stroke(Paint.Line, 2.6f);
            }
            else
            {
                p.Begin().To(x, y - 4f).To(x, y + 1f).Stroke(Paint.Line, 2.6f);
                p.Ellipse(x, y + 4.2f, 1.4f, 1.4f).Fill(Paint.Line);
            }
        }

        private static void DrawIcon(Painter p, StreetId street, float x, float y, float size, bool isOpen)
        {
            if (!isOpen)
            {
                p.Push().Move(x, y).Scale(size / 60f, size / 60f);
                p.Begin().To(-13f, 0f).To(-13f, -16f).To(0f, -26f).To(13f, -16f).To(13f, 0f).Curve().Stroke(Paint.Line, 9f);
                p.RoundRect(-22f, -4f, 44f, 34f, 7f).Solid(Paint.Turmeric, Paint.TurmericDark, 8f, Paint.Line, 4f);
                p.Ellipse(0f, 9f, 5f, 5f).Fill(Paint.Line);
                p.Begin().To(0f, 10f).To(0f, 20f).Stroke(Paint.Line, 5f);
                p.Pop();
                return;
            }

            switch (street)
            {
                case StreetId.Neighbourhood:
                    Kit.TeaGlass(p, x - (size * 0.2f), y + (size * 0.42f), size / 40f, true);
                    Kit.TeaGlass(p, x + (size * 0.28f), y + (size * 0.36f), size / 54f, true);
                    break;
                case StreetId.Harbour:
                    p.Push().Move(x, y).Scale(size / 60f, size / 60f);
                    p.Ellipse(0f, -20f, 7f, 7f).Stroke(Paint.NavyDark, 6f, -1f, true);
                    p.Begin().To(0f, -13f).To(0f, 26f).Stroke(Paint.NavyDark, 8f);
                    p.Begin().To(-13f, -4f).To(13f, -4f).Stroke(Paint.NavyDark, 7f);
                    p.Begin().To(-25f, 6f).To(-18f, 22f).To(0f, 28f).To(18f, 22f).To(25f, 6f).Curve().Stroke(Paint.NavyDark, 8f);
                    p.Pop();
                    break;
                default:
                    Wares.Draw(p, TreasureId.MagicLamp, x, y, size * 1.1f);
                    break;
            }
        }

        /// <summary>Martının haberi: bugün ne aranıyor, yarın ne aranacağı söyleniyor.</summary>
        private void DrawNews(Painter p, float y)
        {
            p.Push().Move(48f, y + 104f).Scale(0.4f, 0.4f);
            gull.Draw(p, gullMotion, false);
            p.Pop();
            var box = new Box(94f, y + 6f, 254f, 82f);
            Kit.Bubble(p, box, new Point(80f, y + 46f), stage.Time);
            DrawNewsItem(p, new Box(box.X + 6f, box.Y, 122f, box.Height), "BUGÜN ARANAN", season.Wanted, "değeri +%35", Paint.LeafDark);
            p.Begin().To(box.X + 130f, box.Y + 14f).To(box.X + 130f, box.Bottom - 12f).Stroke(Paint.PaperDark, 3f);
            bool isSure = season.Has(CharmId.Newspaper);
            DrawNewsItem(p, new Box(box.X + 132f, box.Y, 118f, box.Height), "YARIN DİYORLAR", season.Rumour, isSure ? "kesin haber" : "belki…", Paint.Soft);
        }

        private static void DrawNewsItem(Painter p, Box box, string title, GoodId good, string note, Ink noteColor)
        {
            Lettering.Talk.Draw(p, title, box.CenterX, box.Y + 20f, 12.5f, Paint.PomegranateDark, Align.Center);
            Wares.Draw(p, good, box.X + 26f, box.Y + 48f, 42f);
            string name = Catalog.Get(good).Name;
            Lettering.Talk.Draw(p, name, box.X + 52f, box.Y + 47f, Lettering.Talk.Fit(name, 15.5f, box.Width - 54f), Paint.Line);
            Lettering.Talk.Draw(p, note, box.X + 52f, box.Y + 64f, Lettering.Talk.Fit(note, 13f, box.Width - 54f), noteColor);
        }
    }

    /// <summary>Toptancı: az ve büyük üç seçenek, altında dolan tezgâh.</summary>
    internal sealed class StockScene : IScene
    {
        private const int LessonGoods = 3;

        private readonly Stage stage;
        private readonly Season season;
        private float popTime = 1f;
        private int popSlot = -1;

        public StockScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
        }

        internal Season Season => season;
        public string BackKey => $"stock{season.Street}{stage.Height}";
        public float Heat => 0f;

        public void DrawBack(Painter p) => Backdrop.Draw(p, season.Street, stage.Height, stage.Height * 0.5f);

        public void Update(float seconds)
        {
            popTime += seconds;
            stage.SettleMoney(season.Money, seconds);
        }

        public bool Back() => false;

        public void Draw(Painter p)
        {
            bool isLesson = !stage.Profile.HasSeenTutorial && season.Mode == GameMode.Season;
            float top = stage.HudBottom + 34f, offerY = top + 32f, buttonY = stage.Bottom - 72f, room = buttonY - offerY;
            float offerHeight = Math.Min(196f, room * 0.37f), stripY = offerY + offerHeight + 24f, slotsY = stripY + 74f;
            Kit.Counter(p, offerY + offerHeight - 8f, stage.Height);
            Kit.Board(p, "Toptancı geldi", 180f, top, 25f);
            for (int index = 0; index < season.Supply.Count; index++)
            {
                DrawOffer(p, index, new Box(12f + (index * 114f), offerY, 108f, offerHeight), slotsY, buttonY);
            }

            bool isReady = season.Stall.Count > 0;
            Kit.Coach(stage, p, GetAdvice(isLesson), stripY);
            for (int slot = 0; slot < season.SlotCount; slot++)
            {
                DrawSlot(p, slot, SlotBox(slot, slotsY, buttonY));
            }

            bool isTaught = !isLesson || season.Stall.Count >= LessonGoods;
            if (isReady && isTaught)
            {
                if (Kit.Button(stage, p, "open", new Box(40f, buttonY + 8f, 280f, 58f), "TEZGÂHI AÇ", Tone.Main, 30f) && season.OpenStall())
                {
                    stage.Sound(SoundCue.Seal, 1f, 0.8f);
                    stage.Go(new SellScene(stage, season));
                }

                if (isLesson)
                {
                    Kit.Hand(stage, p, 270f, buttonY + 34f);
                }
            }
            else if (isLesson)
            {
                Kit.Hand(stage, p, 12f + (1 * 114f) + 70f, offerY + (offerHeight * 0.55f));
            }

            Kit.Awning(p, stage.AwningBottom);
            Kit.Hud(stage, p, season);
        }

        private string GetAdvice(bool isLesson)
        {
            if (isLesson)
            {
                return season.Stall.Count >= LessonGoods ? "Yeter! Para da kalsın. Tezgâhı aç, müşteri bekliyor." : "Yıldızlı mal bugün aranıyor, daha pahalıya gider. Üç elma al.";
            }

            if (season.IsOnCredit && season.Stall.Count <= 3)
            {
                return "Kesen boş kalmış. Üç ekmek benden, borç yok. Haydi toparlan!";
            }

            if (season.Stall.Count == season.SlotCount)
            {
                return "Tezgâh doldu. Yanlış aldığına dokunursan geri veririm.";
            }

            return season.Supply.Any(offer => offer.Good == season.Wanted)
                ? $"{Catalog.Get(season.Wanted).Name} bugün aranıyor. Ama herkes onu istemez, tezgâhı karıştır."
                : "Aranan mal bugün toptancıda yok. Elindekine iyi bak.";
        }

        private Box SlotBox(int slot, float top, float bottom)
        {
            int columns = season.SlotCount / 2;
            const float Gap = 12f;
            float width = (Stage.Width - 24f - (Gap * (columns - 1))) / columns, height = Math.Min(112f, (bottom - top - Gap - 10f) / 2f);
            return new Box(12f + (slot % columns * (width + Gap)), top + (slot / columns * (height + Gap)), width, height);
        }

        private void DrawOffer(Painter p, int index, Box box, float slotsY, float buttonY)
        {
            SupplyOffer offer = season.Supply[index];
            Good good = Catalog.Get(offer.Good);
            string id = "offer" + index;
            bool canBuy = season.CanBuy(index);
            if (stage.Touch.Add(id, box))
            {
                if (season.Buy(index))
                {
                    popSlot = season.Stall.Count - 1;
                    popTime = -0.26f;
                    stage.Sound(SoundCue.Goods, 1f + (popSlot * 0.06f), 1f);
                    stage.Haptic(HapticCue.Tick);
                    stage.Juice.Fly(box.ToCenter(), SlotBox(popSlot, slotsY, buttonY).ToCenter(), 0.28f, 58f, (painter, x, y, size) => Wares.Draw(painter, good.Id, x, y, size));
                    stage.Juice.Fly(stage.Purse, box.ToCenter(), 0.25f, 10f, (painter, x, y, size) => EffectPlayer.Coin(painter, x, y, size, 1f));
                }
                else
                {
                    stage.Sound(SoundCue.Reject, 1f, 0.7f);
                    stage.Haptic(HapticCue.Reject);
                }
            }

            float press = canBuy ? stage.Touch.GetPress(id) : 0f;
            Kit.Crate(p, box, good.Rarity, press);
            p.Push().Move(0f, press * 6f);
            float size = Math.Min(80f, box.Height - 82f);
            p.Glow(box.CenterX, box.Y + 14f + (size / 2f), size * 0.72f, Paint.Glint(good.Rarity));
            Wares.Draw(p, good.Id, box.CenterX, box.Y + 16f + (size / 2f), size);
            Ink ink = good.Rarity == Rarity.Common || good.Rarity == Rarity.Legendary ? Paint.Line : Paint.White;
            Lettering.Talk.Draw(p, good.Name, box.CenterX, box.Bottom - 48f, Lettering.Talk.Fit(good.Name, 17f, box.Width - 10f), ink, Align.Center);
            bool isPoor = offer.Left > 0 && offer.Price > season.Money;
            p.RoundRect(box.X + 9f, box.Bottom - 40f, box.Width - 18f, 31f, 9f).Fill(offer.Left == 0 ? Paint.Lip(good.Rarity) : Paint.White).Stroke(Paint.Line, 3f, -1f, true);
            if (offer.Left == 0)
            {
                Lettering.Talk.Draw(p, "bitti", box.CenterX, box.Bottom - 19f, 16f, Paint.White, Align.Center);
            }
            else
            {
                EffectPlayer.Coin(p, box.X + 26f, box.Bottom - 24.5f, 9f, 1f);
                Lettering.Sign.Draw(p, $"{offer.Price}", box.X + 41f, box.Bottom - 17f, 22f, isPoor ? Paint.Pomegranate : Paint.Line);
                p.RoundRect(box.X + 3f, box.Y - 7f, 32f, 23f, 9f).Fill(Paint.Line);
                Lettering.Talk.Draw(p, $"×{offer.Left}", box.X + 19f, box.Y + 10f, 15f, Paint.White, Align.Center);
            }

            if (good.Id == season.Wanted)
            {
                float beat = stage.ReducedMotion ? 1f : 1f + (Maths.Sin(stage.Time * 5f) * 0.05f);
                p.Push().Move(box.Right - 16f, box.Y + 8f).Scale(beat, beat).Turn(0.1f);
                Kit.WantedBadge(p, 0f, 0f, 23f, "+%35");
                p.Pop();
            }

            p.Pop();
        }

        private void DrawSlot(Painter p, int slot, Box box)
        {
            if (slot >= season.Stall.Count)
            {
                Kit.EmptyCrate(p, box);
                return;
            }

            Good good = Catalog.Get(season.Stall[slot].Good);
            string id = "own" + slot;
            if (stage.Touch.Add(id, box))
            {
                bool isReturned = season.ReturnGood(slot);
                stage.Sound(isReturned ? SoundCue.Paper : SoundCue.Reject, 1f, 0.8f);
                if (isReturned)
                {
                    return;
                }
            }

            if (slot == popSlot && popTime < 0f)
            {
                Kit.EmptyCrate(p, box);
                return;
            }

            float pop = slot == popSlot ? Maths.OutBack(Math.Min(1f, 0.4f + (popTime * 4f))) : 1f;
            p.Push().Move(box.CenterX, box.CenterY).Scale(pop, pop).Move(-box.CenterX, -box.CenterY);
            SellScene.DrawGood(p, box, good, stage.Touch.GetPress(id), false, good.Id == season.Wanted);
            p.Pop();
        }
    }
}
