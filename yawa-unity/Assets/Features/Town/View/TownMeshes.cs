using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Yawa.Town.Core;
using Numeric = System.Numerics;

namespace Yawa.Town
{
    /// <summary>Çekirdekteki modelleri Unity ağına çevirir. Her model bir kez üretilir.</summary>
    internal sealed class TownMeshes : IDisposable
    {
        private const int VERTICES_PER_TRIANGLE = 3;
        private const byte OPAQUE = 255;

        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        public Mesh Get(string name)
        {
            if (!meshes.TryGetValue(name, out Mesh mesh))
            {
                mesh = Build(name, isTinted: false);
                meshes.Add(name, mesh);
            }

            return mesh;
        }

        /// <summary>Rengi dışarıdan verilen parça; köşeleri beyazdır.</summary>
        public Mesh GetTinted(string name)
        {
            string key = name + ":tinted";
            if (!meshes.TryGetValue(key, out Mesh mesh))
            {
                mesh = Build(name, isTinted: true);
                meshes.Add(key, mesh);
            }

            return mesh;
        }

        public void Dispose()
        {
            foreach (Mesh mesh in meshes.Values)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            meshes.Clear();
        }

        // Çekirdek sağ elli, Unity sol ellidir: z ters çevrilir.
        public static Vector3 ToUnity(Numeric.Vector3 point) => new Vector3(point.X, point.Y, -point.Z);

        public static Quaternion ToUnity(float turn) => Quaternion.Euler(0f, -turn * Mathf.Rad2Deg, 0f);

        public static Color32 ToColor(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, OPAQUE);

        private static Mesh Build(string name, bool isTinted)
        {
            MeshSketch sketch = TownModels.Draw(name);
            int count = sketch.Positions.Count;
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var colors = new Color32[count];
            var triangles = new int[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = ToUnity(sketch.Positions[i]);
                normals[i] = ToUnity(sketch.Normals[i]);
                colors[i] = isTinted ? new Color32(OPAQUE, OPAQUE, OPAQUE, OPAQUE) : ToColor(sketch.Colors[i]);

                // Aynalama üçgenin yönünü de çevirir; köşe sırası ters dizilmezse yüzeyler görünmez olur.
                triangles[i] = i - (i % VERTICES_PER_TRIANGLE) + (VERTICES_PER_TRIANGLE - 1 - (i % VERTICES_PER_TRIANGLE));
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(markNoLongerReadable: true);
            return mesh;
        }
    }
}
