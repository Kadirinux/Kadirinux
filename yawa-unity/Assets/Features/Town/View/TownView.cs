using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Yawa.Town.Core;
using Numeric = System.Numerics;

namespace Yawa.Town
{
    /// <summary>Çarşının sahnesi: ışık, kamera, yapılar, kalabalık ve mallar. Arayüz bunun üstünde durur.</summary>
    public sealed class TownView : MonoBehaviour
    {
        private const string SHADER_RESOURCE = "YawaTownPaint";
        private const float CAMERA_DISTANCE = 70f;
        private const float SHADOW_DISTANCE = 110f;
        private const float FLIGHT_SECONDS = 0.75f;
        private const float CAST_SCALE = 1.12f;
        private const float STALL_GOOD_SCALE = 0.56f;
        private const float PILE_GOOD_SCALE = 0.6f;
        private const float SINGLE_GOOD_SCALE = 0.95f;
        private const int MAX_STALL_GOODS = 3;

        private static readonly Color SunColor = new Color32(0xFF, 0xE9, 0xC4, 0xFF);
        private static readonly Color SkyColor = new Color32(0xDC, 0xEC, 0xFF, 0xFF);
        private static readonly Color GroundColor = new Color32(0xA9, 0x9C, 0x6A, 0xFF);
        private static readonly int TintProperty = Shader.PropertyToID("_Tint");

        /// <summary>Eşlikçilerin durduğu yer: karakter, yapı, sağa ve öne kaydırma.</summary>
        private static readonly (string Id, string Place, float Side, float Front)[] CastSpots =
        {
            ("tombik", TownLayout.SHOP, -3.35f, 0.9f),
            ("fiyaka", TownLayout.DEPOT, 3.6f, 1.2f),
            ("hesna", TownLayout.SQUARE, -2.75f, 1.7f),
            ("telas", TownLayout.SQUARE, 2.75f, 1.7f),
        };

        private static readonly Numeric.Vector3 TeaTableSpot = new Numeric.Vector3(3.75f, 0f, 0.5f);

        /// <summary>Paletteki malların yerleri: dört alta, iki üste.</summary>
        private static readonly Numeric.Vector3[] Pile =
        {
            new Numeric.Vector3(-0.3f, 0f, 0.22f), new Numeric.Vector3(0.3f, 0f, 0.22f), new Numeric.Vector3(-0.3f, 0f, -0.28f),
            new Numeric.Vector3(0.3f, 0f, -0.28f), new Numeric.Vector3(0f, 0.42f, 0f), new Numeric.Vector3(0f, 0.84f, 0f),
        };

        private readonly TownMeshes meshes = new TownMeshes();
        private readonly TownCrowd crowd = new TownCrowd();
        private readonly List<GameObject> goods = new List<GameObject>();
        private Material paint = null!;
        private Camera eye = null!;
        private CrowdLayer[] peopleLayers = Array.Empty<CrowdLayer>();
        private CrowdLayer crateLayer = null!;
        private TownFrame from;
        private TownFrame to;
        private float flight = 1f;
        private bool hasFrame;

        /// <summary>Hareketi azalt ayarı açıkken kalabalık durur, kamera uçmadan geçer.</summary>
        public bool IsCalm { get; set; }

        public static TownView Create()
        {
            var host = new GameObject("Çarşı");
            DontDestroyOnLoad(host);
            return host.AddComponent<TownView>();
        }

        public void SetMarket(string productId, int supply, int dailyDemand) => crowd.SetMarket(productId, supply, dailyDemand);

        public void SetPodium(IReadOnlyList<bool> isPlayer)
        {
            crowd.SetPodium(isPlayer);
            DressPeople();
        }

        public void SendShopper(int stallIndex) => crowd.SendShopper(stallIndex);

