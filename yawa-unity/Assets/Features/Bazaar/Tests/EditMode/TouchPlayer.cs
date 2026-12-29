using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Bazaar.Core;
using Yawa.Companions.Core;

namespace Yawa.Bazaar.Tests
{
    /// <summary>
    /// Oyunu yalnızca dokunarak oynayan yapay oyuncu: kuralları çağırmaz, düğmelere basar. Hem testler
    /// hem de ekran karesi çeken araç bunu kullanır.
    /// </summary>
    internal class TouchPlayer
    {
        private const float Frame = 1f / 60f;

        private readonly Dice dice;
        private readonly float aim;
        private readonly float spread;

        public TouchPlayer(string? save, float height, float aim = 0.93f, float spread = 0.03f, uint seed = 9)
        {
            Height = height;
            this.aim = aim;
            this.spread = spread;
            dice = new Dice(seed);
            Game = new BazaarGame(save, false, 20816);
            Game.Resize(height, 0f, 0f, 0.5f);
            Game.SaveRequested += text => Save = text;
            Run(0.8f);
        }

        public BazaarGame Game { get; }
        public float Height { get; }
        public string Save { get; private set; } = string.Empty;
        public int MostVertices { get; private set; }

        /// <summary>Yeni bir an görülünce çağrılır.</summary>
        public Action<string>? Noticed { get; set; }
        private readonly HashSet<string> noticed = new HashSet<string>();

        private void Notice(string name)
        {
            if (noticed.Add(name))
            {
                Noticed?.Invoke(name);
            }
        }

        public void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                Game.Update(Frame);
                Game.Paint();
                foreach (Painter layer in new[] { Game.BackLayer, Game.FrontLayer, Game.DeskLayer, Game.TopLayer })
                {
                    MostVertices = Math.Max(MostVertices, layer.VertexCount);
                }
            }
        }

        public void Tap(float x, float y, float wait = 0.3f)
        {
            Game.PointerDown(x, y);
            Run(0.05f);
            Game.PointerUp(x, y);
            Run(wait);
        }

        public bool TapOn(string id, float wait = 0.3f)
        {
            if (!(Game.Stage.Touch.Find(id) is Box box))
            {
                return false;
            }

            Tap(box.CenterX, box.CenterY, wait);
            return true;
        }

        /// <summary>Verilen koşul sağlanana ya da süre bitene dek oynar.</summary>
        public void PlayUntil(Func<bool> isDone, float maxSeconds = 1500f)
        {
            float start = Game.Stage.Time;
            while (!isDone())
            {
                if (Game.Stage.Time - start > maxSeconds)
                {
                    throw new InvalidOperationException($"Oyun {Game.Scene.GetType().Name} ekranında ilerlemiyor.");
                }

                Act();
            }
        }

        private void Act()
        {
            switch (Game.Scene)
            {
                case TitleScene _:
                    TapOn("play", 0.8f);
                    break;
                case StreetScene _:
                    Notice("semt");
                    string street = "street" + dice.Pick(3);
                    TapOn(Game.Stage.Touch.Find(street) != null ? street : "street0", 0.8f);
                    break;
                case StockScene _:
                    Stock();
                    break;
                case SellScene sell:
                    Sell(sell);
                    break;
                case CharmScene _:
                    Notice("ugur");
                    TapOn("charm" + dice.Pick(3), 0.4f);
                    TapOn("take", 0.8f);
                    break;
                case DayEndScene _:
                    Run(1.4f);
                    Notice("aksam");
                    TapOn("next", 0.8f);
                    break;
                default:
                    Run(0.2f);
                    break;
            }
        }

        private void Stock()
        {
            for (int guard = 0; guard < 10 && Game.Scene is StockScene stock; guard++)
            {
                int best = Enumerable.Range(0, 3).Reverse().FirstOrDefault(index => stock.Season.CanBuy(index)
                    && stock.Season.Supply[index].Price + ((stock.Season.SlotCount - stock.Season.Stall.Count - 1) * stock.Season.Supply[0].Price) <= stock.Season.Money);
                if (!stock.Season.CanBuy(best))
                {
                    break;
                }

                TapOn("offer" + best, 0.1f);
            }

            Run(0.4f);
            Notice("toptanci");
            TapOn("open", 0.8f);
        }

        private void Sell(SellScene sell)
        {
            if (sell.IsBusy)
            {
                Run(0.05f);
                return;
            }

            if (sell.Season.IsThiefHere)
            {
                Run(0.4f);
                Notice("hirsiz");
                TapOn("thief", 0.05f);
                TapOn("thief", 0.05f);
                TapOn("thief", 0.05f);
                return;
            }

            Customer customer = sell.Season.Current!;
            if (sell.Season.Haggle == null)
            {
                Run(0.3f);
                Notice("istek-" + customer.Kind);
                int slot = sell.Season.Stall.ToList().FindIndex(item => item.Good == customer.Wish);
                TapOn("slot" + Math.Max(0, slot));
                return;
            }

            Haggle haggle = sell.Season.Haggle;
            float target = Math.Min(0.99f, haggle.Tension >= 1f ? 1f : dice.Between(aim - spread, aim + spread));
            Box? hold = Game.Stage.Touch.Find(SellScene.HoldId);
            if (hold == null)
            {
                Run(0.05f);
                return;
            }

            Game.PointerDown(hold.Value.CenterX, hold.Value.CenterY);
            // İlk derste fiyat sınırda durur; oraya varınca bırakmak yeter.
            for (int guard = 0; guard < 900 && haggle.Tension < target && !(sell.IsLesson && haggle.Tension >= 0.93f) && sell.Season.Haggle != null; guard++)
            {
                Run(Frame);
            }

            Notice("basili-" + customer.Kind);
            Game.PointerUp(hold.Value.CenterX, hold.Value.CenterY);
            Run(0.35f);
            if (sell.Season.Haggle != null)
            {
                Notice("ret-" + customer.Kind);
                if (customer.IsSeller && haggle.Price > sell.Season.Money)
                {
                    TapOn("undo");
                }
            }
            else
            {
                Notice((customer.IsSeller ? "hazine-" : "sonuc-") + customer.Kind);
            }
        }
    }
}
