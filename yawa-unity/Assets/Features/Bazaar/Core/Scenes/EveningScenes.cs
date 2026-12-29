using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Akşam: kasa açılır, kazanç sayılır, günün tek dersi söylenir, rakibin durumu görünür.</summary>
    internal sealed class DayEndScene : IScene
    {
        private const float CountSeconds = 1.1f;

        private readonly Stage stage;
        private readonly Season season;
        private readonly CharacterArtist fox = CharacterArtist.Create(CompanionId.Fiyaka);
        private readonly CompanionAnimator foxMotion;
        private readonly int earned;
        private readonly bool isAhead;
        private readonly string lesson;
        private readonly CustomerArtist? teacher;
        private readonly CompanionAnimator? teacherMotion;
        private float time;
        private int counted;

        public DayEndScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
            earned = season.EarnedToday;
            isAhead = earned >= season.RivalToday;
            foxMotion = new CompanionAnimator(CharacterDefinition.Get(CompanionId.Fiyaka)) { ReducedMotion = stage.ReducedMotion };
            foxMotion.Play(isAhead ? Reaction.Reject : Reaction.Greet);
            List<Sale> missed = season.SalesToday.Where(sale => sale.Missed > 0).OrderByDescending(sale => sale.Missed).ToList();
            if (missed.Count > 0)
            {
                Sale worst = missed[0];
                Temper temper = Temper.Get(worst.Kind);
                lesson = $"{temper.Name} {worst.Limit} verirdi, sen {worst.Price} aldın. {temper.Secret}";
                teacher = CustomerArtist.Create(worst.Kind);
                teacherMotion = new CompanionAnimator(CharacterDefinition.Extra(1f, 1f, Reaction.Shrug)) { ReducedMotion = stage.ReducedMotion };
            }
            else
            {
                lesson = season.SalesToday.Count == 0 ? "Bugün hiç satış olmadı. Yarın biraz daha aşağıda bırak." : "Bugün masada tek kuruş bırakmadın. Usta işi!";
            }

            foreach (TreasureId treasure in season.FoundToday)
            {
                if (season.Mode != GameMode.Race)
                {
                    stage.Profile.Album.Add(treasure);
                }
            }

            stage.Save();
        }

        public string BackKey => $"evening{stage.Height}";
        public float Heat => 0f;
        public bool Back() => false;

        public void DrawBack(Painter p) => DrawNight(p, stage.Height);

        /// <summary>Lamba ışığında akşam çarşısı: sıcak bordo, soğuk mor değil.</summary>
        public static void DrawNight(Painter p, float height)
        {
            p.RoundRect(0f, 0f, Stage.Width, height, 0f).FillFade(Ink.Hex(0x4A1626), Ink.Hex(0xA33A33), 0f, height);
            for (int index = 0; index < 6; index++)
            {
                float x = 30f + (index * 60f), y = 108f + (index % 2 * 30f);
                p.Begin().To(x, 40f).To(x, y).Stroke(Paint.Line, 2.4f);
                p.Glow(x, y + 8f, 46f, Paint.TurmericLight.Fade(0.6f));
                p.Ellipse(x, y + 8f, 9f, 11f).Fill(Paint.TurmericLight).Stroke(Paint.Line, 3f, -1f, true);
            }
        }

        public void Update(float seconds)
        {
            time += seconds;
            foxMotion.NotifyActivity();
            foxMotion.Update(seconds);
            teacherMotion?.Update(seconds);
            int now = (int)(earned * Maths.Smooth(time / CountSeconds));
            if (now / Math.Max(1, earned / 18) != counted / Math.Max(1, earned / 18))
            {
                stage.Sound(SoundCue.CoinTick, 0.9f + (time * 0.35f), 0.5f);
            }

            if (counted < earned && now >= earned)
            {
                stage.Sound(isAhead ? SoundCue.Fanfare : SoundCue.Seal, 1f, 0.8f);
                if (isAhead)
                {
                    stage.Juice.Confetti(new Point(180f, stage.HudBottom + 140f), 40);
                }
            }

            counted = now;
            stage.SettleMoney(season.Money, seconds);
        }

        public void Draw(Painter p)
        {
            float top = stage.HudBottom + 36f, center = top + 92f;
            Juice.Rays(p, 180f, center, 900f, Paint.Turmeric.Fade(0.16f), stage.ReducedMotion ? 0f : stage.Time * 0.15f);
            p.Glow(180f, center, 190f, Paint.Turmeric.Fade(0.6f));
            Kit.Board(p, "Günün kazancı", 180f, top, 25f);
            string number = $"{counted}";
            float pop = counted >= earned ? 1f + (0.16f * Math.Max(0f, 1f - ((time - CountSeconds) * 3f))) : 1f;
            p.Push().Move(180f, center + 24f).Scale(pop, pop);
            float size = Lettering.Sign.Fit(number, 92f, 230f), width = Lettering.Sign.Measure(number, size);
            Lettering.Sign.DrawBold(p, number, 24f, 8f, size, Paint.Turmeric, Paint.Line, Align.Center, 0.06f);
            EffectPlayer.Coin(p, -(width / 2f) - 14f, -20f, 27f, stage.ReducedMotion ? 1f : Maths.Cos(stage.Time * 2f));
            p.Pop();
            int perfect = season.SalesToday.Count(sale => sale.Result == HaggleResult.Perfect);
            Lettering.Talk.Draw(p, $"{season.SalesToday.Count} satış • {perfect} tam isabet", 180f, center + 62f, 18f, Paint.White, Align.Center);

            float y = center + 86f, room = stage.Bottom - 78f - y, rival = Math.Min(104f, room * 0.42f), note = Math.Min(108f, room * 0.46f);
            float gap = (room - rival - note) / 3f;
            DrawRival(p, new Box(16f, y + gap, 328f, rival));
            DrawLesson(p, new Box(16f, y + (gap * 2f) + rival, 328f, note));

            bool isRent = season.IsRentDue, isRace = season.Mode == GameMode.Race;
            string text = isRent ? $"KİRAYI ÖDE • {season.NextRent}" : isRace ? "SONUCU GÖR" : "DEVAM";
            if (time > 0.5f && Kit.Button(stage, p, "next", new Box(30f, stage.Bottom - 66f, 300f, 58f), text, Tone.Main, 27f))
            {
                Finish(isRent);
            }

            Kit.Awning(p, stage.AwningBottom);
            Kit.Hud(stage, p, season);
        }

        private void Finish(bool isRent)
        {
            season.FinishDay();
            if (isRent)
            {
                stage.Sound(SoundCue.Seal);
                stage.Haptic(HapticCue.Heavy);
            }

            stage.Go(season.Phase == SeasonPhase.ChooseCharm ? new CharmScene(stage, season)
                : season.Phase == SeasonPhase.ChooseStreet ? (IScene)new StreetScene(stage, season) : new ResultScene(stage, season));
        }

        /// <summary>Çevrimiçi sıralama yerine bir rakip: yarışmak isteyen izler, istemeyenin yoluna çıkmaz.</summary>
        private void DrawRival(Painter p, Box box)
        {
            Kit.Panel(p, box);
            float left = box.X + 84f, span = box.Width - 84f - 78f, most = Math.Max(1f, Math.Max(earned, season.RivalToday)), row = box.Height / 2f;
            Bar(p, left, box.Y + (row * 0.62f), span * counted / most, "Sen", earned, Paint.Leaf, box.Right - 12f);
            Bar(p, left, box.Y + (row * 1.5f), span * season.RivalToday / most * Maths.Smooth(time / CountSeconds), "Fiyaka", season.RivalToday, Paint.Tone(CompanionId.Fiyaka), box.Right - 12f);
            p.Push().Move(box.X + 42f, box.Bottom + 4f).Scale(0.4f, 0.4f);
            fox.Draw(p, foxMotion, false);
            p.Pop();
        }

        private static void Bar(Painter p, float x, float y, float width, string name, int value, Ink color, float right)
        {
            Lettering.Talk.Draw(p, name, x, y - 7f, 14f, Paint.Line);
            p.RoundRect(x, y - 3f, Math.Max(16f, width), 16f, 8f).Fill(color).Stroke(Paint.Line, 3f, -1f, true);
            Lettering.Sign.Draw(p, $"{value}", right, y + 10f, 19f, Paint.Line, Align.Right);
        }

        private void DrawLesson(Painter p, Box box)
        {
            float textLeft = box.X + 18f;
            p.Push().TurnAt(box.CenterX, box.CenterY, 0.008f);
            p.RoundRect(box.X, box.Y + 5f, box.Width, box.Height, 5f).Fill(Paint.PomegranateDark);
            p.RoundRect(box.X, box.Y, box.Width, box.Height, 5f).Fill(Paint.White).Stroke(Paint.Line, 3f, -1f, true);
            if (teacher != null && teacherMotion != null)
            {
                p.Push().Move(box.X + 44f, box.Bottom + 6f).Scale(0.32f, 0.32f);
                teacher.Draw(p, teacherMotion, false);
                p.Pop();
                textLeft += 76f;
            }

            Lettering.Sign.Draw(p, "Günün dersi", textLeft, box.Y + 26f, 18f, Paint.PomegranateDark);
            Lettering.Talk.DrawBlock(p, lesson, textLeft, box.Y + 46f, 15f, box.Right - textLeft - 12f, 17f, Paint.Line);
            p.Pop();
        }
    }

    /// <summary>Bohçacı: üç uğurdan biri. Yalnızca seçilenin açıklaması görünür, ekran kalabalıklaşmaz.</summary>
    internal sealed class CharmScene : IScene
    {
        private readonly Stage stage;
        private readonly Season season;
        private int chosen = -1;
        private float chosenTime;

        public CharmScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
        }

        public string BackKey => $"charm{stage.Height}";
        public float Heat => 0f;
        public bool Back() => false;

        public void DrawBack(Painter p)
        {
            float floor = stage.Height * 0.4f;
            Backdrop.Draw(p, StreetId.Antiques, stage.Height, floor);
            p.RoundRect(0f, floor, Stage.Width, stage.Height - floor, 0f).Fill(Ink.Hex(0x7A2A30));
            // Yere serili kilim.
            float bottom = stage.Bottom - 178f, top = floor - 18f;
            p.Begin().To(40f, top).To(320f, top).To(352f, bottom).To(8f, bottom).Solid(Paint.Pomegranate, Paint.PomegranateDark, 8f, Paint.Line, 4f);
            p.Begin().To(54f, top + 12f).To(306f, top + 12f).To(332f, bottom - 16f).To(28f, bottom - 16f).Fill(Paint.Navy).Stroke(Paint.Turmeric, 4f, -1f, true);
            for (int index = 0; index < 9; index++)
            {
                float x = 34f + (index * 36.5f);
                p.Begin().To(x, bottom + 1f).To(x, bottom + 14f).Stroke(Paint.Paper, 4f);
                p.Begin().To(x, bottom - 28f).To(x + 8f, bottom - 20f).To(x, bottom - 12f).To(x - 8f, bottom - 20f).Fill(Paint.Turmeric);
            }
        }

        public void Update(float seconds) => chosenTime += seconds;

        public void Draw(Painter p)
        {
            float floor = stage.Height * 0.4f, bottom = stage.Bottom - 178f;
            Kit.Board(p, "Bir uğur seç", 180f, stage.HudBottom + 34f, 28f);
            Lettering.Talk.DrawBold(p, "Sezon boyunca tezgâhında kalır", 180f, stage.HudBottom + 82f, 16.5f, Paint.White, Paint.Line);
            int count = season.CharmOffers.Count;
            for (int index = 0; index < count; index++)
            {
                Charm charm = Catalog.Get(season.CharmOffers[index]);
                bool isChosen = index == chosen;
                float x = 180f + ((index - ((count - 1) / 2f)) * 108f), y = Maths.Lerp(floor, bottom, 0.46f) + (index % 2 == 1 ? 14f : -10f);
                var box = new Box(x - 52f, y - 66f, 104f, 132f);
                if (stage.Touch.Add("charm" + index, box) && !isChosen)
                {
                    chosen = index;
                    chosenTime = 0f;
                    stage.Sound(SoundCue.Follow);
                    stage.Haptic(HapticCue.Tick);
                }

                float lift = isChosen ? 26f * Maths.OutBack(Math.Min(1f, chosenTime / 0.22f)) : 0f, grow = isChosen ? 1.22f : 1f;
                p.Ellipse(x, y + 42f, 44f, 13f).Fill(Paint.NavyDark);
                if (isChosen)
                {
                    Juice.Rays(p, x, y - lift, 86f, Paint.Glint(charm.Rarity).Fade(0.35f), stage.ReducedMotion ? 0f : stage.Time * 0.6f);
                }

                p.Glow(x, y - lift, 74f * grow, Paint.Glint(charm.Rarity).Fade(isChosen ? 1f : 0.55f));
                float sway = isChosen && !stage.ReducedMotion ? Maths.Sin(stage.Time * 3f) * 0.07f : 0f;
                Wares.Draw(p, charm.Id, x, y - lift, 96f * grow, sway);
                float nameSize = Lettering.Sign.Fit(charm.Name, 16f, 102f);
                Lettering.Sign.DrawBold(p, charm.Name, x, y + 66f, nameSize, Paint.White, Paint.Line);
            }

            if (chosen < 0)
            {
                Kit.Coach(stage, p, "Bohçacıdan bir tane alabilirsin. Dokun, ne işe yaradığına bak.", bottom + 46f, 66f);
            }
            else
            {
                DrawChosen(p, Catalog.Get(season.CharmOffers[chosen]), bottom);
            }

            Kit.Awning(p, stage.AwningBottom);
            Kit.Hud(stage, p, season);
        }

        private void DrawChosen(Painter p, Charm charm, float bottom)
        {
            var box = new Box(16f, bottom + 26f, 328f, 78f);
            Kit.Panel(p, box);
            string rarity = Paint.Name(charm.Rarity);
            float width = Lettering.Talk.Measure(rarity, 13f) + 18f;
            p.RoundRect(box.Right - width - 10f, box.Y + 9f, width, 20f, 10f).Fill(Paint.Lip(charm.Rarity));
            Lettering.Talk.Draw(p, rarity, box.Right - 19f, box.Y + 24f, 13f, Paint.White, Align.Right);
            Lettering.Sign.Draw(p, charm.Name, box.X + 16f, box.Y + 27f, 20f, Paint.Line);
            Lettering.Talk.DrawBlock(p, charm.Effect, box.X + 16f, box.Y + 48f, 16f, box.Width - 30f, 18f, Paint.Line);
            if (Kit.Button(stage, p, "take", new Box(60f, stage.Bottom - 62f, 240f, 54f), "BUNU AL", Tone.Main, 28f) && season.ChooseCharm(charm.Id))
            {
                stage.Sound(SoundCue.Perfect);
                stage.Haptic(HapticCue.Confirm);
                stage.Go(new StreetScene(stage, season));
            }
        }
    }

    /// <summary>Sezon sonu. Kaybeden neden kaybettiğini ve bir dahaki sefere ne deneyeceğini okur; albüm ve defter ondadır.</summary>
    internal sealed class ResultScene : IScene
    {
        private readonly Stage stage;
        private readonly Season season;
        private readonly bool isWon;
        private readonly bool isRecord;
        private readonly CharacterArtist host;
        private readonly CompanionAnimator hostMotion;
        private float time;

        public ResultScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
            isWon = season.Phase == SeasonPhase.Won;
            CompanionId id = isWon ? CompanionId.Tombik : CompanionId.Hesna;
            host = CharacterArtist.Create(id);
            hostMotion = new CompanionAnimator(CharacterDefinition.Get(id)) { ReducedMotion = stage.ReducedMotion };
            hostMotion.Play(isWon ? Reaction.SeasonEnd : Reaction.Shrug);
            Profile profile = stage.Profile;
            if (season.Mode == GameMode.Race)
            {
                isRecord = profile.RecordRace(stage.Today, season.EarnedToday);
            }
            else
            {
                isRecord = season.TotalEarned > profile.BestEarned;
                profile.BestEarned = Math.Max(profile.BestEarned, season.TotalEarned);
                profile.Unfinished = null;
                if (isWon)
                {
                    profile.SeasonNumber = season.Number + 1;
                }
            }

            stage.Save();
            stage.Sound(isWon ? SoundCue.Fanfare : SoundCue.BigLoss);
        }

        public string BackKey => $"result{isWon}{stage.Height}";
        public float Heat => 0f;

        public void DrawBack(Painter p)
        {
            if (isWon)
            {
                p.RoundRect(0f, 0f, Stage.Width, stage.Height, 0f).FillFade(Ink.Hex(0xF27A2A), Ink.Hex(0xFFD45E), 0f, stage.Height);
            }
            else
            {
                DayEndScene.DrawNight(p, stage.Height);
            }
        }

        public bool Back()
        {
            stage.Go(new TitleScene(stage));
            return true;
        }

        public void Update(float seconds)
        {
            time += seconds;
            hostMotion.NotifyActivity();
            hostMotion.Update(seconds);
            if (isWon && time < 2.4f && (int)(time * 2.2f) != (int)((time - seconds) * 2.2f))
            {
                stage.Juice.Confetti(new Point(60f + (Maths.Hash(4, (int)(time * 10f)) * 240f), stage.HudBottom + 60f), 26);
            }
        }

        public void Draw(Painter p)
        {
            float top = stage.AwningBottom + 46f, hostY = top + 268f;
            if (isWon)
            {
                Juice.Rays(p, 180f, hostY - 110f, 520f, Paint.White.Fade(0.35f), stage.ReducedMotion ? 0f : stage.Time * 0.2f);
            }

            bool isRace = season.Mode == GameMode.Race;
            string title = isRace ? (isRecord ? "YENİ REKOR!" : "YARIŞ BİTTİ") : isWon ? "SEZON SENİN!" : "TEZGÂH KAPANDI";
            float slam = Maths.OutBack(Math.Min(1f, time / 0.3f));
            p.Push().Move(180f, top + 18f).Scale(slam, slam).Turn(-0.04f);
            Lettering.Sign.DrawBold(p, title, 0f, 12f, Lettering.Sign.Fit(title, 46f, 320f), isWon ? Paint.White : Paint.PomegranateLight, Paint.Line, Align.Center, 0.09f);
            p.Pop();
            p.Push().Move(180f, hostY).Scale(0.72f, 0.72f);
            host.Draw(p, hostMotion);
            p.Pop();

            var box = new Box(18f, hostY + 26f, 324f, Math.Min(210f, stage.Bottom - 80f - hostY - 40f));
            Kit.Panel(p, box);
            if (isWon)
            {
                DrawScore(p, box, isRace);
            }
            else
            {
                DrawReasons(p, box);
            }

            string text = isRace ? "BİR DAHA YARIŞ" : isWon ? $"{season.Number + 1}. SEZON" : "TEKRAR DENE";
            if (Kit.Button(stage, p, "again", new Box(80f, stage.Bottom - 64f, 262f, 56f), text, Tone.Main, 27f))
            {
                stage.Go(new StreetScene(stage, isRace ? Season.CreateRace(TitleScene.RaceSeed(stage)) : TitleScene.CreateSeason(stage)));
            }

            if (Kit.Round(stage, p, "home", 44f, stage.Bottom - 36f, Kit.BackIcon))
            {
                Back();
            }

            Kit.Awning(p, stage.AwningBottom);
        }

        private void DrawScore(Painter p, Box box, bool isRace)
        {
            int mine = isRace ? season.EarnedToday : season.TotalEarned, rival = isRace ? season.RivalToday : season.RivalEarned;
            Lettering.Talk.Draw(p, isRace ? "Bugünkü kazancın" : "Yedi günde kazandığın", box.CenterX, box.Y + 26f, 16f, Paint.Soft, Align.Center);
            Lettering.Sign.DrawBold(p, $"{(int)(mine * Maths.Smooth(time / 1.2f))}", box.CenterX, box.Y + 78f, 54f, Paint.Turmeric, Paint.Line);
            string versus = mine >= rival ? $"Fiyaka {rival} kazandı. Onu geçtin!" : $"Fiyaka {rival} kazandı. Bu kez o önde.";
            Lettering.Talk.Draw(p, versus, box.CenterX, box.Y + 108f, 17f, mine >= rival ? Paint.LeafDark : Paint.PomegranateDark, Align.Center);
            string note = isRace ? $"Bugünün rekoru {stage.Profile.GetRaceBest(stage.Today)}. Çarşı herkese aynı açılıyor."
                : isRecord ? "Kendi rekorunu kırdın. Sıradaki sezonda kira artıyor." : $"Rekorun {stage.Profile.BestEarned}. Sıradaki sezonda kira artıyor.";
            Lettering.Talk.DrawBlock(p, note, box.CenterX, box.Y + 134f, 15f, box.Width - 36f, 17f, Paint.Line, Align.Center);
        }

        private void DrawReasons(Painter p, Box box)
        {
            int missing = season.NextRent - season.Money, missed = season.SalesToday.Sum(sale => sale.Missed), low = season.SalesToday.Count(sale => sale.Result == HaggleResult.Cheap);
            Lettering.Sign.Draw(p, $"Kiraya {missing} kaldı", box.CenterX, box.Y + 32f, 24f, Paint.PomegranateDark, Align.Center);
            string why = missed >= missing
                ? $"Bugün müşteriler {missed} daha verirdi. Yani kira cebindeydi!"
                : season.Stall.Count > 1 ? $"{season.Stall.Count} mal tezgâhta kaldı, para malda bağlı kaldı."
                : $"Bugün {season.SalesToday.Count} satışta masada {missed} bıraktın.";
            string next = missed >= missing || low > 0 ? "Bir dahaki sefere bir nefes daha basılı tut."
                : season.Street == StreetId.Neighbourhood ? "Bir dahaki sefere kira günü Liman'ı dene."
                : "Bir dahaki sefere kira gününden önce az mal al.";
            float line = box.Y + 58f;
            line += Lettering.Talk.DrawBlock(p, why, box.X + 20f, line, 16.5f, box.Width - 40f, 19f, Paint.Line) * 19f;
            line += 6f;
            line += Lettering.Talk.DrawBlock(p, next, box.X + 20f, line, 16.5f, box.Width - 40f, 19f, Paint.LeafDark) * 19f;
            int album = stage.Profile.Album.Count, known = Temper.Everyone.Count(temper => stage.Profile.Knows(temper.Kind));
            Lettering.Talk.Draw(p, $"Sende kalıyor: {album} hazine, {known} müşteri sırrı", box.CenterX, Math.Min(box.Bottom - 14f, line + 14f), 14.5f, Paint.Soft, Align.Center);
        }
    }
}
