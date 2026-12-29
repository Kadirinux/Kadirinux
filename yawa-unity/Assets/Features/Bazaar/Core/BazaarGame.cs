using System;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Oyunun tamamı. Ev sahibi (Unity ya da tarayıcı) yalnızca zamanı ve dokunuşu verir; üçgenleri çizer,
    /// istenen sesi çalar, kaydı saklar. Çizim uzayı 360 birim enindedir.
    /// </summary>
    public sealed class BazaarGame
    {
        public const float Width = Stage.Width;
        private const float MaxStep = 0.05f;
        private const float ShutterSeconds = 0.24f;

        private readonly Stage stage;
        private readonly Music music;
        private IScene scene;
        private IScene? next;
        private float shutter;
        private string backKey = string.Empty;
        private float frameSeconds;
        private bool isAwake;

        public BazaarGame(string? save, bool reducedMotion, int today)
        {
            stage = new Stage(Profile.Read(save), reducedMotion) { Today = today };
            stage.SceneRequested += Change;
            stage.SaveRequested += () => SaveRequested?.Invoke(stage.Profile.Write());
            stage.SoundRequested += (cue, pitch, volume) =>
            {
                if (!stage.Profile.IsSoundOff)
                {
                    SoundRequested?.Invoke(cue, pitch, volume);
                }
            };
            stage.HapticRequested += cue => HapticRequested?.Invoke(cue);
            music = new Music(stage.Sound);
            scene = new TitleScene(stage);
        }

        /// <summary>Ses, perde çarpanı ve ses düzeyi.</summary>
        public event Action<SoundCue, float, float>? SoundRequested;
        public event Action<HapticCue>? HapticRequested;
        public event Action<string>? SaveRequested;

        /// <summary>Seyrek değişen arka plan. <see cref="PaintBack"/> doğru dönünce yeniden yüklenir.</summary>
        public Painter BackLayer { get; } = new Painter();
        public Painter FrontLayer { get; } = new Painter();
        public Painter DeskLayer => stage.Desk;
        public Painter TopLayer { get; } = new Painter();

        internal Stage Stage => stage;
        internal IScene Scene => scene;

        /// <param name="height">360 birim ene göre ekran boyu.</param>
        /// <param name="pixelSize">Bir ekran pikselinin birim karşılığı.</param>
        public void Resize(float height, float safeTop, float safeBottom, float pixelSize)
        {
            stage.Height = height;
            stage.SafeTop = safeTop;
            stage.SafeBottom = safeBottom;
            BackLayer.PixelSize = FrontLayer.PixelSize = DeskLayer.PixelSize = TopLayer.PixelSize = pixelSize;
            backKey = string.Empty;
        }

        public void PointerDown(float x, float y)
        {
            isAwake = true;
            if (next == null)
            {
                stage.Touch.Down(x, y);
            }
        }

        public void PointerUp(float x, float y) => stage.Touch.Up(x, y);
        public void PointerCancel() => stage.Touch.Cancel();

        /// <returns>Yanlışsa oyun geri tuşunu kullanmadı; ev sahibi uygulamayı arka plana alabilir.</returns>
        public bool Back() => next != null || scene.Back();

        private void Change(IScene wanted)
        {
            next = wanted;
            stage.Touch.Cancel();
            stage.Sound(SoundCue.Shutter, 1f, 0.7f);
        }

        public void Update(float seconds)
        {
            seconds = Math.Max(0f, Math.Min(MaxStep, seconds));
            frameSeconds = seconds;
            stage.Update(seconds);
            // Tarayıcı ve telefon, ilk dokunuştan önce müziğe izin vermez; notalar boşa birikmesin.
            if (isAwake)
            {
                music.Heat = scene.Heat;
                music.HasDrums = scene is SellScene || scene is TitleScene;
                music.Update(seconds);
            }

            if (next != null)
            {
                shutter += seconds / ShutterSeconds;
                if (shutter >= 1.25f)
                {
                    scene = next;
                    next = null;
                    shutter = 1f;
                    stage.Juice.Clear();
                }

                return;
            }

            shutter = Math.Max(0f, shutter - (seconds / ShutterSeconds));
            scene.Update(seconds);
        }

        /// <returns>Arka plan bu karede yeniden çizildiyse doğru.</returns>
        public bool Paint()
        {
            bool isBackNew = backKey != scene.BackKey;
            if (isBackNew)
            {
                backKey = scene.BackKey;
                BackLayer.Clear();
                scene.DrawBack(BackLayer);
            }

            stage.Touch.BeginFrame(frameSeconds);
            FrontLayer.Clear();
            DeskLayer.Clear();
            scene.Draw(FrontLayer);
            TopLayer.Clear();
            stage.Juice.Draw(TopLayer);
            float closed = Math.Min(1f, shutter);
            Kit.Shutter(TopLayer, stage.Height, next != null ? closed * closed : Maths.Smooth(closed));
            stage.Touch.EndFrame();
            return isBackNew;
        }
    }
}
