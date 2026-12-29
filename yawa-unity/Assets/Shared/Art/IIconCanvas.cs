namespace Yawa.Shared.Art
{
    /// <summary>
    /// Simgeler 0-100 birimlik kareye çizilir. Motordan bağımsız olduğu için
    /// aynı çizim hem oyunda hem Unity dışındaki önizlemede kullanılabilir.
    /// </summary>
    public interface IIconCanvas
    {
        void Circle(string hexColor, float centerX, float centerY, float radius);

        void RoundRect(string hexColor, float x, float y, float width, float height, float radius);

        /// <summary>Noktalar x, y sırasıyla ardışık verilir.</summary>
        void Polygon(string hexColor, params float[] points);
    }
}
