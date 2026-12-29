namespace Yawa.Shared.Text
{
    /// <summary>
    /// Büyük/küçük harf dönüşümü cihaz diline bırakılmaz:
    /// İngilizce telefonda "indirim" yanlışlıkla "INDIRIM" olurdu.
    /// </summary>
    public static class TurkishText
    {
        public static string ToUpper(string text) =>
            text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();

        public static string ToLower(string text) =>
            text.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();

        public static bool ContainsIgnoreCase(string text, string query) =>
            ToLower(text).Contains(ToLower(query.Trim()));
    }
}
