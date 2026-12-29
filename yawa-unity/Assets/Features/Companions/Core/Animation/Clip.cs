using System;
using System.Collections.Generic;

namespace Yawa.Companions.Core
{
    /// <summary>Klip oynarken karakterin çevresine saçılan küçük nesneler.</summary>
    public enum EffectKind { None, Coins, CoinsLost, Hearts, Confetti, Sweat, Alert, Paper, Smoke, Stars, FollowerBadge }

    /// <summary>
    /// Anahtar karelerden oluşan tek seferlik ya da döngülü hareket. Klipte adı geçmeyen kollar
    /// bekleme hareketinde kalır; bu yüzden karakter tepki verirken de nefes alır.
    /// </summary>
    public sealed class Clip
    {
        private readonly struct Key
        {
            public readonly float Time;
            public readonly float Value;

            public Key(float time, float value)
            {
                Time = time;
                Value = value;
            }
        }

        public readonly struct EffectCue
        {
            public readonly float Time;
            public readonly EffectKind Kind;

            public EffectCue(float time, EffectKind kind)
            {
                Time = time;
                Kind = kind;
            }
        }

        private readonly Dictionary<Channel, Key[]> _tracks = new Dictionary<Channel, Key[]>();
        private readonly List<EffectCue> _effects = new List<EffectCue>();

        public string Name { get; }
        public float Duration { get; }
        public bool Loops { get; }
        public IReadOnlyList<EffectCue> Effects => _effects;

        public Clip(string name, float duration, bool loops = false)
        {
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            Name = name;
            Duration = duration;
            Loops = loops;
        }

        /// <summary>Sırayla (zaman, değer) çiftleri ekler.</summary>
        public Clip Keys(Channel channel, params float[] timesAndValues)
        {
            if (timesAndValues.Length == 0 || timesAndValues.Length % 2 != 0)
                throw new ArgumentException("Anahtar kareler (zaman, değer) çiftleri olmalı.", nameof(timesAndValues));
            var keys = new Key[timesAndValues.Length / 2];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = new Key(timesAndValues[i * 2], timesAndValues[i * 2 + 1]);
                if (i > 0 && keys[i].Time <= keys[i - 1].Time)
                    throw new ArgumentException($"{Name}/{channel}: zamanlar artmalı.", nameof(timesAndValues));
            }

            _tracks[channel] = keys;
            return this;
        }

        /// <summary>Kolu klip boyunca tek değerde tutar.</summary>
        public Clip Hold(Channel channel, float value) => Keys(channel, 0f, value);

        public Clip Effect(float time, EffectKind kind)
        {
            _effects.Add(new EffectCue(time, kind));
            return this;
        }

        public void Apply(Pose pose, float time)
        {
            if (Loops) time %= Duration;
            foreach (KeyValuePair<Channel, Key[]> track in _tracks) pose[track.Key] = Sample(track.Value, time);
        }

        private static float Sample(Key[] keys, float time)
        {
            if (time <= keys[0].Time) return keys[0].Value;
            for (int i = 1; i < keys.Length; i++)
            {
                if (time >= keys[i].Time) continue;
                float t = (time - keys[i - 1].Time) / (keys[i].Time - keys[i - 1].Time);
                return Maths.Lerp(keys[i - 1].Value, keys[i].Value, Maths.Smooth(t));
            }

            return keys[keys.Length - 1].Value;
        }
    }
}
