using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;

namespace Yawa.Companions
{
    /// <summary>
    /// Eşlikçiyi ve balonunu gösteren katman. "companion-layer" öğesine eklenir; karakter ve balon
    /// dışındaki dokunuşlar alttaki ekrana geçer. Bütün kararları <see cref="CompanionStage"/> verir.
    /// </summary>
    public sealed class CompanionView : VisualElement
    {
        private const string StyleSheetResource = "YawaCompanions";
        private const float SpeakingScale = 0.44f;
        private const float RestingScale = 0.29f;
        private const float CharacterLeft = 68f;
        private const float BubbleLeft = 16f;
        private const float BubbleGap = 14f;
        private const float FloorInset = 14f;
        private const float DefaultBottomInset = 78f;
        private const float MinTouchSize = 56f;
        private const long FrameMs = 16;

        private readonly Painter characterPainter = new Painter();
        private readonly Painter bubblePainter = new Painter();
        private readonly VisualElement window = new VisualElement();
        private readonly VisualElement characterCanvas = new VisualElement();
        private readonly VisualElement touchArea = new VisualElement();
        private readonly VisualElement bubble = new VisualElement();
        private readonly Label bubbleText = new Label();
        private readonly Label nameText = new Label();
        private readonly IVisualElementScheduledItem ticker;
        private double lastTime;
        private int shownLetters = -1;
        private DialogueLine shownLine;
        private float bottomInset = DefaultBottomInset;

        public CompanionStage Stage { get; }

        /// <summary>Pencere açıkken zaman durur; bu sırada gelen söz pencere kapanınca söylenir.</summary>
        public bool IsSuspended { get; set; }

        /// <summary>Duracak yer yokken yalnızca görünmez olur, konuşma ilerler.</summary>
        public bool IsConcealed { get; set; }

        private bool IsShown => Stage.IsVisible && !IsSuspended && !IsConcealed;

        /// <summary>Alt sekme çubuğunun yüksekliği; eşlikçi bunun üstünde durur.</summary>
        public float BottomInset
        {
            get => bottomInset;
            set
            {
                bottomInset = Mathf.Max(0f, value);
                window.style.bottom = bottomInset;
            }
        }

        public CompanionView(CompanionStage stage)
        {
            Stage = stage;
            pickingMode = PickingMode.Ignore;
            AddToClassList("companion");
            var sheet = Resources.Load<StyleSheet>(StyleSheetResource);
            if (sheet != null) styleSheets.Add(sheet);
            else Debug.LogError($"{StyleSheetResource}.uss bulunamadı, balonlar biçimsiz görünür.");

            // Pencere, aşağıdan yükselen karakteri sekme çubuğunun üst kenarında keser.
            window.pickingMode = PickingMode.Ignore;
            window.AddToClassList("companion__window");
            characterCanvas.pickingMode = PickingMode.Ignore;
            characterCanvas.AddToClassList("companion__canvas");
            characterCanvas.generateVisualContent += DrawCharacter;
            window.Add(characterCanvas);
            Add(window);

            touchArea.AddToClassList("companion__touch");
            touchArea.RegisterCallback<ClickEvent>(OnCharacterClicked);
            window.Add(touchArea);

            bubble.AddToClassList("companion__bubble");
            bubble.generateVisualContent += DrawBubble;
            bubble.RegisterCallback<ClickEvent>(OnBubbleClicked);
            nameText.AddToClassList("companion__name");
            nameText.pickingMode = PickingMode.Ignore;
            bubbleText.AddToClassList("companion__text");
            bubbleText.pickingMode = PickingMode.Ignore;
            bubbleText.enableRichText = true;
            bubble.Add(bubbleText);
            bubble.Add(nameText);
            Add(bubble);

            BottomInset = DefaultBottomInset;
            ticker = schedule.Execute(Tick).Every(FrameMs);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                lastTime = Time.realtimeSinceStartupAsDouble;
                ticker.Resume();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => ticker.Pause());
            RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        private float CharacterScale => Mathf.Lerp(RestingScale, SpeakingScale, Maths.Smooth(Stage.Focus));

        private void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (!IsSuspended) Stage.Update((float)(now - lastTime));
            lastTime = now;
            window.style.display = IsShown ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsShown)
            {
                Place();
                characterCanvas.MarkDirtyRepaint();
            }

