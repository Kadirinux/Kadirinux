using System.Runtime.InteropServices;
using Yawa.Companions.Core;

/// <summary>Çizilmiş katmanları render.cjs'in okuyacağı ikili dosyaya yazar.</summary>
internal static class FrameFile
{
    public static void Write(string path, float width, float height, params Painter[] layers)
    {
        using var file = new BinaryWriter(File.Create(path));
        file.Write(width);
        file.Write(height);
        file.Write(layers.Length);
        foreach (Painter layer in layers)
        {
            int padded = layer.IndexCount + (layer.IndexCount % 2);
            file.Write(layer.VertexCount);
            file.Write(padded);
            for (int i = 0; i < layer.VertexCount; i++)
            {
                file.Write(MemoryMarshal.AsBytes(layer.Positions.AsSpan(i, 1)));
                file.Write(MemoryMarshal.AsBytes(layer.Colors.AsSpan(i, 1)));
            }

            file.Write(MemoryMarshal.AsBytes(layer.Indices.AsSpan(0, padded)));
        }
    }
}
