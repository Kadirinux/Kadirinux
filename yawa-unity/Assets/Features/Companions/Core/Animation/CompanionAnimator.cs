using System;

namespace Yawa.Companions.Core
{
    /// <summary>
    /// Bekleme, tepki, konuşma ve göz kırpma katmanlarını tek pozda birleştirir. Her geçiş o anki
    /// görüntüden başladığı için bir tepki yarıda kesilse bile karakter zıplama yapmaz.
    /// </summary>
    public sealed class CompanionAnimator
    {
        private const float BlendSeconds = 0.13f;
        private const float BlinkHalfSeconds = 0.075f;
        private const float FirstFidgetDelay = 7f;
        private const float SleepAfterSeconds = 45f;

        private readonly CharacterDefinition _definition;
        private readonly Pose _target = new Pose();
        private readonly Pose _blendFrom = new Pose();
        private readonly Spring _earSpring = new Spring(210f, 15f);
        private readonly Spring _tailSpring = new Spring(80f, 9f);
        private readonly Spring _charmSpring = new Spring(130f, 9f);
        private readonly int _seed;

        private Clip _clip;
        private float _clipTime;
        private float _blendTime = BlendSeconds;
        private float _time;
        private float _nextBlink = 1.4f;
        private float _blinkTime = -1f;
        private int _blinkIndex;
        private float _nextFidget = FirstFidgetDelay;
        private float _lastY;
        private float _lastX;
        private float _lastActivity;
        private float _lookX;
        private float _lookY;
        private float _lookUntil = -1f;
        private float _lookWeight;

        public Pose Pose { get; } = new Pose();
        public EffectPlayer Effects { get; } = new EffectPlayer();
        public float Time => _time;

        /// <summary>Oynayan tepkinin süresi; sahip olduğu nesneyi (ör. yazı tura) canlandırmak için.</summary>
        public float ClipTime => _clip == null ? 0f : _clipTime;
        public bool IsPlaying => _clip != null;
        public bool IsLooping => _clip != null && _clip.Loops;
        public bool IsAsleep { get; private set; }

        /// <summary>Kulak, kuyruk ve kese gibi geç kalan parçaların sapması.</summary>
        public float EarLag => _earSpring.Value;
        public float TailLag => _tailSpring.Value;
        public float CharmLag => _charmSpring.Value;

        /// <summary>Konuşurken diyalog katmanının verdiği ağız biçimi.</summary>
        public Viseme Speech { get; set; }

        /// <summary>Sistemde "hareketi azalt" açıksa zıplama ve saçılan nesneler kapatılır.</summary>
        public bool ReducedMotion { get; set; }

        public CompanionAnimator(CharacterDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _seed = (int)definition.Id * 31 + 7;
        }

        /// <summary>Oyuncu ekrana dokundu: uyku sayacını sıfırlar, uyuyorsa irkilerek uyandırır.</summary>
        public void NotifyActivity()
        {
            _lastActivity = _time;
            if (IsAsleep) Play(Reaction.WakeUp);
        }

        /// <summary>Gözleri verilen yöne çevirir (-1..1). Süre dolunca kendi bakışına döner.</summary>
        public void LookAt(float x, float y, float seconds = 1.2f)
        {
            _lookX = Maths.Clamp(x, -1f, 1f);
            _lookY = Maths.Clamp(y, -1f, 1f);
            _lookUntil = _time + seconds;
        }

        public void Play(Reaction reaction)
        {
            IsAsleep = reaction == Reaction.Sleep;
            if (!IsAsleep) _lastActivity = _time;
            Begin(ClipLibrary.Get(reaction));
            if (ReducedMotion) return;
            foreach (Clip.EffectCue cue in _clip.Effects) Effects.Schedule(cue.Kind, _time + cue.Time);
        }

        /// <summary>Yumuşatmayı atlayıp klibin ilk karesine geçer; sahneye girişte gerekir.</summary>
        public void SnapToClip()
        {
            _blendTime = BlendSeconds;
            Pose.Reset();
            _clip?.Apply(Pose, _clipTime);
            _lastY = Pose[Channel.Y];
        }

        /// <summary>Döngülü bir pozu (ör. işaret etme) bitirip beklemeye döner.</summary>
        public void Rest()
        {
            IsAsleep = false;
            Begin(null);
        }

        private void Begin(Clip clip)
        {
            _blendFrom.CopyFrom(Pose);
            _blendTime = 0f;
            _clip = clip;
            _clipTime = 0f;
            _nextFidget = _time + FirstFidgetDelay + Maths.Hash(_seed, (int)(_time * 10f)) * 7f;
        }

        public void Update(float deltaTime)
        {
            deltaTime = Maths.Clamp(deltaTime, 0f, 0.1f);
            _time += deltaTime;
            AdvanceClip(deltaTime);

            _target.Reset();
            ApplyIdle(_target, deltaTime);
            _clip?.Apply(_target, _clipTime);
            if (ReducedMotion) Calm(_target);

            _blendTime += deltaTime;
            float blend = Maths.Smooth(_blendTime / BlendSeconds);
            Pose.CopyFrom(_blendFrom);
            Pose.BlendTowards(_target, blend);

            ApplySpeech(Pose);
            ApplyBlink(Pose);
            UpdateFollowThrough(deltaTime);
            Effects.Update(_time);
        }

        private void AdvanceClip(float deltaTime)
        {
            if (_clip != null)
            {
                _clipTime += deltaTime;
                if (!_clip.Loops && _clipTime >= _clip.Duration) Begin(null);
            }
            else if (_time - _lastActivity > SleepAfterSeconds && Speech.Open < 0.01f)
            {
                Play(Reaction.Sleep);
            }
            else if (_time >= _nextFidget && Speech.Open < 0.01f)
            {
                float lastActivity = _lastActivity;
                Play(_definition.Fidget);
                _lastActivity = lastActivity; // Kendi kıpırtısı uyku sayacını sıfırlamasın.
            }
        }

