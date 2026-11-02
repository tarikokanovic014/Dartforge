using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DartGame
{
    /// <summary>
    /// The dartboard in the scene: builds the visuals, converts between world and board space, keeps track of
    /// the darts that are currently stuck in it and stamps the holes they leave behind.
    /// The board is never rotated: its face is the plane z = transform.position.z facing −Z.
    /// </summary>
    public class Dartboard : MonoBehaviour
    {
        public readonly List<DartProjectile> StuckDarts = new List<DartProjectile>();

        TextureData m_Albedo;
        Texture2D m_AlbedoTexture, m_NormalTexture;
        Material m_Face;
        readonly List<Vector2> m_PendingHoles = new List<Vector2>();
        int m_HoleSeed = 1;

        // Parts that change with the board appearance.
        readonly List<GameObject> m_StyleParts = new List<GameObject>();
        readonly List<Object> m_StyleAssets = new List<Object>();
        Texture2D m_FoamNormal;
        public BoardAppearance Appearance { get; private set; } = BoardAppearance.Default;

        public float FaceZ => transform.position.z;
        public Vector3 Center => transform.position;

        public Vector2 ToBoard(Vector3 world) => new Vector2(world.x - transform.position.x, world.y - transform.position.y);

        public Vector3 ToWorld(Vector2 board, float depth = 0f) => new Vector3(transform.position.x + board.x, transform.position.y + board.y, transform.position.z + depth);

        public void Build(SisalTextureGenerator.Result sisal, BoardAppearance appearance)
        {
            SetFace(sisal);
            var sideTex = TextureFactory.Create(MaterialTextures.SisalSide(512, 64, 7), "Sisal_Side");
            var side = MaterialFactory.Lit("Board Side", Color.white, 0f, 0.1f, sideTex, null, 1f, new Vector2(8f, 1f));
            m_FoamNormal = TextureFactory.Create(MaterialTextures.FoamNormal(256, 3), "Foam_N");
            AddPart("Board", DartboardMeshes.Body(), new[] { m_Face, side }, true, transform);

            ApplyAppearance(appearance);

            // Proxy collider for darts that fall off the board.
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, BoardGeometry.BoardThickness * 0.5f);
            col.size = new Vector3(DartboardMeshes.SurroundOuterRadius * 2f, DartboardMeshes.SurroundOuterRadius * 2f, BoardGeometry.BoardThickness);
        }

        /// <summary>Puts a new printed face on the board (other colours). Old dart holes are gone with it.</summary>
        public void SetFace(SisalTextureGenerator.Result sisal)
        {
            var oldAlbedo = m_AlbedoTexture;
            var oldNormal = m_NormalTexture;
            m_Albedo = sisal.Albedo;
            m_AlbedoTexture = TextureFactory.Create(sisal.Albedo, "Sisal_Albedo", true, TextureWrapMode.Clamp, true, 16);
            m_NormalTexture = TextureFactory.Create(sisal.Normal, "Sisal_Normal", true, TextureWrapMode.Clamp, false, 16);
            if (m_Face == null) m_Face = MaterialFactory.Lit("Board Face", Color.white, 0f, 0.14f, m_AlbedoTexture, m_NormalTexture, 1f);
            else
            {
                MaterialFactory.SetTexture(m_Face, m_AlbedoTexture);
                MaterialFactory.SetNormalTexture(m_Face, m_NormalTexture);
            }
            m_PendingHoles.Clear();
            if (oldAlbedo != null) Destroy(oldAlbedo);
            if (oldNormal != null) Destroy(oldNormal);
        }

        /// <summary>Rebuilds spider, number ring and catch ring for the chosen look (the face colours need <see cref="SetFace"/>).</summary>
        public void ApplyAppearance(BoardAppearance look)
        {
            Appearance = look;
            foreach (var go in m_StyleParts) if (go != null) Destroy(go);
            m_StyleParts.Clear();
            foreach (var a in m_StyleAssets) if (a != null) Destroy(a);
            m_StyleAssets.Clear();

            Material Track(Material m) { m_StyleAssets.Add(m); return m; }

            bool blackSpider = look.Spider == SpiderStyle.Black;
            var wire = Track(MaterialFactory.Lit("Spider Wire", BoardPalette.Wire(look.Spider), blackSpider ? 0.6f : 1f, blackSpider ? 0.45f : 0.72f, null, DartTextures.Machined, 0.3f));
            m_StyleParts.Add(AddPart("Spider", DartboardMeshes.Spider(look.Spider), new[] { wire }, true, transform).gameObject);

            if (look.Numbers == NumberRingStyle.PrintedWhite)
            {
                var plate = Track(MaterialFactory.Lit("Number Plate", new Color(0.03f, 0.03f, 0.033f), 0f, 0.35f));
                var print = Track(MaterialFactory.Lit("Number Print", BoardPalette.NumberColor(look.Numbers), 0f, 0.3f));
                m_StyleParts.Add(AddPart("Number Plate", DartboardMeshes.NumberPlate(), new[] { plate }, false, transform).gameObject);
                var numbers = AddPart("Numbers", DartboardMeshes.PrintedNumbers(), new[] { print }, false, transform);
                numbers.shadowCastingMode = ShadowCastingMode.Off;
                m_StyleParts.Add(numbers.gameObject);
            }
            else
            {
                var numberWire = Track(MaterialFactory.Lit("Number Wire", BoardPalette.NumberColor(look.Numbers), 1f, 0.7f, null, DartTextures.Machined, 0.3f));
                m_StyleParts.Add(AddPart("Numbers", DartboardMeshes.Numbers(), new[] { numberWire }, true, transform).gameObject);
            }

            var foam = Track(MaterialFactory.Lit("Surround Foam", BoardPalette.Surround(look.Surround), 0f, 0.22f, null, m_FoamNormal, 0.6f, new Vector2(1f, 1f)));
            m_StyleParts.Add(AddPart("Surround", DartboardMeshes.Surround(), new[] { foam }, true, transform).gameObject);
            if (look.Logo)
            {
                var print = Track(MaterialFactory.Lit("Surround Print", BoardPalette.LogoPrint(look.Surround), 0f, 0.3f));
                var r = AddPart("Surround Print", DartboardMeshes.SurroundPrint(), new[] { print }, false, transform);
                r.shadowCastingMode = ShadowCastingMode.Off;
                m_StyleParts.Add(r.gameObject);
            }
        }

        MeshRenderer AddPart(string name, MeshData data, Material[] materials, bool tangents, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = MeshFactory.Create(data, name, tangents);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            if (parent == transform && name != "Board") m_StyleAssets.Add(mesh);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return r;
        }

        public HitResult Score(Vector2 boardPoint) => BoardGeometry.Score(boardPoint);

        public void RegisterStuck(DartProjectile dart)
        {
            if (!StuckDarts.Contains(dart)) StuckDarts.Add(dart);
        }

        public void Unregister(DartProjectile dart)
        {
            StuckDarts.Remove(dart);
        }

        /// <summary>Queues a hole; holes become visible when <see cref="FlushHoles"/> is called (darts pulled).</summary>
        public void AddHole(Vector2 boardPoint)
        {
            if (boardPoint.magnitude < BoardGeometry.BoardRadius) m_PendingHoles.Add(boardPoint);
        }

        public void FlushHoles()
        {
            if (m_PendingHoles.Count == 0 || m_Albedo == null) return;
            foreach (var p in m_PendingHoles)
                SisalTextureGenerator.StampHole(m_Albedo, p, 0.00042f, m_HoleSeed++);
            m_PendingHoles.Clear();
            TextureFactory.Update(m_AlbedoTexture, m_Albedo);
        }
    }
}
