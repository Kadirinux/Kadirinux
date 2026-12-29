using System;
using System.Linq;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>Açılış: çarşının kendisi ve tek büyük düğme. Diğer oynayışlar ilk günden sonra belirir.</summary>
    internal sealed class TitleScene : IScene
    {
        private readonly Stage stage;
        private readonly CharacterArtist host = CharacterArtist.Create(CompanionId.Tombik);
        private readonly CompanionAnimator hostMotion;

        public TitleScene(Stage stage)
        {
            this.stage = stage;
            hostMotion = new CompanionAnimator(CharacterDefinition.Get(CompanionId.Tombik)) { ReducedMotion = stage.ReducedMotion };
            hostMotion.Play(Reaction.Greet);
        }

        public string BackKey => $"title{stage.Height}{stage.SafeTop}";
        public float Heat => 0f;
        public bool Back() => false;

        public static uint RaceSeed(Stage stage) => (uint)(stage.Today * 7919) + 17u;

        public static Season CreateSeason(Stage stage) =>
            new Season(stage.Profile.SeasonNumber, (uint)(Environment.TickCount & 0xFFFFFF) + (uint)(stage.Time * 977f) + 1u, stage.Profile.Album);

        private float Floor => Math.Max(stage.AwningBottom + 330f, stage.Height * (stage.Profile.HasSeenTutorial ? 0.56f : 0.66f));

        public void DrawBack(Painter p) => Backdrop.Draw(p, StreetId.Neighbourhood, stage.Height, Floor + 6f);

        public void Update(float seconds)
        {
            hostMotion.NotifyActivity();
            hostMotion.Update(seconds);
        }

        public void Draw(Painter p)
        {
            Profile profile = stage.Profile;
            float floor = Floor, logo = stage.AwningBottom + 60f;
            p.Glow(180f, logo + 10f, 210f, Paint.White.Fade(0.55f));
            float breathe = stage.ReducedMotion ? 0f : Maths.Sin(stage.Time * 1.6f) * 0.012f;
            p.Push().Move(180f, logo).Turn(-0.045f + breathe);
            Lettering.Sign.DrawBold(p, "YAWA", 0f, 34f, 98f, Paint.Turmeric, Paint.Line, Align.Center, 0.09f);
            p.Pop();
            Kit.Board(p, "Yüzünü oku, fiyatını söyle", 180f, logo + 72f, 18f);

            float size = Math.Min(1f, (floor + 60f - logo - 86f) / 290f);
            p.Push().Move(180f, floor + 66f).Scale(size, size);
            host.Draw(p, hostMotion, false);
            p.Pop();
            Kit.Counter(p, floor, stage.Height);
            GoodId[] show = { GoodId.Apple, GoodId.Gold, GoodId.Bread, GoodId.Phone };
            float[] places = { 44f, 100f, 262f, 320f };
            for (int index = 0; index < show.Length; index++)
            {
                Wares.Draw(p, show[index], places[index], floor - 18f, 60f);
            }

            bool isResuming = profile.Unfinished != null;
            float buttonY = floor + 52f;
            string note = isResuming ? $"{profile.Unfinished!.Day}. gün, kesende {profile.Unfinished.Money}" : profile.SeasonNumber > 1 ? $"{profile.SeasonNumber}. sezon" : "7 gün, 3 kira";
            if (Kit.Button(stage, p, "play", new Box(34f, buttonY, 292f, 84f), isResuming ? "DEVAM ET" : "TEZGÂHI AÇ", Tone.Main, 38f, note))
            {
                stage.Go(new StreetScene(stage, isResuming ? Season.Load(profile.Unfinished!) : CreateSeason(stage)));
            }

            if (profile.HasSeenTutorial)
            {
                DrawChoices(p, buttonY + 112f);
            }

            if (Kit.Round(stage, p, "sound", 332f, floor - 96f, DrawSpeaker))
            {
                profile.IsSoundOff = !profile.IsSoundOff;
                stage.Save();
            }

            Kit.Awning(p, stage.AwningBottom);
        }

        private void DrawChoices(Painter p, float y)
        {
            float height = Math.Min(104f, stage.Bottom - y - 8f), width = 78f;
            for (int index = 0; index < 4; index++)
            {
                var box = new Box(12f + (index * (width + 8f)), y, width, height);
                string id = "choice" + index;
                bool isClicked = stage.Touch.Add(id, box);
                float press = stage.Touch.GetPress(id);
                p.RoundRect(box.X, box.Y + 6f, box.Width, box.Height, 14f).Fill(Paint.WoodDark).Stroke(Paint.Line, 3.4f, -1f, true);
                p.Push().Move(0f, press * 6f);
                p.RoundRect(box.X, box.Y, box.Width, box.Height, 14f).Fill(Paint.Wood);
                p.RoundRect(box.X + 6f, box.Y + 4f, box.Width - 12f, 7f, 3.5f).Fill(Paint.WoodLight);
                p.RoundRect(box.X, box.Y, box.Width, box.Height, 14f).Stroke(Paint.Line, 3.4f, -1f, true);
                float icon = height - 36f, cy = box.Y + 12f + (icon / 2f);
                string name = index switch { 0 => "Sakin gün", 1 => "Yarış", 2 => "Vitrin", _ => "Defter" };
                switch (index)
                {
                    case 0: Kit.TeaGlass(p, box.CenterX, cy + (icon * 0.4f), icon / 38f, true); break;
                    case 1: DrawCup(p, box.CenterX, cy, icon / 60f); break;
                    case 2: Wares.Draw(p, TreasureId.GoldenCrown, box.CenterX, cy, icon * 0.95f); break;
                    default: DrawBook(p, box.CenterX, cy, icon / 60f); break;
                }

                Lettering.Sign.DrawBold(p, name, box.CenterX, box.Bottom - 10f, Lettering.Sign.Fit(name, 15.5f, box.Width - 12f), Paint.White, Paint.Line);
                p.Pop();
                if (isClicked)
                {
                    stage.Sound(SoundCue.Tap);
                    stage.Haptic(HapticCue.Tick);
                    stage.Go(index switch
                    {
                        0 => new StreetScene(stage, Season.CreateCalm((uint)(Environment.TickCount & 0xFFFFFF) + 1u, stage.Profile.Album)),
                        1 => new StreetScene(stage, Season.CreateRace(RaceSeed(stage))),
                        2 => new AlbumScene(stage),
                        _ => (IScene)new NotebookScene(stage),
                    });
                }
            }
        }

        private void DrawSpeaker(Painter p)
        {
            p.Begin().To(-10f, -4f).To(-5f, -4f).To(1f, -9f).To(1f, 9f).To(-5f, 4f).To(-10f, 4f).Fill(Paint.Line);
            if (stage.Profile.IsSoundOff)
            {
                p.Begin().To(5f, -5f).To(13f, 5f).Stroke(Paint.Pomegranate, 4f);
                p.Begin().To(13f, -5f).To(5f, 5f).Stroke(Paint.Pomegranate, 4f);
                return;
            }

            p.Begin().To(5f, -5f).To(7.5f, 0f).To(5f, 5f).Curve().Stroke(Paint.Line, 3f);
            p.Begin().To(9f, -9f).To(13f, 0f).To(9f, 9f).Curve().Stroke(Paint.Line, 3f);
        }

        private static void DrawCup(Painter p, float x, float y, float size)
        {
            p.Push().Move(x, y).Scale(size, size);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Begin().To(side * 14f, -20f).To(side * 30f, -20f).To(side * 26f, -2f).To(side * 12f, 2f).Curve().Stroke(Paint.Line, 10f).Stroke(Paint.Turmeric, 4f);
            }

            p.Begin().To(-19f, -27f).To(19f, -27f).To(16f, -4f).To(0f, 9f).To(-16f, -4f).Solid(Paint.Turmeric, Paint.TurmericDark, 8f, Paint.Line, 4.5f);
            p.RoundRect(-5f, 6f, 10f, 14f, 2f).Fill(Paint.TurmericDark).Stroke(Paint.Line, 4f, -1f, true);
            p.RoundRect(-17f, 18f, 34f, 11f, 4f).Solid(Paint.Pomegranate, Paint.PomegranateDark, 4f, Paint.Line, 4.5f);
            Wares.Star(p, 0f, -13f, 8f, Paint.White);
            p.Pop();
        }

        private static void DrawBook(Painter p, float x, float y, float size)
        {
            p.Push().Move(x, y).Scale(size, size).Turn(-0.12f);
            p.RoundRect(-21f, -27f, 44f, 56f, 5f).Fill(Paint.Paper).Stroke(Paint.Line, 4.5f, -1f, true);
            p.RoundRect(-25f, -29f, 44f, 56f, 5f).Solid(Paint.Navy, Paint.NavyDark, 7f, Paint.Line, 4.5f);
            p.RoundRect(-16f, -19f, 27f, 14f, 3f).Fill(Paint.Paper).Stroke(Paint.Line, 3f, -1f, true);
            p.Begin().To(-19f, -27f).To(-19f, 25f).Stroke(Paint.Turmeric, 4f);
            p.Pop();
        }
    }

    /// <summary>Hazine vitrini: bulunan parlar, bulunmayan yalnızca siluettir.</summary>
    internal sealed class AlbumScene : IScene
    {
        private readonly Stage stage;

        public AlbumScene(Stage stage)
        {
            this.stage = stage;
        }

        public string BackKey => $"album{stage.Height}";
        public float Heat => 0f;

        public void DrawBack(Painter p)
        {
            p.RoundRect(0f, 0f, Stage.Width, stage.Height, 0f).Fill(Paint.WoodDark);
            for (int index = 0; index < 8; index++)
            {
                p.Begin().To(index * 52f, 0f).To(index * 52f, stage.Height).Stroke(Ink.Hex(0x7A3A20), 4f);
            }
        }

        public void Update(float seconds)
        {
        }

        public bool Back()
        {
            stage.Go(new TitleScene(stage));
            return true;
        }

        public void Draw(Painter p)
        {
            float top = stage.AwningBottom + 44f, first = top + 64f, gap = (stage.Bottom - 60f - first) / 3f;
            Kit.Board(p, "Hazine vitrini", 196f, top, 27f, 280f);
            if (Kit.Round(stage, p, "back", 32f, top, Kit.BackIcon))
            {
                Back();
            }

            for (int row = 0; row < 3; row++)
            {
                float shelf = first + (row * gap) + gap - 38f;
                p.RoundRect(14f, first + (row * gap) - 8f, 332f, gap - 30f, 8f).Fill(Ink.Hex(0x5E2C1C));
                for (int column = 0; column < 3; column++)
                {
                    Treasure treasure = Catalog.AllTreasures[(row * 3) + column];
                    float x = 70f + (column * 110f), size = Math.Min(88f, gap - 74f), y = shelf - (size / 2f) - 2f;
                    if (stage.Profile.Album.Contains(treasure.Id))
                    {
                        p.Glow(x, y, size * 0.85f, Paint.Glint(treasure.Rarity));
                        Wares.Draw(p, treasure.Id, x, y, size, stage.ReducedMotion ? 0f : Maths.Sin((stage.Time * 1.4f) + row + column) * 0.05f);
                    }
                    else
                    {
                        Wares.Unknown(p, x, y, size, Ink.Hex(0x8E5237));
                    }
                }

                p.RoundRect(8f, shelf, 344f, 30f, 5f).Solid(Paint.Wood, Paint.WoodDark, 6f, Paint.Line, 3.4f);
                p.RoundRect(12f, shelf + 3f, 336f, 5f, 2f).Fill(Paint.WoodLight);
                for (int column = 0; column < 3; column++)
                {
                    Treasure treasure = Catalog.AllTreasures[(row * 3) + column];
                    bool isFound = stage.Profile.Album.Contains(treasure.Id);
                    float x = 70f + (column * 110f);
                    p.RoundRect(x - 52f, shelf + 9f, 104f, 21f, 4f).Fill(isFound ? Paint.Face(treasure.Rarity) : Paint.PaperDark).Stroke(Paint.Line, 2.4f, -1f, true);
                    string name = isFound ? treasure.Name : Paint.Name(treasure.Rarity);
                    Lettering.Talk.Draw(p, name, x, shelf + 24f, Lettering.Talk.Fit(name, 13f, 96f), isFound && treasure.Rarity != Rarity.Legendary ? Paint.White : Paint.Line, Align.Center);
                }
            }

            int count = stage.Profile.Album.Count;
            string note = count == Catalog.AllTreasures.Count ? "Vitrin tamam! Çarşıda senden iyisi yok." : $"{count}/{Catalog.AllTreasures.Count} • Kuruş, Antikacılar'da hazine satar. Her biri sezona +6 para.";
            Lettering.Talk.DrawBlock(p, note, 180f, stage.Bottom - 24f, 15f, 330f, 17f, Paint.White, Align.Center);
            Kit.Awning(p, stage.AwningBottom);
        }
    }

    /// <summary>Müşteri defteri: tanıdıkça dolar. Oyuncunun gerçekten biriktirdiği şey bilgidir.</summary>
    internal sealed class NotebookScene : IScene
    {
        private readonly Stage stage;
        private readonly CustomerArtist[] artists = Temper.Everyone.Select(temper => CustomerArtist.Create(temper.Kind)).ToArray();
        private readonly CompanionAnimator motion;

        public NotebookScene(Stage stage)
        {
            this.stage = stage;
            motion = new CompanionAnimator(CharacterDefinition.Extra(1f, 1f, Reaction.Shrug)) { ReducedMotion = stage.ReducedMotion };
        }

        public string BackKey => $"notebook{stage.Height}";
        public float Heat => 0f;

        public void DrawBack(Painter p)
        {
            p.RoundRect(0f, 0f, Stage.Width, stage.Height, 0f).Fill(Paint.Navy);
            p.RoundRect(12f, stage.AwningBottom + 24f, 344f, stage.Height, 10f).Fill(Paint.White).Stroke(Paint.Line, 4f, -1f, true);
            for (float y = stage.AwningBottom + 90f; y < stage.Height; y += 20f)
            {
                p.Begin().To(14f, y).To(354f, y).Stroke(Ink.Hex(0xD5E0F6), 1.4f);
            }
        }

        public void Update(float seconds)
        {
            motion.NotifyActivity();
            motion.Update(seconds);
        }

        public bool Back()
        {
            stage.Go(new TitleScene(stage));
            return true;
        }

        public void Draw(Painter p)
        {
            float top = stage.AwningBottom + 52f, first = top + 40f, gap = (stage.Bottom - first) / artists.Length;
            for (int index = 0; index < artists.Length; index++)
            {
                Temper temper = Temper.Everyone[index];
                bool isKnown = stage.Profile.Knows(temper.Kind), isMet = stage.Profile.GetMeetings(temper.Kind) > 0;
                float y = first + (index * gap), foot = y + gap - 8f;
                if (isMet)
                {
                    float size = (gap - 12f) / artists[index].Height;
                    p.Push().Move(58f, foot).Scale(size, size);
                    artists[index].Draw(p, motion, false);
                    p.Pop();
                }
                else
                {
                    Wares.Unknown(p, 58f, y + (gap / 2f), gap * 0.7f, Ink.Hex(0xB9C7E6));
                }

                Lettering.Sign.Draw(p, isMet ? $"{temper.Name}" : "Henüz gelmedi", 104f, y + (gap * 0.36f), 19f, isMet ? Paint.Line : Paint.Soft);
                if (isMet)
                {
                    Lettering.Talk.Draw(p, temper.Trait, 112f + Lettering.Sign.Measure(temper.Name, 19f), y + (gap * 0.36f), 14f, Paint.PomegranateDark);
                }

                Lettering.Talk.DrawBlock(p, isKnown ? temper.Secret : isMet ? "Bir kez daha gelsin, sırrını yazacağım." : "…", 104f, y + (gap * 0.36f) + 19f, 15f, 238f, 16.5f, isKnown ? Paint.NavyDark : Paint.Soft);
                p.Begin().To(24f, y + gap - 2f).To(340f, y + gap - 2f).Stroke(Paint.PomegranateLight, 2f);
            }

            Kit.Board(p, "Müşteri defteri", 196f, top, 26f, 280f);
            if (Kit.Round(stage, p, "back", 34f, top, Kit.BackIcon))
            {
                Back();
            }

            Kit.Awning(p, stage.AwningBottom);
        }
    }
}