        /// <summary>Nefes, ağırlık aktarma ve bakış sıçramaları. Karakter hiçbir karede donuk kalmaz.</summary>
        private void ApplyIdle(Pose pose, float deltaTime)
        {
            float speed = _definition.Energy;
            float breath = Maths.Sin(_time * 2.1f * speed + _seed);
            pose[Channel.Squash] += breath * 0.014f;
            pose[Channel.HeadY] += breath * 1.6f;
            pose[Channel.Lean] += Maths.Sin(_time * 0.8f * speed + _seed) * 0.014f;
            pose[Channel.HeadTilt] += Maths.Noise(_time * 0.45f * speed, _seed) * 0.05f;
            pose[Channel.LeftHandY] += Maths.Sin(_time * 2.1f * speed + _seed - 0.6f) * 0.012f;
            pose[Channel.RightHandY] += Maths.Sin(_time * 2.1f * speed + _seed - 0.9f) * 0.012f;
            pose[Channel.EyeOpen] = _definition.RestingEyeOpen;

            // Gözler sürüklenmez, noktadan noktaya sıçrar: her aralıkta yeni hedef, ilk 0,06 sn'de geçiş.
            float slot = _time / 1.9f;
            int index = (int)slot;
            float jump = Maths.Smooth((slot - index) * 1.9f / 0.06f);
            pose[Channel.GazeX] = Maths.Lerp(GazeTarget(index - 1, 0), GazeTarget(index, 0), jump);
            pose[Channel.GazeY] = Maths.Lerp(GazeTarget(index - 1, 1), GazeTarget(index, 1), jump) * 0.6f;

            const float LookSeconds = 0.12f;
            float step = deltaTime / LookSeconds;
            _lookWeight = Maths.Clamp(_lookWeight + (_time < _lookUntil ? step : -step));
            float look = Maths.Smooth(_lookWeight);
            pose[Channel.GazeX] = Maths.Lerp(pose[Channel.GazeX], _lookX, look);
            pose[Channel.GazeY] = Maths.Lerp(pose[Channel.GazeY], _lookY, look);
            pose[Channel.Yaw] += _lookX * 0.45f * look;
        }

        /// <summary>Zamanın yarısından fazlasında oyuncuya, kalanında çevreye bakar.</summary>
        private float GazeTarget(int index, int axis)
        {
            if (Maths.Hash(_seed + 5, index) < 0.55f) return 0f;
            return (Maths.Hash(_seed + 11 + axis, index) * 2f - 1f) * 0.7f;
        }

        private void ApplySpeech(Pose pose)
        {
            if (Speech.Open < 0.01f && Math.Abs(Speech.Wide) < 0.01f) return;
            pose[Channel.Mouth] = Math.Max(pose[Channel.Mouth] * 0.4f, Speech.Open);
            pose[Channel.MouthWide] = Speech.Wide;
            pose[Channel.HeadY] += Speech.Open * 3.5f;
            pose[Channel.HeadTilt] += Maths.Sin(_time * 5.2f) * 0.03f * Speech.Open;
            pose[Channel.BrowRaise] += Speech.Open * 0.3f;
        }

        private void ApplyBlink(Pose pose)
        {
            if (_blinkTime < 0f && _time >= _nextBlink) _blinkTime = _time;
            if (_blinkTime < 0f) return;
            float phase = _time - _blinkTime;
            if (phase >= BlinkHalfSeconds * 2f)
            {
                _blinkTime = -1f;
                _blinkIndex++;
                // Beşte bir ihtimalle peş peşe iki kez kırpar; düzenli aralık makine gibi görünür.
                bool isDouble = Maths.Hash(_seed + 3, _blinkIndex) < 0.2f;
                _nextBlink = _time + (isDouble ? 0.12f : 1.8f + Maths.Hash(_seed, _blinkIndex) * 3.2f);
                return;
            }

            float closed = 1f - Math.Abs(phase / BlinkHalfSeconds - 1f);
            pose[Channel.EyeOpen] *= 1f - closed;
        }

        private void UpdateFollowThrough(float deltaTime)
        {
            float y = Pose[Channel.Y] + Pose[Channel.HeadY], x = Pose[Channel.X] + Pose[Channel.HeadX] + Pose[Channel.Lean] * 200f;
            float invDelta = deltaTime > 1e-4f ? 1f / deltaTime : 0f;
            float velocityY = Maths.Clamp((y - _lastY) * invDelta / 600f, -1.4f, 1.4f);
            float velocityX = Maths.Clamp((x - _lastX) * invDelta / 600f, -1.4f, 1.4f);
            _lastY = y;
            _lastX = x;
            _earSpring.Update(Pose[Channel.Ears] * 0.5f + velocityY, deltaTime);
            float wag = Maths.Sin(_time * 11f) * 0.5f * Pose[Channel.Tail] + Maths.Sin(_time * 1.5f * _definition.Energy) * 0.18f;
            _tailSpring.Update(wag - velocityX + velocityY * 0.5f, deltaTime);
            _charmSpring.Update(-velocityX * 1.3f + Pose[Channel.Lean] * -0.6f, deltaTime);
        }

        private static void Calm(Pose pose)
        {
            pose[Channel.Shake] = 0f;
            pose[Channel.Squash] *= 0.3f;
            // Girişte aşağıdan yükselme kalır, zıplama kalkar.
            if (pose[Channel.Y] < 0f) pose[Channel.Y] = 0f;
        }
    }
}