        /// <summary>Tezgâhtaki ilanlar ve depodaki mallar adetleri kadar görünür.</summary>
        public void SetGoods(IReadOnlyList<(string ProductId, int Quantity)> stall, IReadOnlyList<(string ProductId, int Quantity)> depot)
        {
            foreach (GameObject item in goods)
            {
                Destroy(item);
            }

            goods.Clear();
            TownPlace shop = Find(TownLayout.SHOP), storage = Find(TownLayout.DEPOT);
            for (int k = 0; k < Math.Min(stall.Count, TownLayout.StallSlots.Count); k++)
            {
                int shown = Math.Min(MAX_STALL_GOODS, stall[k].Quantity);
                for (int i = 0; i < shown; i++)
                {
                    var offset = new Numeric.Vector3((i - ((shown - 1) / 2f)) * 0.46f, 0f, i % 2 == 0 ? 0.1f : -0.12f);
                    goods.Add(AddSolid(TownModels.ForGood(stall[k].ProductId), shop.ToTown(TownLayout.StallSlots[k] + offset), shop.Turn, STALL_GOOD_SCALE));
                }
            }

            for (int k = 0; k < Math.Min(depot.Count, TownLayout.DepotSlots.Count); k++)
            {
                bool isSingle = depot[k].Quantity == 1;
                for (int i = 0; i < Math.Min(Pile.Length, depot[k].Quantity); i++)
                {
                    Numeric.Vector3 offset = isSingle ? Numeric.Vector3.Zero : Pile[i];
                    goods.Add(AddSolid(TownModels.ForGood(depot[k].ProductId), storage.ToTown(TownLayout.DepotSlots[k] + offset), storage.Turn + (i * 0.3f), isSingle ? SINGLE_GOOD_SCALE : PILE_GOOD_SCALE));
                }
            }
        }

        /// <summary>Kamerayı bir sekmenin yerine uçurur. Paylar, arayüzün üstten ve alttan örttüğü ekran oranıdır.</summary>
        public void Look(string viewId, float topShare, float bottomShare)
        {
            TownFrame target = TownFrame.For(viewId, Screen.height / (float)Screen.width, topShare, bottomShare);
            from = hasFrame ? CurrentFrame() : target;
            to = target;
            flight = IsCalm || !hasFrame ? 1f : 0f;
            hasFrame = true;
            Aim();
        }

        /// <summary>Mahalledeki yerin ekrandaki noktası (piksel, sol alt köşeden). Tabelalar buraya oturur.</summary>
        public Vector2 GetSignPoint(string placeId)
        {
            TownPlace place = Find(placeId);
            return eye.WorldToScreenPoint(TownMeshes.ToUnity(new Numeric.Vector3(place.X, place.SignHeight, place.Z)));
        }

        private static TownPlace Find(string id) => TownLayout.Places.First(place => place.Id == id);

        private void Awake()
        {
            paint = new Material(Resources.Load<Shader>(SHADER_RESOURCE)) { enableInstancing = true, hideFlags = HideFlags.DontSave };
            CreateLight();
            CreateCamera();
            AddSolid(TownModels.STREETS, Numeric.Vector3.Zero, 0f);
            foreach (TownPlace place in TownLayout.Places)
            {
                AddSolid(TownModels.ForPlace(place.Id), new Numeric.Vector3(place.X, 0f, place.Z), place.Turn);
            }

            TownPlace shop = Find(TownLayout.SHOP);
            AddSolid(TownModels.TEA_TABLE, shop.ToTown(TeaTableSpot), shop.Turn);
            foreach ((string id, string placeId, float side, float front) in CastSpots)
            {
                TownPlace place = Find(placeId);
                AddSolid(TownModels.ForCast(id), place.ToTown(new Numeric.Vector3(side, 0f, front)), place.Turn, CAST_SCALE);
            }

            peopleLayers = new[] { TownModels.PERSON_BODY, TownModels.PERSON_HEAD, TownModels.PERSON_HAIR }
                .Select(name => new CrowdLayer(meshes.GetTinted(name), paint, crowd.People.Count))
                .ToArray();
            crateLayer = new CrowdLayer(meshes.Get(TownModels.CRATE), paint, crowd.Crates.Count);
            DressPeople();
        }

        private void Update()
        {
            if (flight < 1f)
            {
                flight = Mathf.Min(1f, flight + (Time.unscaledDeltaTime / FLIGHT_SECONDS));
                Aim();
            }

            crowd.Advance(IsCalm ? 0f : Time.unscaledDeltaTime);
            foreach (CrowdLayer layer in peopleLayers)
            {
                layer.Draw(crowd.People);
            }

            crateLayer.Draw(crowd.Crates);
        }

        private void OnDestroy()
        {
            meshes.Dispose();
            Destroy(paint);
        }

