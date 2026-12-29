using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;

namespace Yawa.Companions
{
    /// <summary>Core'un ürettiği köşe renkli üçgenleri UI Toolkit ağına kopyalar.</summary>
    internal static class PainterMesh
    {
        /// <param name="origin">Çizim uzayındaki (0,0) noktasının öğe içindeki yeri.</param>
        public static void Write(MeshGenerationContext context, Painter painter, Vector2 origin, float scale)
        {
            if (painter.VertexCount == 0 || painter.IndexCount == 0) return;
            MeshWriteData mesh = context.Allocate(painter.VertexCount, painter.IndexCount);
            var vertex = new Vertex();
            for (int i = 0; i < painter.VertexCount; i++)
            {
                Point point = painter.Positions[i];
                Ink ink = painter.Colors[i];
                vertex.position = new Vector3(origin.x + point.X * scale, origin.y + point.Y * scale, Vertex.nearZ);
                vertex.tint = new Color(ink.R, ink.G, ink.B, ink.A);
                mesh.SetNextVertex(vertex);
            }

            for (int i = 0; i < painter.IndexCount; i++) mesh.SetNextIndex(painter.Indices[i]);
        }

        /// <summary>Bir ekran pikselinin öğe birimi cinsinden boyu; kenar yumuşatma buna göre ayarlanır.</summary>
        public static float PixelSize(VisualElement element) => 1f / Mathf.Max(element.scaledPixelsPerPoint, 0.5f);
    }
}
