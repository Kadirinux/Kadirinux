using System;
using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>
    /// Bir olayın görüntüsünü, sesini ve titreşimini aynı zaman çizgisinde oynatır. Motordan bağımsızdır:
    /// oyun da tarayıcı önizlemesi de aynı sahneyi çizer. Hiçbir efekt girişi kilitlemez.
    /// </summary>
    public sealed class FeedbackStage
    {
        private const float MaxFrameSeconds = 0.1f;
        private const int MaxCoins = 8;
        private const float CoinGap = 0.06f;
        private const float CoinFlight = 0.46f;
        private const float AmountDrop = 46f;

        /// <summary>Tutar, kese ile bildirim arasındaki boşlukta kalır; bildirimin yazısını örtmez.</summary>
        private const float OutgoingTravel = 16f;
        private const float IncomingTravel = -12f;

        /// <summary>Takipçi, onu getiren satışın paralarıyla üst üste binmesin.</summary>
        private const float FollowerDelay = 1.1f;

        private readonly List<ActiveEffect> effects = new List<ActiveEffect>();
        private readonly List<TargetMotion> motions = new List<TargetMotion>();
        private readonly List<Beat> beats = new List<Beat>();
        private readonly List<TextSprite> texts = new List<TextSprite>();
        private float clock;
        private int variation;

        /// <summary>Çalınacak ses ve perdesi (1 = olduğu gibi).</summary>
        public event Action<SoundCue, float>? SoundRequested;

        public event Action<HapticCue>? HapticRequested;

        /// <summary>Uçuş, sallanma ve zıplama yerine kısa yazılar gösterilir; ses ve titreşim kalır.</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>Çizilecek ya da çalınacak bir şey kaldı mı? Kalmadıysa ekran yeniden çizilmez.</summary>
        public bool IsBusy => effects.Count > 0 || motions.Count > 0 || beats.Count > 0;

        public void Play(FeedbackCue cue, FeedbackScene scene)
        {
            // Bekleyen iş yokken saat sıfırlanır; uzun oturumda float hassasiyeti düşmesin.
            if (!IsBusy)
            {
                clock = 0f;
            }

            switch (cue)
            {
                case FeedbackCue.Tap:
                    PlaySound(0f, SoundCue.Tap, Vary());
                    PlayHaptic(0f, HapticCue.Tick);
                    break;
                case FeedbackCue.TabTap:
                    PlaySound(0f, SoundCue.TabTap, Vary());
                    PlayHaptic(0f, HapticCue.Tick);
                    break;
                case FeedbackCue.Purchased:
                    PlayPurchase(scene);
                    break;
                case FeedbackCue.Listed:
                    PlayListing(scene);
                    break;
                case FeedbackCue.ListingCancelled:
                    PlaySound(0f, SoundCue.Paper, Vary());
                    FlyToStorage(scene, 0f);
                    break;
                case FeedbackCue.Sold:
                    PlayIncome(scene, scene.ShopTab, 6, 0f);
                    ShowLeavingProduct(scene);
                    break;
                case FeedbackCue.OrderCompleted:
                    ShowGoodsLeavingOrigin(scene);
                    PlayIncome(scene, scene.Origin, MaxCoins, 0.12f);
                    break;
                case FeedbackCue.RoyaltyReceived:
                    PlayIncome(scene, scene.StorageTab, 4, 0f);
                    break;
                case FeedbackCue.SmallLoss:
                    PlaySmallLoss(scene);
                    break;
                case FeedbackCue.BigLoss:
                    PlayBigLoss(scene);
                    break;
                case FeedbackCue.Followed:
                    PlaySound(0f, SoundCue.Follow, 1f);
                    PlayHaptic(0f, HapticCue.Confirm);
                    AddMoving(0f, new FollowCheck(scene.Origin));
                    break;
                case FeedbackCue.Unfollowed:
                    PlaySound(0f, SoundCue.Follow, Ease.Semitones(-5));
                    PlayHaptic(0f, HapticCue.Tick);
                    break;
                case FeedbackCue.FollowerGained:
                    PlayFollower(scene);
                    break;
                case FeedbackCue.TaxPaid:
                    PlayTax(scene);
                    break;
                case FeedbackCue.AidReceived:
                    PlayAid(scene);
                    break;
                case FeedbackCue.NewsPublished:
                    PlaySound(0f, SoundCue.Paper, Vary());
                    break;
                case FeedbackCue.BrandCreated:
                    PlayBrand(scene);
                    break;
                case FeedbackCue.SeasonEnded:
                    Add(0f, new SeasonSign(scene.Width, scene.Height, scene.Title, ReducedMotion), true);
                    PlaySound(0.2f, SoundCue.Fanfare, 1f);
                    PlayHaptic(0.38f, HapticCue.Confirm);
                    break;
                case FeedbackCue.Rejected:
                    PlaySound(0f, SoundCue.Reject, 1f);
                    PlayHaptic(0f, HapticCue.Reject);
                    Move(FeedbackTarget.Origin, MotionKind.Shake, 0f, 0.3f, 8f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cue), cue, "Bilinmeyen geri bildirim.");
            }
        }

        public void Update(float deltaTime)
        {
            // Telefon takıldığında efektler atlanmasın, kaldığı yerden sürsün.
            clock += Maths.Clamp(deltaTime, 0f, MaxFrameSeconds);
            for (int index = 0; index < beats.Count;)
            {
                Beat beat = beats[index];
                if (beat.Time > clock)
                {
                    index++;
                    continue;
                }

                beats.RemoveAt(index);
                if (beat.Haptic.HasValue)
                {
                    HapticRequested?.Invoke(beat.Haptic.Value);
                }
                else
                {
                    SoundRequested?.Invoke(beat.Sound, beat.Pitch);
                }
            }

            effects.RemoveAll(item => clock >= item.Start + item.Effect.Duration);
            motions.RemoveAll(item => item.IsOver(clock));
        }

        public void Draw(Painter painter)
        {
            foreach (ActiveEffect item in effects)
            {
                if (clock >= item.Start)
                {
                    item.Effect.Draw(painter, clock - item.Start);
                }
            }
        }

        /// <summary>O anki yazılar. Dönen liste her çağrıda yeniden doldurulur.</summary>
        public IReadOnlyList<TextSprite> CollectTexts()
        {
            texts.Clear();
            foreach (ActiveEffect item in effects)
            {
                if (clock >= item.Start)
                {
                    item.Effect.CollectTexts(texts, clock - item.Start);
                }
            }

            return texts;
        }

        public TargetPose GetPose(FeedbackTarget target)
        {
            TargetPose pose = TargetPose.Rest;
            foreach (TargetMotion motion in motions)
            {
                if (motion.Target == target)
                {
                    pose = pose.Combine(motion.Evaluate(clock));
                }
            }

            return pose;
        }

        /// <summary>Ekranı kaplayan tören varsa kaldırır; oyuncu dokunduğunda çağrılır.</summary>
        public bool SkipCeremony() => effects.RemoveAll(item => item.IsCeremony && clock >= item.Start) > 0;

        private void PlayPurchase(FeedbackScene scene)
        {
            PlaySound(0f, SoundCue.Coins, Vary());
            if (!ReducedMotion)
            {
                Add(0f, new CoinStream(scene.Purse, scene.Origin, 6, 0.04f, 0.3f), false);
            }

            ShowAmount(scene, "−", 0.05f, OutgoingTravel, TextTone.Ink);
            FlyToStorage(scene, 0.12f);
        }

        private void FlyToStorage(FeedbackScene scene, float start)
        {
            const float FlightTime = 0.44f;
            AddMoving(start, new ProductFlight(scene.IconKey, scene.Origin, scene.StorageTab, FlightTime));
            float landing = start + (ReducedMotion ? 0f : FlightTime);
            AddMoving(landing, new LandingBurst(scene.StorageTab, 38f, Props.GoldLip));
            Move(FeedbackTarget.StorageTab, MotionKind.Bump, landing, 0.34f, 0.15f);
            PlaySound(landing, SoundCue.Goods, Vary());
            PlayHaptic(landing, HapticCue.Confirm);
        }

        private void PlayListing(FeedbackScene scene)
        {
            var center = new Point(scene.Width / 2f, scene.Height * 0.42f);
            PlaySound(0f, SoundCue.Paper, Vary());
            var tag = new ListingTag(scene.IconKey, center, scene.ShopTab);
            AddMoving(0f, tag);
            float stamp = ReducedMotion ? 0f : ListingTag.StampTime;
            PlaySound(stamp, SoundCue.Stamp, 1f);
            PlayHaptic(stamp, HapticCue.Heavy);
            AddMoving(stamp, new LandingBurst(new Point(center.X, center.Y + 46f), 74f, Props.Red));
            Move(FeedbackTarget.ShopTab, MotionKind.Bump, tag.Duration, 0.34f, 0.15f);
        }

        /// <summary>Paralar keseye akar; her varışta ses yarım ton tizleşir.</summary>
        private void PlayIncome(FeedbackScene scene, Point from, int coins, float start)
        {
            if (!ReducedMotion)
            {
                Add(start, new CoinStream(from, scene.Purse, coins, CoinGap, CoinFlight), false);
            }

            float firstLanding = start + (ReducedMotion ? 0f : CoinFlight);
            for (int coin = 0; coin < coins; coin++)
            {
                PlaySound(firstLanding + (coin * CoinGap), SoundCue.CoinTick, Ease.Semitones(coin));
            }

            Move(FeedbackTarget.Purse, MotionKind.Bump, firstLanding, 0.4f + (coins * CoinGap), 0.12f);
            PlayHaptic(firstLanding, HapticCue.Confirm);
            ShowAmount(scene, "+", firstLanding, IncomingTravel, TextTone.Gain);
        }

        private void ShowLeavingProduct(FeedbackScene scene)
        {
            if (scene.IconKey.Length > 0)
            {
                var away = new Point(scene.ShopTab.X + 90f, scene.ShopTab.Y - 20f);
                AddMoving(0f, new ProductFlight(scene.IconKey, new Point(scene.ShopTab.X, scene.ShopTab.Y - 30f), away, 0.4f));
            }
        }

        private void ShowGoodsLeavingOrigin(FeedbackScene scene) =>
            AddMoving(0f, new ProductFlight(scene.IconKey, scene.Origin, new Point(scene.Width + 60f, scene.Origin.Y - 30f), 0.42f));

        private void PlaySmallLoss(FeedbackScene scene)
        {
            PlaySound(0f, SoundCue.SmallLoss, 1f);
            PlayHaptic(0f, HapticCue.Confirm);
            ShowAmount(scene, "Zarar ", 0f, OutgoingTravel, TextTone.Loss);
            Move(FeedbackTarget.Purse, MotionKind.Sag, 0f, 0.5f, 7f);
        }

        private void PlayBigLoss(FeedbackScene scene)
        {
            // Vuruştan önceki kısa durgunluk, sarsıntıyı ağırlaştırır.
            const float Hit = 0.07f;
            PlaySound(Hit, SoundCue.BigLoss, 1f);
            PlayHaptic(Hit, HapticCue.Heavy);
            Move(FeedbackTarget.Screen, MotionKind.Shake, Hit, 0.45f, 8f);
            Move(FeedbackTarget.Purse, MotionKind.Sag, Hit, 0.7f, 10f);
            if (ReducedMotion)
            {
                ShowAmount(scene, "Zarar ", 0f, 0f, TextTone.Loss);
                return;
            }

            Add(Hit, new SnappedTag(new Point(scene.Width / 2f, scene.Height * 0.3f), WithSign(scene, "−")), false);
        }

        private void PlayFollower(FeedbackScene scene)
        {
            PlaySound(FollowerDelay, SoundCue.DoorBell, 1f);
            AddMoving(FollowerDelay, new VisitorWalk(scene.Followers, scene.Width, scene.Title));
            float arrival = FollowerDelay + (ReducedMotion ? 0f : VisitorWalk.ArriveTime);
            PlayHaptic(arrival, HapticCue.Tick);
            PlaySound(arrival, SoundCue.Follow, 1f);
            Move(FeedbackTarget.Followers, MotionKind.Bump, arrival, 0.45f, 0.2f);
            AddMoving(arrival, new LandingBurst(scene.Followers, 44f, Props.Blue));
        }

        private void PlayTax(FeedbackScene scene)
        {
            PlaySound(0f, SoundCue.Paper, 1f);
            PlaySound(TaxReceipt.WriteTime, SoundCue.Pencil, 1f);
            PlayHaptic(TaxReceipt.WriteTime, HapticCue.Tick);
            if (ReducedMotion)
            {
                ShowAmount(scene, "Vergi −", 0f, 0f, TextTone.Loss);
                return;
            }

            Add(0f, new TaxReceipt(scene.Purse, WithSign(scene, "−")), false);
            Move(FeedbackTarget.Purse, MotionKind.Sag, TaxReceipt.WriteTime, 0.5f, 5f);
        }

        private void PlayAid(FeedbackScene scene)
        {
            var goods = new FallingGoods(new[] { "elma", "ekmek", "elma" }, scene.StorageTab);
            AddMoving(0f, goods);
            float landing = ReducedMotion ? 0f : goods.Duration;
            PlaySound(landing, SoundCue.Goods, 1f);
            PlaySound(landing, SoundCue.DoorBell, 1f);
            PlayHaptic(landing, HapticCue.Confirm);
            Move(FeedbackTarget.StorageTab, MotionKind.Bump, landing, 0.4f, 0.18f);
        }

        private void PlayBrand(FeedbackScene scene)
        {
            float hit = ReducedMotion ? 0f : BrandCeremony.SealTime;
            Add(0f, new BrandCeremony(scene.Width, scene.Height, scene.Title, ReducedMotion), true);
            PlaySound(hit, SoundCue.Seal, 1f);
            PlayHaptic(hit, HapticCue.Heavy);
            PlaySound(hit + BrandCeremony.HitPause + 0.18f, SoundCue.Fanfare, 1f);
            Move(FeedbackTarget.Screen, MotionKind.Shake, hit + BrandCeremony.HitPause, 0.3f, 5f);
        }

        private void ShowAmount(FeedbackScene scene, string prefix, float start, float travel, TextTone tone)
        {
            if (scene.AmountText.Length > 0)
            {
                // Kese ekranın solundadır; yazı kenardan taşmasın.
                var position = new Point(Math.Max(scene.Purse.X, 74f), scene.Purse.Y + AmountDrop);
                Add(start, new FloatingAmount(WithSign(scene, prefix), position, travel, tone, 1f, ReducedMotion), false);
            }
        }

        private static string WithSign(FeedbackScene scene, string prefix) =>
            scene.AmountText.Length > 0 ? prefix + scene.AmountText : "Zarar";

        private void AddMoving(float delay, StageEffect effect)
        {
            if (!ReducedMotion)
            {
                Add(delay, effect, false);
            }
        }

        private void Add(float delay, StageEffect effect, bool isCeremony) => effects.Add(new ActiveEffect(clock + delay, effect, isCeremony));

        private void Move(FeedbackTarget target, MotionKind kind, float delay, float duration, float strength)
        {
            if (!ReducedMotion)
            {
                motions.Add(new TargetMotion(target, kind, clock + delay, duration, strength));
            }
        }

        private void PlaySound(float delay, SoundCue sound, float pitch) => beats.Add(new Beat(clock + delay, sound, pitch, null));

        private void PlayHaptic(float delay, HapticCue haptic) => beats.Add(new Beat(clock + delay, default, 1f, haptic));

        /// <summary>Sık çalan ses her seferinde biraz farklı perdeden gelir (0,96-1,04); makine gibi tınlamaz.</summary>
        private float Vary() => Maths.Lerp(0.96f, 1.04f, Maths.Hash(++variation, 41));

        private readonly struct ActiveEffect
        {
            public ActiveEffect(float start, StageEffect effect, bool isCeremony)
            {
                Start = start;
                Effect = effect;
                IsCeremony = isCeremony;
            }

            public float Start { get; }

            public StageEffect Effect { get; }

            public bool IsCeremony { get; }
        }

        private readonly struct Beat
        {
            public Beat(float time, SoundCue sound, float pitch, HapticCue? haptic)
            {
                Time = time;
                Sound = sound;
                Pitch = pitch;
                Haptic = haptic;
            }

            public float Time { get; }

            public SoundCue Sound { get; }

            public float Pitch { get; }

            public HapticCue? Haptic { get; }
        }
    }
}
