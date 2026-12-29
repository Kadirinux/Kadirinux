using System;
using System.Collections.Generic;

namespace Yawa.Bazaar.Core
{
    internal readonly struct Box
    {
        public Box(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }
        public float CenterX => X + (Width / 2f);
        public float CenterY => Y + (Height / 2f);
        public float Bottom => Y + Height;
        public float Right => X + Width;

        public bool Has(float x, float y, float slack = 0f) => x >= X - slack && x <= Right + slack && y >= Y - slack && y <= Bottom + slack;
    }

    /// <summary>
    /// Dokunma. Sahne her karede dokunulabilir yerlerini yeniden bildirir; son bildirilen en üsttedir.
    /// Böylece kaybolan bir düğmenin hayaleti kalmaz.
    /// </summary>
    internal sealed class Touch
    {
        private const float SlipSlack = 18f;
        private const float PressSeconds = 0.07f;
        private const float MinSize = 48f;

        private readonly struct Spot
        {
            public Spot(string id, Box box, bool isSticky)
            {
                Id = id;
                Box = box;
                IsSticky = isSticky;
            }

            public string Id { get; }
            public Box Box { get; }

            /// <summary>Parmak kaysa da bırakış sayılır; basılı tutma düğmesi içindir.</summary>
            public bool IsSticky { get; }
        }

        private readonly Dictionary<string, float> presses = new Dictionary<string, float>();
        private readonly List<string> pressKeys = new List<string>();
        private List<Spot> live = new List<Spot>();
        private List<Spot> building = new List<Spot>();
        private Spot? held;
        private string? released;
        private string? clicked;

        /// <summary>Oyuncunun boşluğa da olsa dokunduğu karede doğrudur; konuşmayı ve töreni geçmek içindir.</summary>
        public bool IsTapped { get; private set; }
        private bool hasTap;

        public void Down(float x, float y)
        {
            hasTap = true;
            held = null;
            for (int index = live.Count - 1; index >= 0; index--)
            {
                if (live[index].Box.Has(x, y))
                {
                    held = live[index];
                    presses[live[index].Id] = Math.Max(0.4f, GetPress(live[index].Id));
                    return;
                }
            }
        }

        public void Up(float x, float y)
        {
            if (held is Spot spot && (spot.IsSticky || spot.Box.Has(x, y, SlipSlack)))
            {
                released = spot.Id;
            }

            held = null;
        }

        /// <summary>Telefon çaldı ya da uygulama arkaya gitti: hiçbir şey seçilmiş sayılmaz.</summary>
        public void Cancel()
        {
            held = null;
            released = null;
        }

        public void BeginFrame(float seconds)
        {
            clicked = released;
            released = null;
            IsTapped = hasTap;
            hasTap = false;
            building.Clear();
            pressKeys.Clear();
            pressKeys.AddRange(presses.Keys);
            foreach (string id in pressKeys)
            {
                float target = IsHeld(id) ? 1f : 0f, step = seconds / PressSeconds;
                float value = presses[id] < target ? Math.Min(target, presses[id] + step) : Math.Max(target, presses[id] - step);
                if (value <= 0f && target <= 0f)
                {
                    presses.Remove(id);
                }
                else
                {
                    presses[id] = value;
                }
            }
        }

        public void EndFrame() => (live, building) = (building, live);

        /// <summary>Bu karede dokunulabilir yer bildirir; dokunulup bırakıldıysa doğru döner.</summary>
        public bool Add(string id, Box box, bool isSticky = false)
        {
            float growX = Math.Max(0f, MinSize - box.Width) / 2f, growY = Math.Max(0f, MinSize - box.Height) / 2f;
            building.Add(new Spot(id, new Box(box.X - growX, box.Y - growY, box.Width + (growX * 2f), box.Height + (growY * 2f)), isSticky));
            if (clicked != id)
            {
                return false;
            }

            clicked = null;
            return true;
        }

        /// <summary>Açık pencerenin ya da geçişin altındaki yerleri örter.</summary>
        public void Block() => Add("block", new Box(-1000f, -1000f, 4000f, 4000f));

        /// <summary>Son karede bildirilen yer; yapay oyuncu düğmeyi böyle bulur.</summary>
        public Box? Find(string id)
        {
            foreach (Spot spot in live)
            {
                if (spot.Id == id)
                {
                    return spot.Box;
                }
            }

            return null;
        }

        public bool IsHeld(string id) => held?.Id == id;

        /// <summary>0 serbest, 1 dibine kadar basılı.</summary>
        public float GetPress(string id) => presses.TryGetValue(id, out float press) ? press : 0f;
    }
}
