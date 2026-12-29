using System;
using UnityEngine.UIElements;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;

namespace Yawa.Features.Welcome
{
    /// <summary>Oyuncu hesap açmadan başlar. Hesap ekranı çevrimiçi sürümle gelecek.</summary>
    public sealed class WelcomeScreen : GameScreen
    {
        public WelcomeScreen(Action onStart)
            : base(ScreenIds.Welcome)
        {
            Content.AddToClassList("welcome");
            Content.Add(new VisualElement().WithClass("welcome__icons").WithChildren(
                new ProductIcon("elma").WithClass("product-icon--large"),
                new ProductIcon("altin_tac").WithClass("product-icon--large")));
            Content.Add(Ui.Title("Yawa Dünyası"));
            Content.Add(Ui.Text("Ucuza al, iyi fiyata sat, kendi markanı kur.", "muted", "welcome__text"));
            Content.Add(new LipButton("Dükkânı aç", LipTone.Green, onStart).WithClass("stretch"));
        }

        public override void Refresh(GameSnapshot snapshot)
        {
        }
    }
}
