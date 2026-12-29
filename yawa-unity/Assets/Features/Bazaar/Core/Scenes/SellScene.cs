using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Oyunun kalbi. Müşteri isteğini söyler, oyuncu malı koyar, basılı tutup fiyatı yükseltirken yüzü okur, bırakır.
    /// </summary>
    internal sealed class SellScene : IScene
    {
        private enum Step { Arriving, Choosing, Haggling, Settled, Thief, ThiefGone, Closing }

        internal const string HoldId = "hold";
        private const float SettledSeconds = 2.3f;
        private const float SkipAfter = 0.7f;
        private const float ThiefSeconds = 2.6f;
        private const int ThiefTaps = 3;
        private const float LessonStop = 0.94f;
        private const float BellTension = 0.75f;
        private const float CustomerX = 214f;
        private const float CustomerScale = 1.2f;

        private readonly Stage stage;
        private readonly Season season;
        private readonly List<Actor> leaving = new List<Actor>();
        private readonly Dictionary<Customer, Actor> waiting = new Dictionary<Customer, Actor>();
        private Actor? actor;
        private Step step;
        private float stepTime;
        private Sale sale;
        private bool wasBuying;
        private int lastPrice;
        private float tagAngle;
        private float tagSpeed;
        private float tagPop;
        private float panel;
        private float hurry;
        private float holdTime;
        private bool hasRung;
        private string line = string.Empty;
        private float lineLeft;
        private int teaShown;
        private int thiefHits;
        private bool isThiefCaught;
        private TreasureId? prize;
        private int variant;
        private bool isShort;
        private Point? hand;

        public SellScene(Stage stage, Season season)
        {
            this.stage = stage;
            this.season = season;
            stage.SnapMoney(season.Money);
            Welcome();
        }

        public string BackKey => $"sell{season.Street}{stage.Height}{stage.SafeTop}";
        public float Heat => step == Step.Haggling ? Math.Min(1f, holdTime / 2.2f) : 0f;

        internal Season Season => season;
        internal bool IsBusy => step != Step.Choosing && step != Step.Haggling && step != Step.Thief;
        internal bool IsLesson => !stage.Profile.HasSeenTutorial && season.Mode == GameMode.Season && season.Day == 1 && season.SalesToday.Count == 0;

        public void DrawBack(Painter p)
        {
            Backdrop.Draw(p, season.Street, stage.Height, stage.Counter + 10f);
        }

        public bool Back()
        {
            if (step != Step.Haggling || season.Current?.IsSeller == true)
            {
                return false;
            }

            TakeBack();
            return true;
        }

        // ---------------------------------------------------------------- akış

        private void Enter(Step next)
        {
            step = next;
            stepTime = 0f;
        }

        /// <summary>Kuralların sıradaki durumunu sahneye alır: yeni müşteri, hırsız ya da gün sonu.</summary>
        private void Welcome()
        {
            isShort = false;
            if (season.Phase != SeasonPhase.Selling)
            {
                actor = null;
                Enter(Step.Closing);
                return;
            }

            if (season.IsThiefHere)
            {
                actor = new Actor(CustomerKind.Dog, true, stage.ReducedMotion);
                thiefHits = 0;
                Enter(Step.Thief);
                stage.Sound(SoundCue.Paper, 0.8f, 1f);
                return;
            }

            Customer customer = season.Current!;
            stage.Profile.Meet(customer.Kind);
            waiting.Remove(customer);
            actor = new Actor(customer.Kind, false, stage.ReducedMotion);
            teaShown = customer.Tea;
            hurry = season.Mode == GameMode.Calm ? 0f : customer.Temper.HurrySeconds;
            variant++;
            Enter(Step.Arriving);
            stage.Sound(SoundCue.DoorBell, 1.15f, 0.45f);
        }

        private void Say(string text, float seconds)
        {
            line = text;
            lineLeft = seconds;
            actor?.Say(text);
        }

        public void Update(float seconds)
        {
            stepTime += seconds;
            lineLeft -= seconds;
            tagPop = Math.Max(0f, tagPop - (seconds * 7f));
            tagSpeed += ((-tagAngle * 90f) - (tagSpeed * 5f)) * seconds;
            tagSpeed = Maths.Clamp(tagSpeed, -1.2f, 1.2f);
            tagAngle += tagSpeed * seconds;
            float target = step == Step.Haggling ? 1f : 0f;
            panel = Maths.Lerp(panel, target, Math.Min(1f, seconds * 13f));
            foreach (Actor left in leaving)
            {
                left.Update(seconds);
            }

            leaving.RemoveAll(left => left.IsGone);
            foreach (Actor next in waiting.Values)
            {
                next.Update(seconds);
            }

            switch (step)
            {
                case Step.Arriving when actor!.IsSettled:
                    BeginTalk();
                    break;
                case Step.Choosing:
                    RunHurry(seconds);
                    break;
                case Step.Haggling:
                    UpdateHaggle(seconds);
                    RunHurry(seconds);
                    break;
                case Step.Settled when stepTime > SettledSeconds || (stepTime > SkipAfter && stage.Touch.IsTapped):
                    actor!.Leave(sale.Result != HaggleResult.WalkedAway);
                    leaving.Add(actor);
                    prize = null;
                    season.CallNext();
                    Welcome();
                    break;
                case Step.Thief when stepTime > ThiefSeconds:
                    EndThief(false);
                    break;
                case Step.ThiefGone when stepTime > 1f:
                    season.ResolveThief(isThiefCaught);
                    Welcome();
                    break;
                case Step.Closing when stepTime > 0.5f:
                    stage.Profile.HasSeenTutorial = true;
                    stage.Go(new DayEndScene(stage, season));
                    stepTime = -100f;
                    break;
            }

            if (step != Step.Settled && step != Step.Closing)
            {
                stage.SettleMoney(season.Money, seconds);
            }

            actor?.Update(seconds);
        }

        private void BeginTalk()
        {
            Customer customer = season.Current!;
            Say(Words.Wish(customer.Kind, customer.Wish, variant), 60f);
            if (customer.IsSeller)
            {
                actor!.Play(Reaction.Offer);
                season.AskForTreasure();
                StartHaggle();
                return;
            }

            Enter(Step.Choosing);
        }

        private void RunHurry(float seconds)
        {
            if (hurry <= 0f)
            {
                return;
            }

            hurry -= seconds;
            if (hurry > 0f)
            {
                return;
            }

            Say(Words.Goodbye(actor!.Kind), 2f);
            stage.Sound(SoundCue.Reject);
            stage.Juice.Shout("GEÇ KALDIN!", new Point(180f, stage.Counter - 120f), 40f, Paint.PomegranateLight);
            actor.Leave(false);
            leaving.Add(actor);
            season.CallNext();
            Welcome();
        }

        // ---------------------------------------------------------------- pazarlık

        private void StartHaggle()
        {
            lastPrice = season.Haggle!.Price;
            if (season.Current?.IsSeller != true)
            {
                lineLeft = 0f;
            }

            holdTime = 0f;
            hasRung = false;
            tagSpeed = 3f;
            Enter(Step.Haggling);
            stage.Sound(SoundCue.Goods);
        }

        private void TakeBack()
        {
            season.TakeBack();
            actor!.Tell = default;
            Say(Words.Wish(actor.Kind, season.Current!.Wish, variant), 60f);
            Enter(Step.Choosing);
            stage.Sound(SoundCue.Goods, 0.85f, 0.8f);
        }

        private void UpdateHaggle(float seconds)
        {
            Haggle haggle = season.Haggle!;
            bool isHeld = stage.Touch.IsHeld(HoldId);
            if (isHeld)
            {
                holdTime += seconds;
                // İlk derste fiyat tam sınırda durur: oyuncu doğru anı güvenle bir kez yaşar.
                if (!IsLesson || haggle.Tension < LessonStop)
                {
                    haggle.Hold(seconds);
                }
            }

            actor!.Tell = actor.Kind == CustomerKind.Crow && !season.Current!.IsSeller ? default : season.Current!.Temper.Read(haggle.Tension);
            actor.LookAt(-0.5f, 0.1f);
            if (haggle.Price != lastPrice)
            {
                lastPrice = haggle.Price;
                tagPop = 1f;
                tagSpeed += haggle.IsBuying ? -0.5f : 0.5f;
                stage.Sound(SoundCue.CoinTick, Math.Min(2f, 0.8f + (holdTime * 0.28f)), 0.5f);
            }

            if (season.Has(CharmId.Scales) && !hasRung && haggle.Tension >= BellTension)
            {
                hasRung = true;
                stage.Sound(SoundCue.DoorBell);
                stage.Haptic(HapticCue.Confirm);
            }
        }

        private void Release()
        {
            wasBuying = season.Haggle!.IsBuying;
            isShort = wasBuying && season.Haggle.Price > season.Money;
            if (isShort)
            {
                stage.Sound(SoundCue.Reject);
                return;
            }

            Point item = Goods;
            GoodId? good = season.ChosenSlot >= 0 ? season.Stall[season.ChosenSlot].Good : (GoodId?)null;
            TreasureId? treasure = season.Current!.Treasure;
            sale = season.Release();
            holdTime = 0f;
            hasRung = false;
            if (sale.Result == HaggleResult.Refused || sale.Result == HaggleResult.WalkedAway)
            {
                Refuse();
                return;
            }

            stage.Haptic(HapticCue.Confirm);
            actor!.Tell = default;
            Say(Words.Deal(actor.Kind, sale.Result), 3f);
            var face = new Point(CustomerX, stage.Counter - 130f);
            if (wasBuying)
            {
                prize = treasure;
                stage.AddShownMoney(-sale.Price);
                stage.Sound(SoundCue.Fanfare, 1f, 0.8f);
                stage.Juice.Shout(Catalog.Get(treasure!.Value).Name, new Point(180f, stage.HudBottom + 60f), 38f, Paint.Glint(Catalog.Get(treasure.Value).Rarity), true);
                stage.Juice.Confetti(face, 46);
                actor.Play(Reaction.Shrug);
            }
            else
            {
                GoodId sold = good!.Value;
                stage.Juice.Fly(item, face + new Point(0f, 70f), 0.3f, 62f, (p, x, y, size) => Wares.Draw(p, sold, x, y, size), null, 0f, 30f);
                stage.Juice.Coins(face, stage.Purse, sale.Price + sale.Bonus, stage.AddShownMoney);
                Celebrate(face);
            }

            Enter(Step.Settled);
        }

        private void Celebrate(Point face)
        {
            var at = new Point(180f, stage.Counter - 40f);
            switch (sale.Result)
            {
                case HaggleResult.Perfect:
                    stage.Sound(SoundCue.Perfect, Math.Min(1.5f, 1f + ((season.Streak - 1) * 0.07f)), 1f);
                    stage.Juice.Shout(season.Streak >= 2 ? $"TAM İSABET ×{season.Streak}" : "TAM İSABET!", at, 46f, Paint.Turmeric, true);
                    stage.Juice.Confetti(face, 22 + (season.Streak * 8));
                    stage.Juice.Shake(5f + season.Streak);
                    stage.Haptic(HapticCue.Heavy);
                    actor!.Play(Reaction.Loss);
                    break;
                case HaggleResult.Good:
                    stage.Sound(SoundCue.Coins);
                    stage.Juice.Shout("SATILDI!", at, 40f, Paint.LeafLight);
                    actor!.Play(Reaction.Greet);
                    break;
                default:
                    stage.Sound(SoundCue.Coins, 0.8f, 0.8f);
                    stage.Juice.Shout("UCUZA GİTTİ", at, 34f, Paint.Paper);
                    actor!.Play(Reaction.SeasonEnd);
                    break;
            }
        }

        private void Refuse()
        {
            Customer customer = season.Current!;
            stage.Haptic(HapticCue.Reject);
            stage.Juice.Shake(9f);
            bool isSpared = customer.Tea >= teaShown;
            var at = new Point(180f, stage.Counter - 40f);
            stage.Sound(isSpared ? SoundCue.DoorBell : SoundCue.TeaSpill);
            stage.Sound(SoundCue.SmallLoss, 1f, 0.8f);
            teaShown = customer.Tea;
            if (sale.Result == HaggleResult.WalkedAway)
            {
                Say(Words.Goodbye(actor!.Kind), 3f);
                stage.Juice.Shout("KAÇTI!", at, 50f, Paint.PomegranateLight);
                actor.Tell = new Tell(1f, 0f, 0f, 0f);
                Enter(Step.Settled);
                return;
            }

            Say(Words.Refuse(actor!.Kind), 1.8f);
            actor.Play(Reaction.Reject);
            stage.Juice.Shout(isSpared ? "NAZAR KORUDU!" : "ÇOK FAZLA!", at, 42f, isSpared ? Paint.NavyLight : Paint.PomegranateLight);
            lastPrice = season.Haggle!.Price;
        }

        // ---------------------------------------------------------------- hırsız

        private void HitThief()
        {
            thiefHits++;
            stage.Sound(SoundCue.Whistle, 1f + (thiefHits * 0.08f), 1f);
            stage.Haptic(HapticCue.Tick);
            stage.Juice.Shake(5f);
            if (thiefHits >= (season.Has(CharmId.Whistle) ? 1 : ThiefTaps))
            {
                EndThief(true);
            }
        }

        private void EndThief(bool isCaught)
        {
            isThiefCaught = isCaught;
            var at = new Point(180f, stage.Counter - 60f);
            if (isCaught)
            {
                stage.Juice.Shout("YAKALADIN!", at, 46f, Paint.LeafLight, true);
                stage.Juice.Confetti(at, 24);
                stage.Haptic(HapticCue.Confirm);
            }
            else
            {
                GoodId stolen = season.Stall[season.ThiefSlot].Good;
                stage.Juice.Fly(SlotBox(season.ThiefSlot).ToCenter(), new Point(-60f, stage.Counter - 160f), 0.6f, 60f, (p, x, y, size) => Wares.Draw(p, stolen, x, y, size));
                stage.Juice.Shout("ÇALDI!", at, 48f, Paint.PomegranateLight);
                stage.Sound(SoundCue.BigLoss);
                stage.Haptic(HapticCue.Reject);
            }

            actor!.Leave(!isCaught);
            leaving.Add(actor);
            actor = null;
            Enter(Step.ThiefGone);
        }

        // ---------------------------------------------------------------- çizim

        private Point Goods => new Point(CustomerX - 4f, stage.Counter - 24f);
        private float StripY => stage.Counter + 34f;

        private Box SlotBox(int slot)
        {
            int columns = season.SlotCount > Season.BaseSlots ? 4 : 3;
            const float Gap = 10f;
            float top = StripY + 76f, width = (Stage.Width - 24f - (Gap * (columns - 1))) / columns;
            float height = Math.Min(104f, (stage.Bottom - top - Gap - 6f) / 2f);
            return new Box(12f + (slot % columns * (width + Gap)), top + (slot / columns * (height + Gap)), width, height);
        }

        public void Draw(Painter p)
        {
            Point shake = stage.Juice.ShakeOffset;
            p.Push().Move(shake.X, shake.Y);
            stage.Juice.DrawRays(p);
            DrawQueue(p);
            float feet = stage.Counter + 74f;
            foreach (Actor left in leaving)
            {
                left.Draw(p, CustomerX, feet, CustomerScale);
            }

            if (step == Step.Thief)
            {
                float rise = Maths.OutBack(stepTime / 0.3f), x = 100f + (season.ThiefSlot % 3 * 80f);
                actor!.Draw(p, x, stage.Counter + 210f - (rise * 150f) + (thiefHits * 16f), 1.1f);
            }
            else
            {
                actor?.Draw(p, CustomerX, feet, CustomerScale);
            }

            // Tek ağ 65 bin köşeyle sınırlıdır; kalabalık tezgâhta müşteriler ile tezgâh ayrı katmanda durur.
            p.Pop();
            p = stage.Desk;
            p.Push().Move(shake.X, shake.Y);
            Kit.Counter(p, stage.Counter, stage.Height + 20f);
            if (actor != null && step != Step.Thief)
            {
                DrawOnCounter(p);
            }

            hand = null;
            DrawGuide(p);
            DrawStall(p);
            if (panel > 0.02f)
            {
                DrawHaggle(p);
            }

            if (actor != null && step != Step.Thief)
            {
                DrawSpeech(p);
            }

            p.Pop();
            if (hand is Point at)
            {
                Kit.Hand(stage, p, at.X, at.Y);
            }

            if (step == Step.Thief)
            {
                DrawThiefSpot(p);
            }

            if (prize is TreasureId won)
            {
                DrawPrize(p, won);
            }

            Kit.Awning(p, stage.AwningBottom);
            Kit.Hud(stage, p, season);
        }

        private void DrawQueue(Painter p)
        {
            int index = 0;
            foreach (Customer customer in season.Waiting.Take(2).Reverse().ToArray())
            {
                if (!waiting.TryGetValue(customer, out Actor? next))
                {
                    next = new Actor(customer.Kind, false, stage.ReducedMotion);
                    waiting[customer] = next;
                }

                bool isLast = season.Waiting.Skip(1).Any() && index == 0;
                next.DrawWaiting(p, isLast ? 40f : 322f, stage.Counter + 34f, 0.6f);
                index++;
            }
        }

        private void DrawOnCounter(Painter p)
        {
            Customer? customer = season.Current;
            if (customer == null)
            {
                return;
            }

            float y = stage.Counter + 7f;
            int full = Math.Max(teaShown, 0), most = Math.Max(full, customer.Temper.Tea);
            for (int glass = 0; glass < most; glass++)
            {
                Kit.TeaGlass(p, 26f + (glass * 32f), y, 1f, glass < full);
            }

            if (hurry > 0f)
            {
                float left = hurry / customer.Temper.HurrySeconds;
                p.RoundRect(12f, y - 58f, 100f, 16f, 8f).Fill(Paint.Line);
                p.RoundRect(15f, y - 55f, Math.Max(10f, 94f * left), 10f, 5f).Fill(left < 0.35f ? Paint.PomegranateLight : Paint.Turmeric);
            }

            // İsim levhası tezgâhın sağında durur; kutlama yazısının önüne geçmesin diye satışta kalkar.
            if (step != Step.Settled)
            {
                DrawNamePlate(p, customer, y);
            }

            if (step != Step.Haggling || season.Haggle == null)
            {
                return;
            }

            Point at = Goods;
            float bounce = Maths.OutBack(stepTime / 0.25f);
            if (customer.Treasure is TreasureId treasure)
            {
                Rarity rarity = Catalog.Get(treasure).Rarity;
                p.Glow(at.X, at.Y - 10f, 74f, Paint.Glint(rarity).Fade(0.9f));
                Wares.Draw(p, treasure, at.X, at.Y - 10f, 88f * bounce);
            }
            else if (season.ChosenSlot >= 0)
            {
                Wares.Draw(p, season.Stall[season.ChosenSlot].Good, at.X, at.Y, 74f * bounce);
            }
        }

        private static void DrawNamePlate(Painter p, Customer customer, float y)
        {
            string name = customer.Temper.Name, trait = customer.Temper.Trait;
            float width = Math.Max(Lettering.Sign.Measure(name, 15f), Lettering.Talk.Measure(trait, 12f)) + 20f, x = 350f - width;
            p.RoundRect(x, y - 38f, width, 38f, 6f).Solid(Paint.Line, Paint.Line, 0f, Paint.Turmeric, 2.6f);
            Lettering.Sign.Draw(p, name, x + (width / 2f), y - 21f, 15f, Paint.TurmericLight, Align.Center);
            Lettering.Talk.Draw(p, trait, x + (width / 2f), y - 7f, 12f, Paint.White, Align.Center);
        }

        private void DrawSpeech(Painter p)
        {
            // Alınan hazine sahneyi tek başına doldurur.
            bool isPrizeShown = step == Step.Settled && season.Current?.IsSeller == true && sale.Result != HaggleResult.WalkedAway;
            if (lineLeft <= 0f || step == Step.Arriving || isPrizeShown)
            {
                return;
            }

            Customer? customer = season.Current;
            bool showsWish = step == Step.Choosing && customer != null && !customer.IsSeller;
            const float Width = 128f, Size = 15f;
            int lines = Lettering.Talk.Wrap(line, Size, Width - 22f).Length;
            float height = 20f + (lines * 17f) + (showsWish ? 66f : 4f), top = stage.HudBottom + 12f;
            float pop = stage.ReducedMotion ? 1f : Math.Min(1f, 0.7f + (0.3f * Maths.OutBack(Math.Min(1f, stepTime / 0.22f))));
            var box = new Box(10f, top, Width, Math.Max(42f, height));
            p.Push().Move(box.Right, box.CenterY).Scale(pop, pop).Move(-box.Right, -box.CenterY);
            Kit.Bubble(p, box, new Point(158f, Math.Min(stage.Counter - 130f, box.Y + (box.Height * 0.7f))), stage.Time, step == Step.Settled && sale.Result == HaggleResult.WalkedAway);
            Lettering.Talk.DrawBlock(p, line, box.CenterX, box.Y + 24f, Size, Width - 22f, 17f, Paint.Line, Align.Center);
            if (showsWish)
            {
                float hop = stage.ReducedMotion ? 0f : Math.Abs(Maths.Sin(stage.Time * 3f)) * 4f;
                Wares.Draw(p, customer!.Wish, box.CenterX, box.Bottom - 38f - hop, 56f);
            }

            p.Pop();
        }

        private void DrawStall(Painter p)
        {
            float drop = panel * (stage.Height - StripY);
            if (drop > stage.Height - StripY - 90f)
            {
                return;
            }

            Customer? customer = season.Current;
            bool canChoose = step == Step.Choosing;
            for (int slot = 0; slot < season.SlotCount; slot++)
            {
                Box box = SlotBox(slot);
                box = new Box(box.X, box.Y + drop, box.Width, box.Height);
                if (slot >= season.Stall.Count)
                {
                    Kit.EmptyCrate(p, box);
                    continue;
                }

                StallItem item = season.Stall[slot];
                Good good = Catalog.Get(item.Good);
                string id = "slot" + slot;
                if (canChoose && stage.Touch.Add(id, box) && season.Offer(slot))
                {
                    stage.Haptic(HapticCue.Tick);
                    StartHaggle();
                    return;
                }

                bool isWished = canChoose && customer != null && item.Good == customer.Wish, isTarget = step == Step.Thief && slot == season.ThiefSlot;
                float hop = isWished && !stage.ReducedMotion ? Math.Abs(Maths.Sin((stage.Time * 4f) + slot)) * 5f : 0f;
                float wobble = isTarget ? Maths.Sin(stage.Time * 40f) * 3f : 0f;
                DrawGood(p, new Box(box.X + wobble, box.Y - hop, box.Width, box.Height), good, stage.Touch.GetPress(id), isWished, item.Good == season.Wanted);
            }
        }

        public static void DrawGood(Painter p, Box box, Good good, float press, bool isLit, bool isWanted)
        {
            if (isLit)
            {
                p.RoundRect(box.X - 5f, box.Y - 5f, box.Width + 10f, box.Height + 16f, 18f).Fill(Paint.TurmericLight).Stroke(Paint.Line, 3f, -1f, true);
            }

            Kit.Crate(p, box, good.Rarity, press);
            float size = Math.Min(box.Width * 0.72f, box.Height - 30f), y = box.Y + (press * 6f);
            Wares.Draw(p, good.Id, box.CenterX, y + 10f + (size / 2f), size);
            Lettering.Talk.Draw(p, good.Name, box.CenterX, y + box.Height - 7f, Lettering.Talk.Fit(good.Name, 14.5f, box.Width - 10f), good.Rarity == Rarity.Rare || good.Rarity == Rarity.Epic ? Paint.White : Paint.Line, Align.Center);
            if (isWanted)
            {
                Kit.WantedBadge(p, box.Right - 11f, box.Y + 6f, 12f, string.Empty);
            }
        }

        private void DrawHaggle(Painter p)
        {
            Haggle? haggle = season.Haggle;
            DrawTag(p, haggle);
            float rise = (1f - panel) * (stage.Height - StripY);
            float top = StripY + 82f, height = Math.Min(150f, stage.Bottom - top - 62f);
            var box = new Box(16f, top + rise, 328f, height);
            bool isLive = step == Step.Haggling && haggle != null, isHeld = stage.Touch.IsHeld(HoldId);
            float pulse = isLive && !isHeld && !stage.ReducedMotion ? Maths.Sin(stage.Time * 5f) * 2f : 0f;
            box = new Box(box.X - pulse, box.Y - pulse, box.Width + (pulse * 2f), box.Height + (pulse * 2f));
            if (isLive && stage.Touch.Add(HoldId, box, true))
            {
                Release();
            }

            Kit.Pressable(stage, p, box, stage.Touch.GetPress(HoldId), Tone.Main, () =>
            {
                float size = Math.Min(50f, box.Height * 0.42f);
                Lettering.Sign.DrawBold(p, isHeld ? "BIRAK!" : "BASILI TUT", box.CenterX, box.CenterY + (size * 0.18f), isHeld ? size * 1.12f : size, Paint.White, Paint.Line);
                string note = haggle?.IsBuying == true ? (isHeld ? "fiyat iniyor…" : "fiyatı kır, dibe yakın bırak") : (isHeld ? "fiyat çıkıyor…" : "fiyatı yükselt, taşmadan bırak");
                Lettering.Talk.Draw(p, note, box.CenterX, box.Bottom - 14f, 15f, Paint.Line, Align.Center);
            });
            if (!isLive || isHeld || IsLesson)
            {
                return;
            }

            bool isSeller = season.Current?.IsSeller == true;
            if (Kit.Button(stage, p, "undo", new Box(110f, box.Bottom + 18f, 140f, 36f), isSeller ? "Almıyorum" : "Geri al", Tone.Quiet, 17f))
            {
                if (isSeller)
                {
                    season.TakeBack();
                    Dismiss();
                }
                else
                {
                    TakeBack();
                }
            }
        }

        private void Dismiss()
        {
            actor!.Leave(true);
            leaving.Add(actor);
            season.CallNext();
            Welcome();
        }

        /// <summary>Tenteden sarkan dev fiyat etiketi: pazarlık boyunca ekrandaki en büyük yazı.</summary>
        private void DrawTag(Painter p, Haggle? haggle)
        {
            float y = Math.Min(stage.Counter - 86f, stage.HudBottom + 136f) - ((1f - panel) * 380f), pop = 1f + (tagPop * 0.06f);
            p.Push().TurnAt(82f, stage.AwningBottom, Maths.Clamp(tagAngle, -0.045f, 0.045f));
            p.Begin().To(82f, stage.AwningBottom - 10f).To(82f, y - 34f).Stroke(Paint.Line, 3.4f);
            p.Push().Move(82f, y).Scale(pop, pop);
            for (int layer = 0; layer < 2; layer++)
            {
                p.Begin().To(-34f, -46f).To(34f, -46f).To(64f, -22f).To(64f, 44f).To(-64f, 44f).To(-64f, -22f);
                if (layer == 0)
                {
                    p.Begin().To(-34f, -39f).To(34f, -39f).To(64f, -15f).To(64f, 51f).To(-64f, 51f).To(-64f, -15f).Fill(Paint.PaperDark).Stroke(Paint.Line, 4f, -1f, true);
                }
                else
                {
                    p.Fill(Paint.White).Stroke(Paint.Line, 4f, -1f, true);
                }
            }

            p.Ellipse(0f, -34f, 6f, 6f).Fill(Paint.Pomegranate).Stroke(Paint.Line, 3f, -1f, true);
            string price = $"{lastPrice}";
            Lettering.Sign.DrawBold(p, price, 0f, 13f, Lettering.Sign.Fit(price, 52f, 106f), Paint.Turmeric, Paint.Line);
            if (haggle != null)
            {
                int profit = season.ChosenSlot >= 0 ? haggle.Price - season.Stall[season.ChosenSlot].Cost : 0;
                string note = haggle.IsBuying ? $"değeri {Catalog.Get(season.Current!.Treasure!.Value).Value}" : profit >= 0 ? $"kâr +{profit}" : $"zarar {profit}";
                Lettering.Talk.Draw(p, note, 0f, 38f, 16f, haggle.IsBuying ? Paint.Soft : profit > 0 ? Paint.LeafDark : Paint.PomegranateDark, Align.Center);
            }

            p.Pop();
            p.Pop();
        }

        private void DrawThiefSpot(Painter p)
        {
            var box = new Box(20f, stage.HudBottom, 320f, stage.Counter - stage.HudBottom + 20f);
            if (stage.Touch.Add("thief", box))
            {
                HitThief();
                return;
            }

            float left = 1f - (stepTime / ThiefSeconds);
            Kit.Board(p, "HIRSIZ! DOKUN!", 180f, stage.HudBottom + 34f, 28f);
            p.RoundRect(70f, stage.HudBottom + 64f, 220f, 18f, 9f).Fill(Paint.Line);
            p.RoundRect(74f, stage.HudBottom + 68f, Math.Max(10f, 212f * left), 10f, 5f).Fill(Paint.PomegranateLight);
        }

        private void DrawPrize(Painter p, TreasureId treasure)
        {
            float grow = Maths.OutBack(Math.Min(1f, stepTime / 0.35f)), y = stage.HudBottom + ((stage.Counter - stage.HudBottom) * 0.6f);
            Rarity rarity = Catalog.Get(treasure).Rarity;
            p.Glow(180f, y, 190f * grow, Paint.Glint(rarity));
            Wares.Draw(p, treasure, 180f, y, 170f * grow, stage.ReducedMotion ? 0f : Maths.Sin(stage.Time * 3f) * 0.08f);
            Lettering.Sign.DrawBold(p, $"{Paint.Name(rarity)} • albüme girdi", 180f, y + 118f, 21f, Paint.White, Paint.Line);
        }

        // ---------------------------------------------------------------- yol gösterme

        private void DrawGuide(Painter p)
        {
            if (step == Step.Settled)
            {
                DrawLesson(p);
                return;
            }

            Customer? customer = season.Current;
            if (step == Step.Thief)
            {
                Kit.Coach(stage, p, season.Has(CharmId.Whistle) ? "Yankesici! Dokun, düdüğü duysun!" : "Yankesici! Kaçmadan üstüne üç kez dokun!", StripY);
            }

            if (customer == null || step == Step.Arriving || step == Step.ThiefGone || step == Step.Closing || actor == null)
            {
                return;
            }

            bool isHeld = stage.Touch.IsHeld(HoldId);
            if (IsLesson)
            {
                DrawFirstSale(p, customer, isHeld);
                return;
            }

            if (isShort)
            {
                Kit.Coach(stage, p, $"Kesende {season.Money} var. Biraz daha indir ya da vazgeç.", StripY);
                return;
            }

            bool hasWish = season.Stall.Any(item => item.Good == customer.Wish);
            if (step == Step.Choosing && !hasWish)
            {
                Kit.Coach(stage, p, "İstediği sende yok. Başka mal öner, biraz az öder.", StripY);
                DrawSkip(p);
                return;
            }

            if (stage.Profile.Knows(customer.Kind))
            {
                Kit.Note(p, customer.Temper.Secret, StripY + 6f);
            }
            else
            {
                Kit.Coach(stage, p, GetFirstMeeting(customer.Kind), StripY);
            }

            DrawSkip(p);
        }

        private static string GetFirstMeeting(CustomerKind kind) => kind switch
        {
            CustomerKind.Dog => "Karabaş dürüsttür, yüzü ne diyorsa odur.",
            CustomerKind.Mouse => "Cimcime cimri. Artık fiyatı ben durdurmam, gözün yüzünde olsun.",
            CustomerKind.Goat => "Nazlı çok naz yapar. Her sızlanışına inanma!",
            CustomerKind.Bear => "Koca hiç renk vermez. Gözlerini iyi izle.",
            CustomerKind.Cat => "Paşa zengin ama tek çaylık sabrı var. Kaşlarına bak.",
            CustomerKind.Hen => "Acele hemen gider! Çabuk karar ver.",
            _ => "Kuruş hazine satıyor. Basılı tutunca fiyat bu kez iner.",
        };

        /// <summary>Müşteriyi satmadan göndermek de bir karardır: değerli mal daha cömert birine saklanabilir.</summary>
        private void DrawSkip(Painter p)
        {
            if (step != Step.Choosing)
            {
                return;
            }

            if (Kit.Button(stage, p, "skip", new Box(262f, stage.HudBottom + 12f, 86f, 32f), "Gönder", Tone.Quiet, 16f))
            {
                Dismiss();
            }
        }

        private void DrawFirstSale(Painter p, Customer customer, bool isHeld)
        {
            if (step == Step.Choosing)
            {
                string name = Catalog.Get(customer.Wish).Name;
                Kit.Coach(stage, p, $"{customer.Temper.Name} ne istiyor, balona bak. {name} kasasına dokun.", StripY);
                int slot = season.Stall.ToList().FindIndex(item => item.Good == customer.Wish);
                Box box = SlotBox(Math.Max(0, slot));
                hand = box.ToCenter();
                return;
            }

            Haggle? haggle = season.Haggle;
            if (haggle == null)
            {
                return;
            }

            bool isRipe = haggle.Tension >= LessonStop;
            Kit.Coach(stage, p, isRipe ? "Terledi! Tam sınırında. Şimdi BIRAK!" : isHeld ? "Yüzüne bak… terleyene kadar tut." : "Düğmeye bas ve parmağını kaldırma.", StripY);
            if (!isHeld)
            {
                hand = new Point(272f, StripY + 150f);
            }
        }

        /// <summary>Satıştan sonra gizli sınırı gösteren cetvel. Kayıp rastgele hissettirmesin, bir sonrakine öğretsin diye.</summary>
        private void DrawLesson(Painter p)
        {
            float y = StripY - 2f, slide = Maths.OutBack(Math.Min(1f, stepTime / 0.25f));
            bool isLoss = sale.Result == HaggleResult.WalkedAway;
            p.Push().Move((1f - slide) * 380f, 0f);
            Kit.Panel(p, new Box(12f, y, 336f, 66f));
            string text = sale.Result switch
            {
                HaggleResult.WalkedAway when wasBuying => $"En az {sale.Limit} isterdi, sen {sale.Price} dedin.",
                HaggleResult.WalkedAway => $"En çok {sale.Limit} verirdi, sen {sale.Price} dedin.",
                HaggleResult.Perfect when sale.Bonus > 0 => $"Sınırı {sale.Limit}. Seri ikramiyesi +{sale.Bonus}!",
                HaggleResult.Perfect => wasBuying ? $"En az {sale.Limit} isterdi. Kelepir!" : $"En çok {sale.Limit} verirdi. Usta işi!",
                _ when wasBuying => $"{sale.Limit} liraya kadar inerdi.",
                _ => $"{sale.Limit} verirdi. {sale.Missed} daha alabilirdin.",
            };
            Lettering.Talk.Draw(p, text, 180f, y + 24f, Lettering.Talk.Fit(text, 17f, 312f), isLoss ? Paint.PomegranateDark : Paint.Line, Align.Center);

            const float Left = 30f, Width = 300f, Span = 1.5f;
            float limit = Math.Max(1f, sale.Limit), ratio = Maths.Clamp(wasBuying ? limit / Math.Max(1f, sale.Price) : sale.Price / limit, 0.02f, Span), top = y + 38f;
            float zone = season.Has(CharmId.GoldTooth) ? 0.82f : Haggle.PerfectRatio;
            p.RoundRect(Left, top, Width, 14f, 7f).Fill(Paint.PomegranateLight);
            p.RoundRect(Left, top, Width * zone / Span, 14f, 7f).Fill(Paint.PaperDark);
            p.RoundRect(Left + (Width * zone / Span), top, Width * (1f - zone) / Span, 14f, 0f).Fill(Paint.Leaf);
            p.RoundRect(Left, top, Width, 14f, 7f).Stroke(Paint.Line, 3f, -1f, true);
            float x = Left + (Width * ratio / Span * Maths.Smooth(stepTime / 0.5f));
            p.Begin().To(x, top + 8f).To(x - 9f, top - 8f).To(x + 9f, top - 8f).Fill(Paint.Turmeric).Stroke(Paint.Line, 3f, -1f, true);
            p.Pop();
        }
    }

    internal static class BoxPoints
    {
        public static Point ToCenter(this Box box) => new Point(box.CenterX, box.CenterY);
    }
}
