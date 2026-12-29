using UnityEngine.UIElements;
using Yawa.Shared.Text;

namespace Yawa.Core.UI
{
    /// <summary>Ekranların tekrar eden parçalarını aynı sınıflarla kuran yardımcılar.</summary>
    public static class Ui
    {
        public static T WithClass<T>(this T element, params string[] classNames)
            where T : VisualElement
        {
            foreach (string className in classNames)
            {
                element.AddToClassList(className);
            }

            return element;
        }

        public static T WithChildren<T>(this T element, params VisualElement[] children)
            where T : VisualElement
        {
            foreach (VisualElement child in children)
            {
                element.Add(child);
            }

            return element;
        }

        public static Label Text(string text, params string[] classNames) => new Label(text).WithClass(classNames);

        public static Label Title(string text) => Text(text, "title");

        public static Label SectionTitle(string text) => Text(text, "section-title");

        public static VisualElement Card(params VisualElement[] children) =>
            new VisualElement().WithClass("card").WithChildren(children);

        public static VisualElement Row(params VisualElement[] children) =>
            new VisualElement().WithClass("row").WithChildren(children);

        public static VisualElement Column(params VisualElement[] children) =>
            new VisualElement().WithClass("column").WithChildren(children);

        public static Label Badge(string text, string tone) => Text(TurkishText.ToUpper(text), "badge", $"badge--{tone}");

        public static Label EmptyState(string text) => Text(text, "empty-state");

        /// <summary>Renk tek başına anlam taşımasın diye yön her zaman işaretle de yazılır.</summary>
        public static Label Change(decimal ratio)
        {
            string tone = ratio > 0m ? "change--up" : ratio < 0m ? "change--down" : "change--flat";
            return Text(YawaFormat.SignedPercent(ratio), "change", tone);
        }

        public static TextField Input(string label, int maxLength)
        {
            var field = new TextField(label) { maxLength = maxLength };
            return field.WithClass("input");
        }
    }
}
