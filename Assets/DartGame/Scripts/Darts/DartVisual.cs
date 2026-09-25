using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DartGame
{
    /// <summary>Shared textures used by all dart materials. Created once on the main thread.</summary>
    public static class DartTextures
    {
        public static Texture2D Knurl { get; private set; }
        public static Texture2D Carbon { get; private set; }
        public static Texture2D Machined { get; private set; }

        public static void EnsureCreated()
        {
            if (Knurl != null) return;
            Knurl = TextureFactory.Create(MaterialTextures.KnurlNormal(256), "Knurl_N");
            Carbon = TextureFactory.Create(MaterialTextures.CarbonWeave(256), "Carbon");
            Machined = TextureFactory.Create(MaterialTextures.MachinedNormal(256), "Machined_N");
        }
    }

    public static class DartMaterials
    {
        public static void FinishColor(DartDesign d, out Color color, out float metallic, out float smoothness)
        {
            metallic = 1f;
            switch (d.finish)
            {
                case BarrelFinish.BlackPvd: color = new Color(0.085f, 0.085f, 0.095f); metallic = 0.9f; smoothness = 0.58f; return;
                case BarrelFinish.Gold: color = new Color(0.96f, 0.77f, 0.4f); smoothness = 0.84f; return;
                case BarrelFinish.Blue: color = new Color(0.22f, 0.38f, 0.88f); smoothness = 0.76f; return;
                case BarrelFinish.Red: color = new Color(0.8f, 0.13f, 0.12f); smoothness = 0.74f; return;
                case BarrelFinish.Green: color = new Color(0.14f, 0.62f, 0.33f); smoothness = 0.74f; return;
                case BarrelFinish.Copper: color = new Color(0.94f, 0.58f, 0.44f); smoothness = 0.8f; return;
                case BarrelFinish.Titanium: color = new Color(0.44f, 0.45f, 0.48f); smoothness = 0.55f; return;
                case BarrelFinish.Chrome: color = new Color(0.92f, 0.92f, 0.94f); smoothness = 0.95f; return;
            }
            switch (d.barrelMaterial)
            {
                case BarrelMaterial.Brass: color = new Color(0.88f, 0.73f, 0.43f); smoothness = 0.78f; return;
                case BarrelMaterial.NickelSilver: color = new Color(0.8f, 0.8f, 0.78f); smoothness = 0.82f; return;
                case BarrelMaterial.Tungsten80: color = new Color(0.66f, 0.66f, 0.67f); smoothness = 0.66f; return;
                default: color = new Color(0.62f, 0.62f, 0.64f); smoothness = 0.63f; return;
            }
        }

        /// <summary>One material per sub-mesh of <see cref="DartMeshBuilder"/>.</summary>
        public static Material[] Create(DartDesign d, Texture2D flightTexture)
        {
            DartTextures.EnsureCreated();
            var mats = new Material[DartMeshBuilder.SubMeshCount];

            Color steel = d.tipBlack ? new Color(0.07f, 0.07f, 0.08f) : new Color(0.8f, 0.8f, 0.82f);
            float steelSmooth = d.tipBlack ? 0.5f : 0.78f;
            mats[DartMeshBuilder.SubTip] = MaterialFactory.Lit("Tip", steel, 1f, steelSmooth, null, DartTextures.Machined, 0.25f, new Vector2(1f, 3f));
            mats[DartMeshBuilder.SubTipGrip] = MaterialFactory.Lit("TipGrip", steel * 0.92f, 1f, steelSmooth * 0.8f, null, DartTextures.Knurl, 1f, new Vector2(2f, 2.4f));

            FinishColor(d, out Color barrel, out float metallic, out float smooth);
            mats[DartMeshBuilder.SubBarrel] = MaterialFactory.Lit("Barrel", barrel, metallic, smooth, null, DartTextures.Machined, 0.35f, new Vector2(1f, 4f));
            mats[DartMeshBuilder.SubGroove] = MaterialFactory.Lit("Groove", d.grooveColor, 0.25f, 0.35f);
            mats[DartMeshBuilder.SubKnurl] = MaterialFactory.Lit("Knurl", barrel * 0.95f, metallic, smooth * 0.8f, null, DartTextures.Knurl, 1.2f, new Vector2(4f, 1.8f));

            switch (d.shaftMaterial)
            {
                case ShaftMaterial.Aluminium:
                    mats[DartMeshBuilder.SubShaft] = MaterialFactory.Lit("Shaft", d.shaftColor, 0.85f, 0.62f);
                    break;
                case ShaftMaterial.Carbon:
                    mats[DartMeshBuilder.SubShaft] = MaterialFactory.Lit("Shaft", Color.Lerp(Color.white, d.shaftColor, 0.25f), 0.25f, 0.82f, DartTextures.Carbon, null, 1f, new Vector2(3f, 6f));
                    break;
                case ShaftMaterial.Titanium:
                    mats[DartMeshBuilder.SubShaft] = MaterialFactory.Lit("Shaft", Color.Lerp(new Color(0.56f, 0.57f, 0.6f), d.shaftColor, 0.35f), 1f, 0.58f);
                    break;
                default:
                    mats[DartMeshBuilder.SubShaft] = MaterialFactory.Lit("Shaft", d.shaftColor, 0f, 0.45f);
                    break;
            }
            mats[DartMeshBuilder.SubShaftTop] = MaterialFactory.Lit("ShaftTop", new Color(0.76f, 0.76f, 0.78f), 1f, 0.62f);
            mats[DartMeshBuilder.SubFlight] = MaterialFactory.Lit("Flight", Color.white, 0f, d.flightGloss ? 0.72f : 0.28f, flightTexture);
            return mats;
        }
    }

    /// <summary>Visual of one dart. The transform pivot is the centre of mass, local +Z points to the tip.</summary>
    public class DartVisual : MonoBehaviour
    {
        public DartDesign Design { get; private set; }
        public DartPhysicalModel Model { get; private set; }
        public Transform ModelTransform { get; private set; }
        public MeshRenderer Renderer { get; private set; }

        bool m_OwnsAssets;
        Mesh m_Mesh;
        Material[] m_Materials;
        Texture2D m_FlightTexture;

        struct CacheEntry
        {
            public Mesh Mesh;
            public Material[] Materials;
            public Texture2D Flight;
        }

        static readonly Dictionary<string, CacheEntry> s_Cache = new Dictionary<string, CacheEntry>();

        public Vector3 TipPosition => transform.position + transform.forward * Model.CenterOfMass;
        public Vector3 TailPosition => transform.position - transform.forward * (Model.Length - Model.CenterOfMass);

        /// <summary>Creates a dart. Cached darts share meshes/materials (match darts); uncached ones own them (workshop).</summary>
        public static DartVisual Create(DartDesign design, float detail, bool cached, Transform parent = null)
        {
            var go = new GameObject("Dart " + design.name);
            if (parent != null) go.transform.SetParent(parent, false);
            var visual = go.AddComponent<DartVisual>();
            visual.Build(design, detail, cached);
            return visual;
        }

        string m_FlightKey;

        static string FlightKey(DartDesign d) =>
            $"{d.flightShape}|{d.flightPattern}|{d.flightText}|{d.flightColorA}|{d.flightColorB}|{d.flightColorC}|{d.id}";

        public void Build(DartDesign design, float detail, bool cached)
        {
            // Regenerating the printed flight is the slow part of a rebuild: keep it if the print did not change.
            Texture2D reuseFlight = null;
            if (m_OwnsAssets && !cached && m_FlightTexture != null && m_FlightKey == FlightKey(design))
            {
                reuseFlight = m_FlightTexture;
                m_FlightTexture = null;
            }
            ReleaseOwnedAssets();
            Design = design;
            Model = DartPhysicalModel.Compute(design);

            if (ModelTransform == null)
            {
                var model = new GameObject("Model");
                model.transform.SetParent(transform, false);
                ModelTransform = model.transform;
                model.AddComponent<MeshFilter>();
                Renderer = model.AddComponent<MeshRenderer>();
                Renderer.shadowCastingMode = ShadowCastingMode.On;
                Renderer.receiveShadows = true;
            }
            ModelTransform.localPosition = new Vector3(0f, 0f, Model.CenterOfMass);
            ModelTransform.localRotation = Quaternion.identity;

            string key = design.VisualKey() + "|" + detail.ToString("0.00");
            if (cached && s_Cache.TryGetValue(key, out var entry) && entry.Mesh != null)
            {
                m_Mesh = entry.Mesh;
                m_Materials = entry.Materials;
                m_OwnsAssets = false;
            }
            else
            {
                var data = DartMeshBuilder.Build(design, detail);
                m_Mesh = MeshFactory.Create(data, "Dart_" + design.name, true);
                m_FlightTexture = reuseFlight != null ? reuseFlight : TextureFactory.Create(MaterialTextures.Flight(design, 512), "Flight_" + design.name, true, TextureWrapMode.Clamp);
                m_FlightKey = FlightKey(design);
                reuseFlight = null;
                m_Materials = DartMaterials.Create(design, m_FlightTexture);
                if (cached)
                {
                    s_Cache[key] = new CacheEntry { Mesh = m_Mesh, Materials = m_Materials, Flight = m_FlightTexture };
                    m_OwnsAssets = false;
                }
                else
                {
                    m_OwnsAssets = true;
                }
            }

            if (reuseFlight != null) Destroy(reuseFlight);
            ModelTransform.GetComponent<MeshFilter>().sharedMesh = m_Mesh;
            Renderer.sharedMaterials = m_Materials;
        }

        public void SetCastShadows(bool on)
        {
            if (Renderer != null) Renderer.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        void ReleaseOwnedAssets()
        {
            if (!m_OwnsAssets) return;
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_FlightTexture != null) Destroy(m_FlightTexture);
            if (m_Materials != null)
                foreach (var m in m_Materials)
                    if (m != null) Destroy(m);
            m_Mesh = null;
            m_FlightTexture = null;
            m_Materials = null;
            m_OwnsAssets = false;
        }

        void OnDestroy()
        {
            ReleaseOwnedAssets();
        }

        /// <summary>Drops cached assets of designs that changed (e.g. after editing in the workshop).</summary>
        public static void ClearCache()
        {
            foreach (var e in s_Cache.Values)
            {
                if (e.Mesh != null) Destroy(e.Mesh);
                if (e.Flight != null) Destroy(e.Flight);
                if (e.Materials != null)
                    foreach (var m in e.Materials)
                        if (m != null) Destroy(m);
            }
            s_Cache.Clear();
        }
    }
}