        private void CreateLight()
        {
            var sun = new GameObject("Güneş").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = SunColor;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(TownMeshes.ToUnity(new Numeric.Vector3(26f, -34f, -4f)));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SkyColor;
            RenderSettings.ambientEquatorColor = Color.Lerp(SkyColor, GroundColor, 0.5f);
            RenderSettings.ambientGroundColor = GroundColor;

            // Kamera mahalleye uzaktan bakar; varsayılan uzaklıkta hiç gölge düşmez.
            QualitySettings.shadowDistance = SHADOW_DISTANCE;
        }

        private void CreateCamera()
        {
            eye = new GameObject("Çarşı Kamerası").AddComponent<Camera>();
            eye.transform.SetParent(transform, false);
            eye.orthographic = true;
            eye.nearClipPlane = 1f;
            eye.farClipPlane = SHADOW_DISTANCE;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = TownMeshes.ToColor(TownPalette.GRASS);
        }

        private TownFrame CurrentFrame() => TownFrame.Lerp(from, to, Mathf.SmoothStep(0f, 1f, flight));

        private void Aim()
        {
            TownFrame frame = CurrentFrame();
            float side = Mathf.Cos(TownFrame.TILT) / Mathf.Sqrt(2f);
            Vector3 toCamera = TownMeshes.ToUnity(new Numeric.Vector3(side, Mathf.Sin(TownFrame.TILT), side));
            Quaternion rotation = Quaternion.LookRotation(-toCamera);
            Vector3 position = TownMeshes.ToUnity(frame.Focus) + (toCamera * CAMERA_DISTANCE) + (rotation * Vector3.up * frame.Lift);
            eye.transform.SetPositionAndRotation(position, rotation);
            eye.orthographicSize = frame.Width * Screen.height / Screen.width / 2f;
        }

        private GameObject AddSolid(string model, Numeric.Vector3 position, float turn, float scale = 1f)
        {
            var solid = new GameObject(model);
            solid.transform.SetParent(transform, false);
            solid.transform.SetPositionAndRotation(TownMeshes.ToUnity(position), TownMeshes.ToUnity(turn));
            solid.transform.localScale = Vector3.one * scale;
            solid.AddComponent<MeshFilter>().sharedMesh = meshes.Get(model);
            solid.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return solid;
        }

        private void DressPeople()
        {
            if (peopleLayers.Length == 0)
            {
                return;
            }

            for (int i = 0; i < crowd.Outfits.Count; i++)
            {
                TownOutfit outfit = crowd.Outfits[i];
                peopleLayers[0].SetTint(i, TownMeshes.ToColor(outfit.Coat));
                peopleLayers[1].SetTint(i, TownMeshes.ToColor(outfit.Skin));
                peopleLayers[2].SetTint(i, TownMeshes.ToColor(outfit.Hair));
            }
        }

        /// <summary>Aynı ağı çok yerde tek çağrıyla çizer; yüz kişi yüz ayrı nesne olmaz.</summary>
        private sealed class CrowdLayer
        {
            private readonly Mesh mesh;
            private readonly Material material;
            private readonly Matrix4x4[] places;
            private readonly Vector4[] tints;
            private readonly Vector4[] shownTints;
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();

            public CrowdLayer(Mesh mesh, Material material, int count)
            {
                this.mesh = mesh;
                this.material = material;
                places = new Matrix4x4[count];
                tints = Enumerable.Repeat(Vector4.one, count).ToArray();
                shownTints = new Vector4[count];
            }

            // Vektör dizisi renk dönüşümünden geçmez; doğrusal değere burada çevrilir.
            public void SetTint(int index, Color color) => tints[index] = color.linear;

            public void Draw(IReadOnlyList<TownPose> poses)
            {
                int count = 0;
                for (int i = 0; i < poses.Count; i++)
                {
                    TownPose pose = poses[i];
                    if (!pose.IsVisible)
                    {
                        continue;
                    }

                    places[count] = Matrix4x4.TRS(TownMeshes.ToUnity(pose.Position), TownMeshes.ToUnity(pose.Turn), Vector3.one * pose.Scale);
                    shownTints[count++] = tints[i];
                }

                if (count == 0)
                {
                    return;
                }

                properties.SetVectorArray(TintProperty, shownTints);
                Graphics.DrawMeshInstanced(mesh, 0, material, places, count, properties, ShadowCastingMode.On, receiveShadows: true);
            }
        }
    }
}
