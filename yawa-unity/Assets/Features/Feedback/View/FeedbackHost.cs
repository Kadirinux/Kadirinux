using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;
using Yawa.Core.Events;
using Yawa.Core.Settings;
using Yawa.Core.UI;
using Yawa.Feedback.Core;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Feedback
{
    /// <summary>
    /// Animasyon, ses ve titreşimin uygulamaya tek giriş noktası. Ekranlar onu tanımaz: oyuncunun yaptıklarını
    /// GameEvents'ten, kendiliğinden olanları oturumdan, dokunulan yeri kabuğun işaretçi olaylarından öğrenir.
    /// Kararları <see cref="FeedbackStage"/> verir, bu sınıf yalnızca çizer ve çalar.
    /// </summary>
    public sealed class FeedbackHost : VisualElement
    {
        private const string StyleSheetResource = "YawaFeedback";
        private const long FrameMs = 16;

        private static readonly TextTone[] Tones = (TextTone[])Enum.GetValues(typeof(TextTone));

        private readonly IGameSession session;
        private readonly VisualElement root;
        private readonly FeedbackStage stage = new FeedbackStage();
        private readonly Painter painter = new Painter();
        private readonly HapticPlayer haptics = new HapticPlayer();
        private readonly Dictionary<FeedbackTarget, VisualElement> targets = new Dictionary<FeedbackTarget, VisualElement>();
        private readonly List<FeedbackTarget> posed = new List<FeedbackTarget>();
        private readonly List<Label> labels = new List<Label>();
        private SoundPlayer? sounds;
        private double lastTime;
        private bool wasBusy;
        private decimal balance;
        private decimal lastBalanceChange;
        private Vector2 pressedButton;
        private Vector2 pressedIcon;

        /// <param name="root">Dokunmaların izlendiği kök; efekt katmanı da onun içinde durmalıdır.</param>
        public FeedbackHost(IGameSession session, VisualElement root)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            balance = session.Current.Balance;
            pickingMode = PickingMode.Ignore;
            AddToClassList("feedback");
            var sheet = Resources.Load<StyleSheet>(StyleSheetResource);
            if (sheet != null)
            {
                styleSheets.Add(sheet);
            }
            else
            {
                Debug.LogError($"{StyleSheetResource}.uss bulunamadı, efekt yazıları biçimsiz görünür.");
            }

            generateVisualContent += DrawEffects;
            stage.HapticRequested += haptics.Play;
            stage.SoundRequested += (cue, pitch) => sounds?.Play(cue, pitch);
            schedule.Execute(Tick).Every(FrameMs);
            RegisterCallback<AttachToPanelEvent>(_ => Connect());
            RegisterCallback<DetachFromPanelEvent>(_ => Disconnect());
        }

        /// <summary>Efektin kıpırdatacağı ve içine uçacağı gerçek öğeyi tanıtır.</summary>
        public void Bind(FeedbackTarget target, VisualElement element) => targets[target] = element;

        private void Connect()
        {
            sounds = new SoundPlayer();
            lastTime = Time.realtimeSinceStartupAsDouble;
            GameEvents.Raised += OnGameEvent;
            session.NoticeRaised += OnNotice;
            session.Changed += OnSessionChanged;
            root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        private void Disconnect()
        {
            sounds?.Dispose();
            sounds = null;
            GameEvents.Raised -= OnGameEvent;
            session.NoticeRaised -= OnNotice;
            session.Changed -= OnSessionChanged;
            root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        // ---------------------------------------------------------------- dokunma

        private void OnPointerDown(PointerDownEvent pointer)
        {
            stage.SkipCeremony();
            if (!(pointer.target is VisualElement pressed) || !pressed.enabledInHierarchy)
            {
                return;
            }

            Button? button = pressed as Button ?? pressed.GetFirstAncestorOfType<Button>();
            if (button == null)
            {
                return;
            }

            // İşlem bitince pencere kapanır ve ekran yeniden kurulur; yerler şimdiden saklanır.
            ResetPose(FeedbackTarget.Origin);
            targets[FeedbackTarget.Origin] = button;
            pressedButton = button.worldBound.center;
            pressedIcon = FindIcon(button)?.worldBound.center ?? pressedButton;
            stage.Play(button is LipButton ? FeedbackCue.Tap : FeedbackCue.TabTap, CreateScene(false));
        }

        // Kartlar kaydırmaya da başlangıç olur; bu yüzden basınca değil, dokunuş tamamlanınca ses çıkarır.
        private void OnClick(ClickEvent click)
        {
            if (click.target is VisualElement clicked && FindActionCard(clicked) != null)
            {
                stage.Play(FeedbackCue.Tap, CreateScene(false));
            }
        }

        private static VisualElement? FindActionCard(VisualElement element)
        {
            for (VisualElement? current = element; current != null && !(current is Button); current = current.parent)
            {
                if (current.ClassListContains("card--action"))
                {
                    return current;
                }
            }

            return null;
        }

        /// <summary>Düğmenin kartındaki ya da penceresindeki ürün resmi; uçuş oradan başlar.</summary>
        private static ProductIcon? FindIcon(VisualElement button)
        {
            for (VisualElement? current = button.parent; current != null; current = current.parent)
            {
                ProductIcon? icon = current.Q<ProductIcon>();
                if (icon != null)
                {
                    return icon;
                }
            }

            return null;
        }

        // ---------------------------------------------------------------- oyun olayları

        private void OnSessionChanged()
        {
            lastBalanceChange = session.Current.Balance - balance;
            balance = session.Current.Balance;
        }

        private void OnGameEvent(GameEventData data)
        {
            FeedbackCue? cue = GetCue(data.Kind);
            if (!cue.HasValue)
            {
                return;
            }

            bool isAboutGoods = data.Kind != GameEventKind.PlayerFollowed && data.Kind != GameEventKind.ActionRejected;
            FeedbackScene scene = CreateScene(isAboutGoods);
            scene.IconKey = session.Current.FindProduct(data.Subject)?.IconKey ?? string.Empty;
            scene.Title = data.Subject;
            scene.AmountText = lastBalanceChange == 0m ? string.Empty : YawaFormat.Amount(Math.Abs(lastBalanceChange));
            stage.Play(cue.Value, scene);
        }

        /// <summary>Yalnızca oyuncunun kendi yaptıkları. Satış ve vergi gibi haberler tutarlarıyla OnNotice'tan gelir.</summary>
        private static FeedbackCue? GetCue(GameEventKind kind) => kind switch
        {
            GameEventKind.ItemPurchased => FeedbackCue.Purchased,
            GameEventKind.ListingCreated => FeedbackCue.Listed,
            GameEventKind.ListingCancelled => FeedbackCue.ListingCancelled,
            GameEventKind.OrderCompleted => FeedbackCue.OrderCompleted,
            GameEventKind.BrandCreated => FeedbackCue.BrandCreated,
            GameEventKind.PlayerFollowed => FeedbackCue.Followed,
            GameEventKind.PlayerUnfollowed => FeedbackCue.Unfollowed,
            GameEventKind.ActionRejected => FeedbackCue.Rejected,
            _ => null,
        };

        private void OnNotice(SessionNotice notice)
        {
            FeedbackScene scene = CreateScene(false);
            stage.Play(NoticeFeedback.Describe(notice, session.Current, scene), scene);
        }

        private FeedbackScene CreateScene(bool startsAtIcon)
        {
            var scene = new FeedbackScene
            {
                Width = layout.width,
                Height = layout.height,
                Origin = ToPoint(startsAtIcon ? pressedIcon : pressedButton),
            };
            scene.Purse = GetCenter(FeedbackTarget.Purse, scene.Purse);
            scene.Followers = GetCenter(FeedbackTarget.Followers, scene.Followers);
            scene.ShopTab = GetCenter(FeedbackTarget.ShopTab, scene.ShopTab);
            scene.StorageTab = GetCenter(FeedbackTarget.StorageTab, scene.StorageTab);
            return scene;
        }

        private Point GetCenter(FeedbackTarget target, Point fallback) =>
            targets.TryGetValue(target, out VisualElement? element) && element.panel != null && element.worldBound.width > 0f
                ? ToPoint(element.worldBound.center)
                : fallback;

        private Point ToPoint(Vector2 world)
        {
            Vector2 local = this.WorldToLocal(world);
            return new Point(local.x, local.y);
        }

        // ---------------------------------------------------------------- her kare

        private void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            float elapsed = (float)(now - lastTime);
            lastTime = now;
            sounds?.PrepareNext();
            stage.ReducedMotion = GamePreferences.IsMotionReduced;
            stage.Update(elapsed);

            // Son efekt bittikten sonra bir kare daha çalışır ki ekranda iz kalmasın.
            if (stage.IsBusy || wasBusy)
            {
                ApplyPoses();
                ApplyTexts();
                MarkDirtyRepaint();
            }

            wasBusy = stage.IsBusy;
        }

        private void ApplyPoses()
        {
            foreach (KeyValuePair<FeedbackTarget, VisualElement> entry in targets)
            {
                TargetPose pose = stage.GetPose(entry.Key);
                IStyle style = entry.Value.style;
                if (!pose.IsRest)
                {
                    style.translate = new Translate(pose.OffsetX, pose.OffsetY, 0f);
                    style.scale = new Scale(new Vector3(pose.ScaleX, pose.ScaleY, 1f));
                    if (!posed.Contains(entry.Key))
                    {
                        posed.Add(entry.Key);
                    }
                }
                else
                {
                    ResetPose(entry.Key);
                }
            }
        }

        /// <summary>Satır içi değeri kaldırır; öğe yine stil sayfasındaki kurala uyar.</summary>
        private void ResetPose(FeedbackTarget target)
        {
            if (posed.Remove(target))
            {
                targets[target].style.translate = StyleKeyword.Null;
                targets[target].style.scale = StyleKeyword.Null;
            }
        }

        private void ApplyTexts()
        {
            IReadOnlyList<TextSprite> sprites = stage.CollectTexts();
            while (labels.Count < sprites.Count)
            {
                var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                label.AddToClassList("feedback__text");
                labels.Add(label);
                Add(label);
            }

            for (int index = 0; index < labels.Count; index++)
            {
                Label label = labels[index];
                bool isUsed = index < sprites.Count;
                label.style.display = isUsed ? DisplayStyle.Flex : DisplayStyle.None;
                if (!isUsed)
                {
                    continue;
                }

                TextSprite sprite = sprites[index];
                label.text = sprite.Text;
                foreach (TextTone tone in Tones)
                {
                    label.EnableInClassList(GetToneClass(tone), tone == sprite.Tone);
                }

                label.style.fontSize = sprite.Size;
                label.style.opacity = sprite.Opacity;
                label.style.left = sprite.X;
                label.style.top = sprite.Y;
                label.style.rotate = new Rotate(new Angle(sprite.Degrees));
                label.style.scale = new Scale(new Vector3(sprite.Scale, sprite.Scale, 1f));
            }
        }

        private static string GetToneClass(TextTone tone) => tone switch
        {
            TextTone.Gain => "feedback__text--gain",
            TextTone.Loss => "feedback__text--loss",
            TextTone.Stamp => "feedback__text--stamp",
            TextTone.OnWood => "feedback__text--wood",
            _ => "feedback__text--ink",
        };

        private void DrawEffects(MeshGenerationContext context)
        {
            painter.Clear();
            painter.PixelSize = 1f / Mathf.Max(scaledPixelsPerPoint, 0.5f);
            stage.Draw(painter);
            if (painter.VertexCount == 0 || painter.IndexCount == 0)
            {
                return;
            }

            MeshWriteData mesh = context.Allocate(painter.VertexCount, painter.IndexCount);
            var vertex = new Vertex();
            for (int index = 0; index < painter.VertexCount; index++)
            {
                Point point = painter.Positions[index];
                Ink ink = painter.Colors[index];
                vertex.position = new Vector3(point.X, point.Y, Vertex.nearZ);
                vertex.tint = new Color(ink.R, ink.G, ink.B, ink.A);
                mesh.SetNextVertex(vertex);
            }

            for (int index = 0; index < painter.IndexCount; index++)
            {
                mesh.SetNextIndex(painter.Indices[index]);
            }
        }
    }
}
