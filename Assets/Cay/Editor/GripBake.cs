using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Cay
{
    public static class GripBake
    {
        const string Path = "Assets/Cay/Resources/GripLibrary.asset";
        // Small areas on the original painted hand UV islands, in cast order.
        static readonly Vector2[] Skin = {
            new(.42713f,.20532f), new(.09778f,.03479f), new(.55554f,.84607f), new(.12951f,.45397f)
        };

        [MenuItem("Cay/Export grip surfaces")]
        public static void Surfaces()
        {
            var book = AssetDatabase.LoadAssetAtPath<CayBook>("Assets/Cay/Production/Field Guide.asset");
            for (int i = 0; i < 3; i++)
            {
                var gun = book.Model(book.items[i].model);
                using var file = new StreamWriter($"Temp/g{i}.txt");
                foreach (var mf in gun.GetComponentsInChildren<MeshFilter>())
                {
                    var vertices = mf.sharedMesh.vertices;
                    foreach (int j in mf.sharedMesh.triangles)
                    {
                        var p = mf.transform.TransformPoint(vertices[j]) * (i == 2 ? 1057.42f : 1162.98f);
                        file.WriteLine(System.FormattableString.Invariant($"{-p.x} {p.y} {p.z}"));
                    }
                }
            }
        }

        [MenuItem("Cay/Bake grip meshes")]
        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Cay/Resources")) AssetDatabase.CreateFolder("Assets/Cay", "Resources");
            var lib = AssetDatabase.LoadAssetAtPath<GripLibrary>(Path);
            if (!lib) { lib = ScriptableObject.CreateInstance<GripLibrary>(); AssetDatabase.CreateAsset(lib, Path); }
            var book = AssetDatabase.LoadAssetAtPath<CayBook>("Assets/Cay/Production/Field Guide.asset");
            void Store(ref Mesh slot, Mesh mesh, string name)
            {
                mesh.name = name;
                // Replace vertex and index buffers together on every rebake.
                if (slot)
                {
                    AssetDatabase.RemoveObjectFromAsset(slot);
                    Object.DestroyImmediate(slot);
                }
                slot = mesh;
                AssetDatabase.AddObjectToAsset(mesh, lib);
            }
            for (int a = 0; a < 4; a++)
            {
                var r = book.Model(book.cast[a]).GetComponentInChildren<SkinnedMeshRenderer>();
                if (!lib.paint[a])
                {
                    lib.paint[a] = new Material(Shader.Find("Cay/Grip ink")) { name = book.names[a] + " hands" };
                    AssetDatabase.AddObjectToAsset(lib.paint[a], lib);
                }
                lib.paint[a].mainTexture = r.sharedMaterial.mainTexture;
                EditorUtility.SetDirty(lib.paint[a]);
                Store(ref lib.sleeves[a], Forearms(r), book.names[a] + " forearms");
                for (int w = 0; w < 3; w++) for (int side = 0; side < 2; side++)
                        Store(ref lib.hands[6 * a + w * 2 + side], Hand(w, side, a), book.names[a] + " " + book.items[w].title + (side == 0 ? " right" : " left"));
            }
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets();
        }

        static Mesh Forearms(SkinnedMeshRenderer r)
        {
            // Cut in each wrist's bind frame. Keep original UVs, normals and elbow
            // weights. End the forearm inside the rounded base of the new palm.
            var m = Object.Instantiate(r.sharedMesh);
            var v = m.vertices; var weights = m.boneWeights; var bones = r.bones;
            var removed = new bool[v.Length];
            foreach (string side in new[] { "Left", "Right" })
            {
                int wrist = System.Array.FindIndex(bones, t => t.name.EndsWith(side + "Hand"));
                int arm = System.Array.FindIndex(bones, t => t.name.EndsWith(side + "ForeArm"));
                var bind = m.bindposes[wrist]; var inv = bind.inverse;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = bind.MultiplyPoint3x4(v[i]) * 1820;
                    if (p.y < -65) continue;
                    weights[i] = new BoneWeight { boneIndex0 = arm, weight0 = 1 };
                    if (p.y >= 0) { removed[i] = true; p = Vector3.zero; }
                    else if (p.y > -28) { p *= Mathf.Lerp(.48f, 1, -p.y / 28); }
                    v[i] = inv.MultiplyPoint3x4(p / 1820);
                }
            }
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var tris = m.GetTriangles(s); var keep = new List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                    if (!removed[tris[i]] || !removed[tris[i + 1]] || !removed[tris[i + 2]])
                    { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
                m.SetTriangles(keep, s);
            }
            m.vertices = v; m.boneWeights = weights; m.RecalculateBounds();
            return m;
        }

        static Mesh Hand(int weapon, int side, int actor)
        {
            using var file = new BinaryReader(File.OpenRead($"Temp/Grips/{actor}{weapon}{side}.bin"));
            var v = new Vector3[file.ReadInt32()]; var triangles = new int[file.ReadInt32() * 3];
            var normals = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            Vector3 Read() => new(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
            var pull = weapon == 2 ? new Vector3(-.002f, .001f, .003f) : new Vector3(-.003f, -.002f, -.004f);
            var colors = new Color32[v.Length]; var flex = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var p = Read(); normals[i] = Read();
                colors[i] = new Color(file.ReadSingle(), 0, 0, 1);
                v[i] = p * .001f;
                uv[i] = Skin[actor] + new Vector2(p.x, p.z) * .00001f;
                if (side == 0) flex[i] = pull * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(110, 161, p.z)) * Mathf.InverseLerp(24, 32, p.y);
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] = file.ReadInt32();
            var m = new Mesh { vertices = v, normals = normals, triangles = triangles, uv = uv, colors32 = colors };
            m.bindposes = new[] { Matrix4x4.identity, Matrix4x4.identity };
            m.boneWeights = v.Select(point =>
            {
                float heel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.039f, -.018f, point.z));
                return new BoneWeight { boneIndex0 = 0, boneIndex1 = 1, weight0 = 1 - heel, weight1 = heel };
            }).ToArray();
            if (side == 0) m.AddBlendShapeFrame("Trigger", 100, flex, null, null);
            m.RecalculateBounds(); return m;
        }
    }
}
