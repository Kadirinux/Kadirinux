using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Yawa.Bazaar.Core;
using Yawa.Companions.Core;
using Yawa.Feedback.Core;

/// <summary>Tarayıcı ile oyun arasındaki ince köprü; Unity'de aynı işi BazaarHost yapar.</summary>
public static partial class Host
{
    private const int PointBytes = 8;
    private const int InkBytes = 16;

    private static readonly List<string> Beats = new();
    private static BazaarGame game = new(null, false, 0);
    private static Painter layer = new();
    private static byte[] bytes = Array.Empty<byte>();
    private static string pendingSave = string.Empty;

    public static void Main()
    {
    }

    [JSExport]
    public static void Start(string save, bool reducedMotion, int today)
    {
        game = new BazaarGame(save, reducedMotion, today);
        game.SoundRequested += (cue, pitch, volume) => Beats.Add(string.Create(CultureInfo.InvariantCulture, $"s:{(int)cue}:{pitch:0.###}:{volume:0.##}"));
        game.HapticRequested += cue => Beats.Add($"h:{cue}");
        game.SaveRequested += text => pendingSave = text;
    }

    [JSExport]
    public static void Resize(double height, double safeTop, double safeBottom, double pixelSize) =>
        game.Resize((float)height, (float)safeTop, (float)safeBottom, (float)pixelSize);

    /// <returns>Arka plan yenilendiyse doğru.</returns>
    [JSExport]
    public static bool Frame(double seconds)
    {
        game.Update((float)seconds);
        return game.Paint();
    }

    [JSExport] public static void Down(double x, double y) => game.PointerDown((float)x, (float)y);
    [JSExport] public static void Up(double x, double y) => game.PointerUp((float)x, (float)y);
    [JSExport] public static void Cancel() => game.PointerCancel();
    [JSExport] public static bool Back() => game.Back();

    [JSExport]
    public static string TakeBeats()
    {
        string beats = string.Join('|', Beats);
        Beats.Clear();
        return beats;
    }

    [JSExport]
    public static string TakeSave()
    {
        string save = pendingSave;
        pendingSave = string.Empty;
        return save;
    }

    [JSExport] public static int SoundCount() => Enum.GetValues<SoundCue>().Length;
    [JSExport] public static byte[] Sound(int index) => MemoryMarshal.AsBytes<float>(SoundBank.Render((SoundCue)index)).ToArray();

    /// <summary>0 arka plan, 1 sahne, 2 tezgâh, 3 efektler.</summary>
    [JSExport]
    public static int PickLayer(int index)
    {
        layer = index switch { 0 => game.BackLayer, 1 => game.FrontLayer, 2 => game.DeskLayer, _ => game.TopLayer };
        return layer.VertexCount;
    }

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Points() => Copy(MemoryMarshal.AsBytes(layer.Positions.AsSpan(0, layer.VertexCount)), layer.VertexCount * PointBytes);

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Inks() => Copy(MemoryMarshal.AsBytes(layer.Colors.AsSpan(0, layer.VertexCount)), layer.VertexCount * InkBytes);

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Indices() => Copy(MemoryMarshal.AsBytes(layer.Indices.AsSpan(0, layer.IndexCount)), layer.IndexCount * 2);

    private static ArraySegment<byte> Copy(ReadOnlySpan<byte> source, int length)
    {
        if (bytes.Length < length)
        {
            bytes = new byte[length * 2];
        }

        source.CopyTo(bytes);
        return new ArraySegment<byte>(bytes, 0, length);
    }
}
