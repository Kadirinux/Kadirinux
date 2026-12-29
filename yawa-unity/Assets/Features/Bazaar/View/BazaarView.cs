using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Bazaar.Core;
using Yawa.Companions;
using Yawa.Companions.Core;

namespace Yawa.Bazaar
{
    /// <summary>
    /// Oyunu ekrana çizer ve dokunuşu oyuna iletir. Kural ya da düzen bilmez; hepsi <see cref="BazaarGame"/> içindedir.
    /// </summary>
    public sealed class BazaarView : VisualElement
    {
        // Tablet gibi geniş ekranlarda sahne ortada kalır; bundan kısa bir sahneye tezgâh sığmaz.
        private const float ShortestStage = 600f;

        private readonly BazaarGame game;
        private readonly VisualElement stage = new VisualElement();
        private readonly VisualElement back;
        private readonly VisualElement[] movingLayers;
        private int activePointer = PointerId.invalidPointerId;
        private float scale;
        private Rect lastSafeArea;

        public BazaarView(BazaarGame game)
        {
            this.game = game;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            style.alignItems = UnityEngine.UIElements.Align.Center;
            // Sahnenin yanında kalan boşluk, tentenin altındaki koyu tahtayla aynı renktir.
            style.backgroundColor = new Color(0.23f, 0.14f, 0.18f);
            stage.style.overflow = Overflow.Hidden;
            Add(stage);
            back = AddLayer(game.BackLayer);
            movingLayers = new[] { AddLayer(game.FrontLayer), AddLayer(game.DeskLayer), AddLayer(game.TopLayer) };

            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            stage.RegisterCallback<PointerDownEvent>(OnDown);
            stage.RegisterCallback<PointerUpEvent>(OnUp);
            stage.RegisterCallback<PointerCancelEvent>(_ => Release());
            stage.RegisterCallback<PointerCaptureOutEvent>(_ => Release());
        }

        public void UpdateFrame(float seconds)
        {
            if (scale <= 0f)
            {
                return;
            }

            if (Screen.safeArea != lastSafeArea)
            {
                Fit();
            }

            game.Update(seconds);
            if (game.Paint())
            {
                back.MarkDirtyRepaint();
            }

            foreach (VisualElement layer in movingLayers)
            {
                layer.MarkDirtyRepaint();
            }
        }

        /// <summary>Arama gelirse ya da uygulama arkaya geçerse yarım kalan basış teklif sayılmaz.</summary>
        public void Release()
        {
            if (activePointer == PointerId.invalidPointerId)
            {
                return;
            }

            int pointer = activePointer;
            activePointer = PointerId.invalidPointerId;
            stage.ReleasePointer(pointer);
            game.PointerCancel();
        }

        private VisualElement AddLayer(Painter painter)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.right = layer.style.top = layer.style.bottom = 0f;
            layer.generateVisualContent += context => PainterMesh.Write(context, painter, Vector2.zero, scale);
            stage.Add(layer);
            return layer;
        }

        private void Fit()
        {
            float width = contentRect.width, height = contentRect.height;
            if (float.IsNaN(width) || width <= 0f || height <= 0f)
            {
                return;
            }

            float stageWidth = Mathf.Min(width, height * BazaarGame.Width / ShortestStage);
            scale = stageWidth / BazaarGame.Width;
            stage.style.width = stageWidth;
            stage.style.height = height;

            // Güvenli alan ekran pikseliyle ve alttan ölçülür.
            lastSafeArea = Screen.safeArea;
            float unitsPerPixel = height / scale / Mathf.Max(1, Screen.height);
            game.Resize(height / scale, (Screen.height - lastSafeArea.yMax) * unitsPerPixel, lastSafeArea.yMin * unitsPerPixel, unitsPerPixel);
        }

        private void OnDown(PointerDownEvent press)
        {
            // Oyun tek parmakla oynanır; ikinci parmak basılı tutmayı bozmamalı.
            if (activePointer != PointerId.invalidPointerId)
            {
                return;
            }

            activePointer = press.pointerId;
            stage.CapturePointer(activePointer);
            game.PointerDown(press.localPosition.x / scale, press.localPosition.y / scale);
        }

        private void OnUp(PointerUpEvent press)
        {
            if (press.pointerId != activePointer)
            {
                return;
            }

            // Önce kimlik silinir ki yakalamanın bırakılması iptal sayılmasın.
            activePointer = PointerId.invalidPointerId;
            stage.ReleasePointer(press.pointerId);
            game.PointerUp(press.localPosition.x / scale, press.localPosition.y / scale);
        }
    }
}