            UpdateBubble();
        }

        private void Place()
        {
            float scale = CharacterScale;
            float width = Mathf.Max(MinTouchSize, Stage.Artist.HalfWidth * 2f * scale);
            float height = Mathf.Max(MinTouchSize, Stage.Artist.Height * scale);
            touchArea.style.left = CharacterLeft - width * 0.5f;
            touchArea.style.bottom = FloorInset;
            touchArea.style.width = width;
            touchArea.style.height = height;
            bubble.style.left = BubbleLeft;
            bubble.style.bottom = bottomInset + FloorInset + (Stage.Artist.Height + Stage.BubbleLift) * SpeakingScale + BubbleGap + BubbleArtist.LipHeight;
        }

        // ---------------------------------------------------------------- balon

        private void UpdateBubble()
        {
            DialogueLine line = Stage.Line;
            bubble.style.display = line == null || !IsShown ? DisplayStyle.None : DisplayStyle.Flex;
            if (line == null)
            {
                shownLine = null;
                return;
            }

            if (!ReferenceEquals(line, shownLine))
            {
                shownLine = line;
                shownLetters = -1;
                nameText.text = CharacterDefinition.Get(line.Speaker).DisplayName;
            }

            if (shownLetters != Stage.VisibleLetters)
            {
                shownLetters = Stage.VisibleLetters;
                // Kalan harfler saydam yazılır: balon baştan tam boyundadır, satırlar zıplamaz.
                bubbleText.text = shownLetters >= line.Text.Length
                    ? line.Text
                    : line.Text.Substring(0, shownLetters) + "<alpha=#00>" + line.Text.Substring(shownLetters);
            }

            // Balon, kuyruğunun ucundan büyür.
            Point tip = TailTip();
            bubble.style.transformOrigin = new TransformOrigin(new Length(tip.X), new Length(tip.Y));
            bubble.style.scale = new Scale(new Vector3(Stage.BubbleScale, Stage.BubbleScale, 1f));
            bubble.style.opacity = Mathf.Clamp01(Stage.BubbleOpen * 2.5f);
            bubble.MarkDirtyRepaint();
        }

        /// <summary>Kuyruk ucu: karakterin ağzının hemen sağı, balonun sol üst köşesine göre.</summary>
        private Point TailTip()
        {
            CharacterArtist artist = Stage.Artist;
            float mouthX = CharacterLeft + (artist.HalfWidth * 0.98f + artist.MouthPosition.X * 0.3f) * SpeakingScale + 14f;
            float headTop = artist.Height * SpeakingScale, mouth = -artist.MouthPosition.Y * SpeakingScale;
            float height = float.IsNaN(bubble.layout.height) ? 0f : bubble.layout.height;
            return new Point(mouthX - BubbleLeft, height + BubbleArtist.LipHeight + BubbleGap + (headTop - mouth) * 0.5f);
        }

        private void DrawBubble(MeshGenerationContext context)
        {
            if (Stage.Line == null) return;
            bubblePainter.Clear();
            bubblePainter.PixelSize = PainterMesh.PixelSize(this);
            Rect rect = bubble.contentRect;
            float width = rect.width + bubble.resolvedStyle.paddingLeft + bubble.resolvedStyle.paddingRight;
            float height = rect.height + bubble.resolvedStyle.paddingTop + bubble.resolvedStyle.paddingBottom;
            BubbleArtist.Draw(bubblePainter, width, height, TailTip(), Stage.Line.Style, CharacterDefinition.Get(Stage.Line.Speaker),
                nameText.layout.width, Stage.ShowsNext, Stage.Time);
            PainterMesh.Write(context, bubblePainter, Vector2.zero, 1f);
        }

        // ---------------------------------------------------------------- karakter

        private void DrawCharacter(MeshGenerationContext context)
        {
            float scale = CharacterScale;
            characterPainter.Clear();
            characterPainter.PixelSize = PainterMesh.PixelSize(this) / scale;
            Stage.Draw(characterPainter);
            var feet = new Vector2(CharacterLeft, characterCanvas.contentRect.height - FloorInset);
            PainterMesh.Write(context, characterPainter, feet, scale);
        }

        private void OnCharacterClicked(ClickEvent click)
        {
            click.StopPropagation();
            if (!Stage.Tap()) Stage.Raise(CompanionEvent.Poked);
        }

        private void OnBubbleClicked(ClickEvent click)
        {
            click.StopPropagation();
            Stage.Tap();
        }
    }
}
