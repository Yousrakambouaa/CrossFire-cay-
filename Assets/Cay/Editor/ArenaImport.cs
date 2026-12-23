using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Cay
{
    // Rebuild only the imported render data. FBX sources and texture atlases are untouched.
    sealed class ArenaImport : AssetPostprocessor
    {
        static readonly HashSet<string> Props = new(){
            "Damaged concrete block","Wooden supply crate","Explosive barrel","Palm tree",
            "Coastal rock","green bunch","green bunch (1)","tower-watch","boat-row-large","ship-large"
        };
        public override uint GetVersion() => 1;
        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith("Assets/Cay/Source/Props/")) return;
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (!Props.Contains(name)) return;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh || mesh.subMeshCount != 1) continue;
                if (name == "Explosive barrel") TwoSidedDrum(mesh);
                Clean(mesh);
            }
        }
        // Keep authored smooth shading, splitting only faces whose normals point inward.
        static void Clean(Mesh mesh)
        {
            List<Vector3> v = new(mesh.vertices), n = new(mesh.normals);
            var uv = new List<Vector2>(mesh.uv);
            var indices = new List<int>();
            var tris = mesh.triangles;
            for (int k = 0; k < tris.Length; k += 3)
            {
                int a = tris[k], b = tris[k + 1], c = tris[k + 2];
                var cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (cross.sqrMagnitude < 1e-15f) continue;
                bool inverted = Vector3.Dot(cross, n[a] + n[b] + n[c]) < 0;
                for (int j = k; j < k + 3; j++)
                {
                    int i = tris[j];
                    if (!inverted) { indices.Add(i); continue; }
                    indices.Add(v.Count); v.Add(v[i]); uv.Add(uv[i]); n.Add(cross / cross.magnitude);
                }
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0);
            mesh.RecalculateTangents();
        }
        // The supplied drum has its warning on the negative Y half (FBX is Z-up).
        // Clip on the diameter, then reflect that half including its original UV islands.
        // There is no overlapping decal or second surface at the seam.
        static void TwoSidedDrum(Mesh source)
        {
            var v = source.vertices; var normals = source.normals; var uv = source.uv; var tris = source.triangles;
            var points = new List<Vector3>(); var shading = new List<Vector3>(); var map = new List<Vector2>(); var indices = new List<int>();
            int Vertex(int a, int b, float t)
            {
                var p = Vector3.Lerp(v[a], v[b], t);
                var n = Vector3.Lerp(normals[a], normals[b], t).normalized;
                if (a != b || Mathf.Abs(p.y) < .00001f) { p.y = 0; n.y = 0; n.Normalize(); }
                var tex = Vector2.Lerp(uv[a], uv[b], t);
                int ix = points.Count;
                points.Add(p); shading.Add(n); map.Add(tex);
                p.y = -p.y; n.y = -n.y;
                points.Add(p); shading.Add(n); map.Add(tex);
                return ix;
            }
            var ids = new int[v.Length];
            for (int i = 0; i < v.Length; i++) if (v[i].y <= 0) ids[i] = Vertex(i, i, 0);
            int[] ring = new int[4];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int count = 0;
                for (int k = 0; k < 3; k++)
                {
                    int a = tris[i + k], b = tris[i + (k + 1) % 3];
                    if (v[a].y <= 0) ring[count++] = ids[a];
                    if (v[a].y * v[b].y < 0) ring[count++] = Vertex(a, b, v[a].y / (v[a].y - v[b].y));
                }
                for (int k = 2; k < count; k++)
                {
                    indices.Add(ring[0]); indices.Add(ring[k - 1]); indices.Add(ring[k]);
                    indices.Add(ring[0] + 1); indices.Add(ring[k] + 1); indices.Add(ring[k - 1] + 1);
                }
            }
            var result = source; result.Clear();
            result.SetVertices(points); result.SetNormals(shading); result.SetUVs(0, map); result.SetTriangles(indices, 0);

        }
    }
}
