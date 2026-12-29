using System;

namespace Yawa.Companions.Core
{
    /// <summary>Bir karakterin hareket ettirilebilen her kolu. Klipler bu kolları anahtar karelerle sürer.</summary>
    public enum Channel
    {
        X, Y, Lean, Squash, Shake,
        HeadX, HeadY, HeadTilt, Yaw,
        EyeOpen, EyeHappy, EyeCoin, Squint, GazeX, GazeY,
        BrowRaise, BrowAngle, Smile, Mouth, MouthWide,
        LeftHandX, LeftHandY, RightHandX, RightHandY,
        Ears, Tail, Cheeks, Blush, Tuck, Prop,
        Count
    }

    /// <summary>
    /// Kol değerlerinin anlık görüntüsü. El konumları gövdeye göredir: X=1 gövde kenarı,
    /// Y=0 yer, Y=1 başın tepesi. Böylece aynı klip farklı boydaki karakterlerde çalışır.
    /// </summary>
    public sealed class Pose
    {
        private readonly float[] _values = new float[(int)Channel.Count];

        public Pose() => Reset();

        public float this[Channel channel]
        {
            get => _values[(int)channel];
            set => _values[(int)channel] = value;
        }

        public void Reset()
        {
            Array.Clear(_values, 0, _values.Length);
            this[Channel.EyeOpen] = 1f;
            this[Channel.Smile] = 0.35f;
            this[Channel.LeftHandX] = -1.02f;
            this[Channel.LeftHandY] = 0.2f;
            this[Channel.RightHandX] = 1.02f;
            this[Channel.RightHandY] = 0.2f;
        }

        public void CopyFrom(Pose other) => Array.Copy(other._values, _values, _values.Length);

        /// <summary>Bu pozu verilen poza doğru t oranında yaklaştırır.</summary>
        public void BlendTowards(Pose target, float t)
        {
            for (int i = 0; i < _values.Length; i++) _values[i] += (target._values[i] - _values[i]) * t;
        }
    }

    /// <summary>Yaylı takip. Kulak, kuyruk ve kese gibi parçaların gövdeden geç kalmasını sağlar.</summary>
    public sealed class Spring
    {
        // Sabit alt adım, kare hızı düşse de yayın patlamasını engeller.
        private const float Step = 1f / 120f;
        private readonly float _stiffness;
        private readonly float _damping;

        public float Value { get; private set; }
        public float Velocity { get; private set; }

        public Spring(float stiffness, float damping)
        {
            _stiffness = stiffness;
            _damping = damping;
        }

        public void Update(float target, float deltaTime)
        {
            for (float left = deltaTime; left > 1e-5f; left -= Step)
            {
                float dt = Math.Min(left, Step);
                Velocity += ((target - Value) * _stiffness - Velocity * _damping) * dt;
                Value += Velocity * dt;
            }
        }
    }
}
