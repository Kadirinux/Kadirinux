namespace Yawa.Feedback.Core
{
    public enum TextTone
    {
        Gain,
        Loss,
        Ink,
        Stamp,
        OnWood,
    }

    /// <summary>Efekt katmanındaki bir yazı. Ağ yazı çizemediği için arayüz bunu etikete çevirir.</summary>
    public readonly struct TextSprite
    {
        public TextSprite(string text, float x, float y, float size, TextTone tone, float opacity = 1f, float scale = 1f, float degrees = 0f)
        {
            Text = text;
            X = x;
            Y = y;
            Size = size;
            Tone = tone;
            Opacity = opacity;
            Scale = scale;
            Degrees = degrees;
        }

        public string Text { get; }

        /// <summary>Yazının ortası.</summary>
        public float X { get; }

        public float Y { get; }

        public float Size { get; }

        public TextTone Tone { get; }

        public float Opacity { get; }

        public float Scale { get; }

        public float Degrees { get; }
    }
}
