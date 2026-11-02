using UnityEngine;
using UnityEngine.Rendering;

namespace DartGame
{
    /// <summary>Converts <see cref="MeshData"/> into Unity meshes.</summary>
    public static class MeshFactory
    {
        public static Mesh Create(MeshData data, string name, bool tangents = false)
        {
            var mesh = new Mesh { name = name };
            if (data.VertexCount > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            mesh.SetUVs(0, data.UVs);
            mesh.subMeshCount = data.SubMeshes.Count;
            for (int i = 0; i < data.SubMeshes.Count; i++)
                mesh.SetTriangles(data.SubMeshes[i], i, false);
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            return mesh;
        }
    }

    /// <summary>Converts <see cref="TextureData"/> into Unity textures.</summary>
    public static class TextureFactory
    {
        public static Texture2D Create(TextureData data, string name, bool mipmaps = true, TextureWrapMode wrap = TextureWrapMode.Repeat, bool keepReadable = false, int aniso = 8)
        {
            var tex = new Texture2D(data.Width, data.Height, TextureFormat.RGBA32, mipmaps, data.Linear);
            tex.name = name;
            tex.wrapMode = wrap;
            tex.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            tex.anisoLevel = aniso;
            tex.SetPixels32(data.Pixels);
            tex.Apply(mipmaps, !keepReadable);
            return tex;
        }

        /// <summary>Uploads changed pixels of a readable texture again.</summary>
        public static void Update(Texture2D tex, TextureData data)
        {
            tex.SetPixels32(data.Pixels);
            tex.Apply(true, false);
        }
    }

    /// <summary>
    /// Creates URP Lit materials at runtime. The base materials live in Resources/DartGame/Materials so the
    /// required shader variants (normal map, emission, transparency) are always included in builds.
    /// </summary>
    public static class MaterialFactory
    {
        static Material s_Lit, s_LitNormal, s_Emissive, s_Transparent;
        static Shader s_FallbackShader;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int LegacyColor = Shader.PropertyToID("_Color");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Glossiness = Shader.PropertyToID("_Glossiness");
        static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

        static Material Create(ref Material cache, string baseName)
        {
            if (cache == null) cache = Resources.Load<Material>("DartGame/Materials/" + baseName);
            if (cache != null) return new Material(cache);

            if (s_FallbackShader == null)
            {
                s_FallbackShader = Shader.Find("Universal Render Pipeline/Lit");
                if (s_FallbackShader == null) s_FallbackShader = Shader.Find("Standard");
            }
            return new Material(s_FallbackShader);
        }

        public static Material Lit(string name, Color color, float metallic, float smoothness, Texture albedo = null, Texture normal = null, float normalScale = 1f, Vector2? tiling = null)
        {
            var m = normal != null ? Create(ref s_LitNormal, "DG_LitNormal") : Create(ref s_Lit, "DG_Lit");
            m.name = name;
            m.SetColor(BaseColor, color);
            m.SetColor(LegacyColor, color);
            m.SetFloat(Metallic, metallic);
            m.SetFloat(Smoothness, smoothness);
            m.SetFloat(Glossiness, smoothness);
            m.SetTexture(BaseMap, albedo);
            m.SetTexture(MainTex, albedo);
            if (normal != null)
            {
                m.SetTexture(BumpMap, normal);
                m.SetFloat(BumpScale, normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (tiling.HasValue)
            {
                m.SetTextureScale(BaseMap, tiling.Value);
                m.SetTextureScale(MainTex, tiling.Value);
            }
            return m;
        }

        public static Material Emissive(string name, Color baseColor, Color emission)
        {
            var m = Create(ref s_Emissive, "DG_LitEmissive");
            m.name = name;
            m.SetColor(BaseColor, baseColor);
            m.SetColor(LegacyColor, baseColor);
            m.SetFloat(Metallic, 0f);
            m.SetFloat(Smoothness, 0.5f);
            m.SetColor(EmissionColor, emission);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static void SetEmission(Material m, Color emission)
        {
            if (m != null) m.SetColor(EmissionColor, emission);
        }

        public static Material Transparent(string name, Color color, float smoothness, float metallic = 0f)
        {
            var m = Create(ref s_Transparent, "DG_Transparent");
            m.name = name;
            m.SetColor(BaseColor, color);
            m.SetColor(LegacyColor, color);
            m.SetFloat(Metallic, metallic);
            m.SetFloat(Smoothness, smoothness);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m == null) return;
            m.SetColor(BaseColor, c);
            m.SetColor(LegacyColor, c);
        }

        public static void SetTexture(Material m, Texture t)
        {
            if (m == null) return;
            m.SetTexture(BaseMap, t);
            m.SetTexture(MainTex, t);
        }

        public static void SetEmissionTexture(Material m, Texture t)
        {
            if (m == null) return;
            m.SetTexture(EmissionMap, t);
            m.SetTexture(BaseMap, t);
            m.SetTexture(MainTex, t);
        }

        /// <summary>Swaps the normal map of a material that was created with one.</summary>
        public static void SetNormalTexture(Material m, Texture t)
        {
            if (m != null) m.SetTexture(BumpMap, t);
        }

        /// <summary>
        /// Lit material that glows with a texture (LED screens, signs). Built on the emissive base material so the
        /// emission shader variant is in the build.
        /// </summary>
        public static Material EmissiveTexture(string name, Texture texture, float intensity)
        {
            var m = Emissive(name, Color.black, new Color(intensity, intensity, intensity));
            m.SetTexture(EmissionMap, texture);
            m.SetTexture(BaseMap, texture);
            m.SetTexture(MainTex, texture);
            m.SetColor(BaseColor, new Color(0.08f, 0.08f, 0.08f));
            return m;
        }
    }
}
