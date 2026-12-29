using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    /// <summary>Adet seçici: eksi, sayı, artı ve hepsi.</summary>
    public sealed class QuantityStepper : VisualElement
    {
        private readonly Label valueLabel = Ui.Text("1", "strong", "stepper__value");
        private int maximum = 1;

        public QuantityStepper()
        {
            AddToClassList("row");
            AddToClassList("stepper");
            this.WithChildren(
                new LipButton("−", LipTone.Neutral, () => SetValue(Value - 1)).WithClass("lip-button--compact"),
                valueLabel,
                new LipButton("+", LipTone.Neutral, () => SetValue(Value + 1)).WithClass("lip-button--compact"),
                new LipButton("Hepsi", LipTone.Neutral, () => SetValue(maximum)).WithClass("lip-button--compact"));
        }

        public event Action? ValueChanged;

        public int Value { get; private set; } = 1;

        /// <summary>Üst sınır sıfırsa seçici 1'de kalır; işlemi yapan düğme kapatılmalıdır.</summary>
        public void SetMaximum(int newMaximum)
        {
            maximum = Mathf.Max(1, newMaximum);
            SetValue(Value);
        }

        private void SetValue(int newValue)
        {
            int clamped = Mathf.Clamp(newValue, 1, maximum);
            if (clamped == Value)
            {
                return;
            }

            Value = clamped;
            valueLabel.text = clamped.ToString();
            ValueChanged?.Invoke();
        }
    }
}
