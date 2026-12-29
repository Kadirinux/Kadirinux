using System;
using System.Collections.Generic;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Uçan para, konfeti, haykıran yazı ve sarsıntı. Ödül büyüdükçe ışık, boyut ve süre de büyür.</summary>
    internal sealed class Juice
    {
        private const int MaxFlyingCoins = 14;

        private sealed class Flight
        {
            public float Start;
            public float Seconds;
            public Point From;
            public Point To;
            public float Arc;
            public float Size;
            public Action<Painter, float, float, float>? Draw;
            public Action? Landed;
        }

        private readonly struct Scrap
        {
            public Scrap(float start, Point at, Point speed, Ink color, float spin)
            {
                Start = start;
                At = at;
                Speed = speed;
                Color = color;
                Spin = spin;
            }

            public float Start { get; }
            public Point At { get; }
            public Point Speed { get; }
            public Ink Color { get; }
            public float Spin { get; }
        }

        private static readonly Ink[] Festive = { Paint.Pomegranate, Paint.Turmeric, Paint.Leaf, Paint.White, Paint.NavyLight };

        private readonly List<Flight> flights = new List<Flight>();
        private readonly List<Scrap> scraps = new List<Scrap>();
        private readonly Action<SoundCue, float, float> sound;
        private string shout = string.Empty;
        private Ink shoutFace;
        private Point shoutAt;
        private float shoutStart = -10f;
        private float shoutSize;
        private bool hasRays;
        private float shakeStart = -10f;
        private float shakePower;
        private float time;
        private int seed;

        public Juice(Action<SoundCue, float, float> sound)
        {
            this.sound = sound;
        }

        public bool ReducedMotion { get; set; }
        private const float ShoutSeconds = 1.25f;
        private const float ScrapSeconds = 1.6f;

        public void Update(float seconds)
        {
            time += seconds;
            for (int index = flights.Count - 1; index >= 0; index--)
            {
                Flight flight = flights[index];
                if (time >= flight.Start + flight.Seconds)
                {
                    flights.RemoveAt(index);
                    flight.Landed?.Invoke();
                }
            }

            scraps.RemoveAll(scrap => time - scrap.Start > ScrapSeconds);
        }

        public void Clear()
        {
            flights.Clear();
            scraps.Clear();
            shoutStart = -10f;
        }

        public void Fly(Point from, Point to, float seconds, float size, Action<Painter, float, float, float> draw, Action? landed = null, float delay = 0f, float arc = 70f) =>
            flights.Add(new Flight { Start = time + delay, Seconds = seconds, From = from, To = to, Arc = arc, Size = size, Draw = draw, Landed = landed });

        /// <summary>Paralar teker teker keseye düşer; her biri biraz daha tiz çınlar.</summary>
        public void Coins(Point from, Point to, int amount, Action<int> landed)
        {
            int count = Math.Max(1, Math.Min(MaxFlyingCoins, 3 + (amount / 12)));
            for (int index = 0; index < count; index++)
            {
                int share = (amount * (index + 1) / count) - (amount * index / count), order = index;
                float spin = index * 0.7f;
                Fly(from + new Point((Maths.Hash(5, seed) - 0.5f) * 50f, (Maths.Hash(9, seed++) - 0.5f) * 30f), to, 0.42f, 11f,
                    (p, x, y, size) => EffectPlayer.Coin(p, x, y, size, Maths.Cos((time * 12f) + spin)), () =>
                    {
                        landed(share);
                        sound(SoundCue.CoinTick, 0.9f + (order * 0.05f), 0.7f);
                    }, index * 0.055f, 60f + (order % 3 * 24f));
            }
        }

        public void Confetti(Point at, int count, float power = 1f)
        {
            if (ReducedMotion)
            {
                return;
            }

            for (int index = 0; index < count; index++)
            {
                float angle = -1.57f + ((Maths.Hash(3, seed) - 0.5f) * 2.6f), speed = (180f + (Maths.Hash(7, seed) * 260f)) * power;
                scraps.Add(new Scrap(time, at, new Point(Maths.Cos(angle) * speed, Maths.Sin(angle) * speed), Festive[index % Festive.Length], Maths.Hash(11, seed) * 12f));
                seed++;
            }
        }

        public void Shout(string text, Point at, float size, Ink face, bool rays = false)
        {
            shout = text;
            shoutAt = at;
            shoutSize = Lettering.Sign.Fit(text, size, 320f);
            shoutFace = face;
            shoutStart = time;
            hasRays = rays;
        }

        public void Shake(float power)
        {
            if (!ReducedMotion)
            {
                shakeStart = time;
                shakePower = power;
            }
        }

        public Point ShakeOffset
        {
            get
            {
                float age = time - shakeStart, left = Math.Max(0f, 1f - (age / 0.32f)) * shakePower;
                return new Point(Maths.Sin(age * 71f) * left, Maths.Cos(age * 57f) * left * 0.6f);
            }
        }

        /// <summary>Müşterinin arkasında duran ışık demeti; yalnızca büyük anlarda.</summary>
        public void DrawRays(Painter p)
        {
            float age = time - shoutStart;
            if (hasRays && age < ShoutSeconds)
            {
                Rays(p, shoutAt.X, shoutAt.Y, 800f, Paint.TurmericLight.Fade(0.75f * Math.Min(1f, (ShoutSeconds - age) * 3f)), ReducedMotion ? 0f : time * 0.5f);
            }
        }

        public static void Rays(Painter p, float x, float y, float radius, Ink color, float turn)
        {
            const int Count = 12;
            for (int index = 0; index < Count; index++)
            {
                float angle = turn + (index * Maths.Tau / Count);
                p.Begin().To(x, y).To(x + (Maths.Cos(angle - 0.12f) * radius), y + (Maths.Sin(angle - 0.12f) * radius))
                    .To(x + (Maths.Cos(angle + 0.12f) * radius), y + (Maths.Sin(angle + 0.12f) * radius)).Fill(color);
            }
        }

        public void Draw(Painter p)
        {
            foreach (Scrap scrap in scraps)
            {
                float age = time - scrap.Start, x = scrap.At.X + (scrap.Speed.X * age * (1f - (age * 0.25f))), y = scrap.At.Y + (scrap.Speed.Y * age) + (420f * age * age);
                float flip = Maths.Cos((age * 9f) + scrap.Spin);
                p.Push().Move(x, y).Turn(scrap.Spin + (age * 3f)).Scale(1f, Math.Abs(flip) < 0.15f ? 0.15f : flip);
                p.Begin().To(-6f, -4f).To(6f, -4f).To(6f, 4f).To(-6f, 4f).Fill(scrap.Color.Fade(Math.Min(1f, (ScrapSeconds - age) * 3f)));
                p.Pop();
            }

            foreach (Flight flight in flights)
            {
                float t = (time - flight.Start) / flight.Seconds;
                if (t < 0f)
                {
                    continue;
                }

                float eased = t * t * (3f - (2f * t));
                Point at = Point.Lerp(flight.From, flight.To, eased);
                flight.Draw?.Invoke(p, at.X, at.Y - (Maths.Sin(t * 3.14f) * flight.Arc), flight.Size * (1f + (Maths.Sin(t * 3.14f) * 0.25f)));
            }

            DrawShout(p);
        }

        private void DrawShout(Painter p)
        {
            float age = time - shoutStart;
            if (age >= ShoutSeconds)
            {
                return;
            }

            // Büyük gelir, çarpar, durur; sonra yukarı kaçar.
            float grow = ReducedMotion ? 1f : age < 0.12f ? Maths.Lerp(1.9f, 0.92f, age / 0.12f) : Maths.Lerp(0.92f, 1f, Maths.Smooth((age - 0.12f) / 0.12f));
            float leave = Maths.Smooth((age - ShoutSeconds + 0.2f) / 0.2f);
            p.Push().Move(shoutAt.X, shoutAt.Y - (leave * 40f)).Turn(-0.06f).Scale(grow * (1f - leave), grow * (1f - leave));
            Lettering.Sign.DrawBold(p, shout, 0f, shoutSize * 0.3f, shoutSize, shoutFace, Paint.Line, Align.Center, 0.1f);
            p.Pop();
        }
    }
}
