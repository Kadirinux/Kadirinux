using System;
using System.Text;

namespace Yawa.Companions.Core
{
    /// <summary>Tek bir sesin ağız biçimi. Open 0-1, Wide -1 (büzük) ile 1 (yayvan) arası.</summary>
    public readonly struct Viseme
    {
        public readonly float Open;
        public readonly float Wide;

        public Viseme(float open, float wide)
        {
            Open = open;
            Wide = wide;
        }

        /// <summary>Türkçe harfin ağız biçimi. Ünlüler ağzı açar; o, ö, u, ü büzer; b, m, p kapatır.</summary>
        public static Viseme For(char letter)
        {
            switch (letter)
            {
                case 'a': case 'A': case 'â': return new Viseme(0.85f, 0.15f);
                case 'e': case 'E': return new Viseme(0.6f, 0.5f);
                case 'ı': case 'I': return new Viseme(0.35f, 0.2f);
                case 'i': case 'İ': case 'î': return new Viseme(0.3f, 0.8f);
                case 'o': case 'O': return new Viseme(0.65f, -0.7f);
                case 'ö': case 'Ö': return new Viseme(0.55f, -0.75f);
                case 'u': case 'U': case 'û': return new Viseme(0.35f, -0.95f);
                case 'ü': case 'Ü': return new Viseme(0.3f, -1f);
                case 'b': case 'B': case 'm': case 'M': case 'p': case 'P': return new Viseme(0f, 0f);
                case 'f': case 'F': case 'v': case 'V': return new Viseme(0.12f, 0.1f);
                default: return char.IsLetterOrDigit(letter) ? new Viseme(0.25f, 0.1f) : new Viseme(0f, 0f);
            }
        }
    }

    /// <summary>
    /// Metni harf harf açar ve o anki harften ağız biçimi üretir. Tam metin baştan bellidir;
    /// görünüm katmanı henüz sırası gelmeyen harfleri saydam yazarak satırların zıplamasını önler.
    /// </summary>
    public sealed class Typewriter
    {
        private const float CommaPause = 0.08f;
        private const float SentencePause = 0.18f;

        private string _text = string.Empty;
        private float _wait;
        private float _secondsPerLetter = 1f / 45f;
        private Viseme _mouth;

        public string Text => _text;
        public int VisibleCount { get; private set; }
        public bool IsComplete => VisibleCount >= _text.Length;
        public Viseme Mouth => _mouth;

        public void Start(string text, float lettersPerSecond)
        {
            if (lettersPerSecond <= 0f) throw new ArgumentOutOfRangeException(nameof(lettersPerSecond));
            _text = text ?? string.Empty;
            _secondsPerLetter = 1f / lettersPerSecond;
            VisibleCount = 0;
            _wait = 0f;
            _mouth = default;
        }

        public void Complete() => VisibleCount = _text.Length;

        public void Update(float deltaTime)
        {
            _wait -= deltaTime;
            while (_wait <= 0f && !IsComplete)
            {
                VisibleCount++;
                _wait += _secondsPerLetter + PauseAfter(VisibleCount - 1);
            }

            Viseme target = IsComplete || _wait > _secondsPerLetter * 1.5f ? default : Viseme.For(_text[VisibleCount - 1]);
            // Ağız harften harfe atlamasın diye yumuşatılır (yaklaşık 60 ms).
            float follow = 1f - (float)Math.Exp(-deltaTime / 0.045f);
            _mouth = new Viseme(Maths.Lerp(_mouth.Open, target.Open, follow), Maths.Lerp(_mouth.Wide, target.Wide, follow));
        }

        private float PauseAfter(int index)
        {
            // "1.250" gibi sayıların içindeki nokta duraklatmaz: ardından boşluk gelmeli.
            if (index + 1 >= _text.Length || !char.IsWhiteSpace(_text[index + 1])) return 0f;
            switch (_text[index])
            {
                case ',': case ';': case ':': return CommaPause;
                case '.': case '!': case '?': case '…': return SentencePause;
                default: return 0f;
            }
        }
    }

    /// <summary>Kültür ayarına bağlı olmayan Türkçe sayı yazımı (cihaz dili İngilizce olsa da aynı kalır).</summary>
    public static class TurkishFormat
    {
        /// <summary>1250.5 → "1.250,5". En çok iki ondalık basamak yazar.</summary>
        public static string Number(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            decimal rounded = Math.Round((decimal)Math.Abs(value), 2, MidpointRounding.AwayFromZero);
            long whole = (long)rounded;
            int cents = (int)((rounded - whole) * 100m);
            var text = new StringBuilder(whole.ToString(System.Globalization.CultureInfo.InvariantCulture));
            for (int i = text.Length - 3; i > 0; i -= 3) text.Insert(i, '.');
            if (value < 0 && rounded > 0) text.Insert(0, '−');
            if (cents == 0) return text.ToString();
            text.Append(',').Append((char)('0' + cents / 10));
            if (cents % 10 != 0) text.Append((char)('0' + cents % 10));
            return text.ToString();
        }
    }
}
