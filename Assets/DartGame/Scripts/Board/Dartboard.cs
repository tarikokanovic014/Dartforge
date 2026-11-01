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
        Texture2D m_AlbedoTexture;
        readonly List<Vector2> m_PendingHoles = new List<Vector2>();
        int m_HoleSeed = 1;

        public float FaceZ => transform.position.z;
        public Vector3 Center => transform.position;

        public Vector2 ToBoard(Vector3 world) => new Vector2(world.x - transform.position.x, world.y - transform.position.y);

        public Vector3 ToWorld(Vector2 board, float depth = 0f) => new Vector3(transform.position.x + board.x, transform.position.y + board.y, transform.position.z + depth);

        public void Build(SisalTextureGenerator.Result sisal)
        {
            m_Albedo = sisal.Albedo;
            m_AlbedoTexture = TextureFactory.Create(sisal.Albedo, "Sisal_Albedo", true, TextureWrapMode.Clamp, true, 16);
            var normal = TextureFactory.Create(sisal.Normal, "Sisal_Normal", true, TextureWrapMode.Clamp, false, 16);

            var face = MaterialFactory.Lit("Board Face", Color.white, 0f, 0.14f, m_AlbedoTexture, normal, 1f);
            var sideTex = TextureFactory.Create(MaterialTextures.SisalSide(512, 64, 7), "Sisal_Side");
            var side = MaterialFactory.Lit("Board Side", Color.white, 0f, 0.1f, sideTex, null, 1f, new Vector2(8f, 1f));
            var wire = MaterialFactory.Lit("Spider Wire", new Color(0.8f, 0.8f, 0.82f), 1f, 0.72f, null, DartTextures.Machined, 0.3f);
            var foamNormal = TextureFactory.Create(MaterialTextures.FoamNormal(256, 3), "Foam_N");
            var foam = MaterialFactory.Lit("Surround Foam", new Color(0.035f, 0.035f, 0.037f), 0f, 0.22f, null, foamNormal, 0.6f, new Vector2(1f, 1f));

            AddPart("Board", DartboardMeshes.Body(), new[] { face, side }, true);
            AddPart("Spider", DartboardMeshes.Spider(), new[] { wire }, true);
            AddPart("Numbers", DartboardMeshes.Numbers(), new[] { wire }, true);
            AddPart("Surround", DartboardMeshes.Surround(), new[] { foam }, true);
            var print = MaterialFactory.Lit("Surround Print", new Color(0.86f, 0.2f, 0.2f), 0f, 0.3f);
            AddPart("Surround Print", DartboardMeshes.SurroundPrint(), new[] { print }, false).shadowCastingMode = ShadowCastingMode.Off;

            // Proxy collider for darts that fall off the board.
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, BoardGeometry.BoardThickness * 0.5f);
            col.size = new Vector3(DartboardMeshes.SurroundOuterRadius * 2f, DartboardMeshes.SurroundOuterRadius * 2f, BoardGeometry.BoardThickness);
        }

        MeshRenderer AddPart(string name, MeshData data, Material[] materials, bool tangents)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Create(data, name, tangents);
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
