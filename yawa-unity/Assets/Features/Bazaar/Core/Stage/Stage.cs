using System;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Sahnelerin ortak kullandığı her şey: ölçüler, dokunma, ses, efekt ve oyuncunun profili.</summary>
    internal sealed class Stage
    {
        public const float Width = 360f;
        private const float AwningDepth = 34f;

        private float purseBump;
        private float shownMoney;

        public Stage(Profile profile, bool reducedMotion)
        {
            Profile = profile;
            ReducedMotion = reducedMotion;
            Juice = new Juice(Sound) { ReducedMotion = reducedMotion };
        }

        public event Action<SoundCue, float, float>? SoundRequested;
        public event Action<HapticCue>? HapticRequested;
        public event Action? SaveRequested;
        public event Action<IScene>? SceneRequested;

        public Profile Profile { get; set; }
        /// <summary>Müşterilerin önünde kalan her şeyin katmanı.</summary>
        public Painter Desk { get; } = new Painter();
        public Touch Touch { get; } = new Touch();
        public Juice Juice { get; }
        public bool ReducedMotion { get; }
        public float Time { get; private set; }
        public float FrameSeconds { get; private set; }
        public float Height { get; set; } = 780f;
        public float SafeTop { get; set; }
        public float SafeBottom { get; set; }

        /// <summary>1970'ten beri geçen gün; günün yarışı bu sayıyı tohum olarak kullanır.</summary>
        public int Today { get; set; }

        /// <summary>Üstteki tentenin ve ondan asılan göstergelerin bittiği yer.</summary>
        public float AwningBottom => SafeTop + AwningDepth;
        public float HudBottom => AwningBottom + 50f;

        /// <summary>Tezgâh tahtasının üst kenarı.</summary>
        public float Counter => Math.Max(HudBottom + 250f, (Height * 0.555f));
        public float Bottom => Height - SafeBottom - 14f;
        public float PurseBump => purseBump;
        public int ShownMoney => (int)Math.Round(shownMoney);

        public void Update(float seconds)
        {
            Time += seconds;
            FrameSeconds = seconds;
            purseBump = Math.Max(0f, purseBump - (seconds * 5f));
            Juice.Update(seconds);
        }

        /// <summary>Kesedeki sayı, paralar havada uçarken gerçeğin gerisinden gelir.</summary>
        public void AddShownMoney(int amount)
        {
            shownMoney += amount;
            purseBump = 1f;
        }

        public void SettleMoney(int money, float seconds) =>
            shownMoney = Math.Abs(money - shownMoney) < 0.6f ? money : Maths.Lerp(shownMoney, money, Math.Min(1f, seconds * 9f));

        public void SnapMoney(int money) => shownMoney = money;

        public Point Purse => new Point(38f, AwningBottom + 18f);

        public void Sound(SoundCue cue, float pitch = 1f, float volume = 1f) => SoundRequested?.Invoke(cue, pitch, volume);
        public void Sound(SoundCue cue) => Sound(cue, 1f, 1f);
        public void Haptic(HapticCue cue) => HapticRequested?.Invoke(cue);
        public void Save() => SaveRequested?.Invoke();
        public void Go(IScene scene) => SceneRequested?.Invoke(scene);
    }

    internal interface IScene
    {
        /// <summary>Değişmeyen arka planın anahtarı; aynı kaldıkça yeniden çizilmez.</summary>
        string BackKey { get; }

        /// <summary>Sahnenin müziği ne kadar gergin olmalı (0-1).</summary>
        float Heat { get; }
        void DrawBack(Painter p);
        void Update(float seconds);
        void Draw(Painter p);

        /// <summary>Telefonun geri tuşu. Sahne kendisi ele almadıysa yanlış döner ve oyun arka plana gider.</summary>
        bool Back();
    }
}
