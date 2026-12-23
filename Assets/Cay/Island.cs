using UnityEngine;
using System.Collections.Generic;
using Object = UnityEngine.Object;
namespace Cay
{
    public class Island
    {
        public readonly Transform root;
        readonly CayBook b;
        readonly Dictionary<Barrier, Transform> blocks = new();
        readonly Dictionary<float, Transform> cash = new();
        readonly List<Transform> boats = new();
        readonly List<(Transform t, Vector3 from, float start)> flying = new();
        public Performer scout, rival;
        public Transform chest, hinge;
        public Island(CayBook book)
        {
            b = book; root = new GameObject("Palm Point").transform;
            Surface("Lagoon", b.wave, new Vector3(0, -.44f, 21), 145, 160, false);
            Surface("Sand spit", b.sand, new Vector3(0, 0, -2.5f), 16, 19, true);
            Surface("Sand spit", b.sand, new Vector3(0, 0, 23.6f), 16, 18, true);
            for (int i = 0; i < 4; i++) Put("structure-platform-dock", -3.45f, -1.31f, 7.2f + i * 2.5f, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 13; i++)
                {
                    float z = i * 3.05f - 7, x = side * (6.55f + .61f * Mathf.Sin(i * 7.3f));
                    float scale = 1.8f + .86f * Mathf.Cos(i * 4.1f);
                    if (z > 7 && z < 14) continue;
                    Put("Coastal rock", x, -.44f, z, scale, i * 79);
                    if (i % 3 != 1) Put(i % 2 == 0 ? "green bunch" : "green bunch (1)", x - side * .92f, -.1f, z + .38f, 1.6f + .7f * Mathf.Cos(i), i * 52);
                    if (i % 3 == 0 || i == 5) Put("Palm tree", x - .7f * side, -.18f, z, 4.65f + 1.1f * Mathf.Cos(i), i * 166);
                }
                for (int k = 0; k < 4; k++) Put("structure-platform-dock", side * (7.6f + k * 2.47f), -1.1f, side < 0 ? 7 : 18, 1, 90);
                Put("structure-roof", side * 5.9f, -.15f, side < 0 ? 6 : 16, 1.43f, side * 15);
                Put("flag-high", side * 4.75f, 0, side < 0 ? 6 : 16, 1, 38);
                boats.Add(Put("boat-row-large", side * 10, -.6f, side < 0 ? 11 : 14, 1.3f, 32));
                Put("Wooden supply crate", side * 4.72f, 0, 21, 1.64f, -12);
                Put("Wooden supply crate", side * 4.56f, 1.04f, 21, .95f, 3);
                Put("Coastal rock", side * 4.92f, -.38f, 24, 3.85f, 70);
                Put("Palm tree", side * 4.35f, 0, 25.3f, 6.8f, 58 * side);
                Put("green bunch", side * 3.96f, 0, 23.16f, 2.75f, 60);
                for (int i = 0; i < 4; i++) Put("Coastal rock", side * (12 + i * 4), -1, 43 + 3 * i, 9 - i, 55 * i);
            }
            boats.Add(Put("ship-large", 1, -.57f, 41, .84f, 61));
            Put("tower-watch", -5, 0, 27, 1.65f, 18);
            Put("mast-ropes", 5.1f, 0, 26, .9f, -28);
        }
        void Surface(string name, Material mat, Vector3 center, float width, float length, bool beach)
        {
            int segments = 36; var v = new Vector3[(segments + 1) * 4]; var uv = new Vector2[v.Length]; var tris = new int[segments * 18];
            for (int i = 0; i <= segments; i++)
            {
                float z = i / (float)segments;
                for (int j = 0; j < 4; j++)
                {
                    float x = j switch { 0 => -.5f, 1 => -.38f, 2 => .38f, _ => .5f };
                    bool edge = beach && (j == 0 || j == 3 || i == 0 || i == segments);
                    int ix = i * 4 + j;
                    v[ix] = new Vector3(width * x + (edge ? Mathf.Sin(17 * z + j) : 0), edge ? -.71f : 0, (z - .5f) * length);
                    uv[ix] = new Vector2(x, z * length / width);
                    if (j < 3 && i < segments) { int k = (i * 3 + j) * 6; tris[k] = ix; tris[k + 1] = ix + 4; tris[k + 2] = ix + 1; tris[k + 3] = ix + 1; tris[k + 4] = ix + 4; tris[k + 5] = ix + 5; }
                }
            }
            var mesh = new Mesh { name = name, vertices = v, uv = uv, triangles = tris }; mesh.RecalculateNormals();
            var g = new GameObject(name); g.transform.SetParent(root); g.transform.position = center;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        public Transform Put(string name, float x, float y, float z, float scale, float yaw = 0)
        {
            var t = Object.Instantiate(b.Model(name), root).transform;
            t.position = new Vector3(x, y, z); t.rotation = Quaternion.Euler(0, yaw, 0); t.localScale = Vector3.one * scale; return t;
        }
        public void Battle(Profile profile, Duel d)
        {
            scout = new Performer(b, root, profile.actor, profile.rifle, profile.helmet, profile.vest);
            rival = new Performer(b, root, d.level.rival, d.level.rival - 1, false, false);
            foreach (var p in d.props) Block(p);
            foreach (var x in d.pickups) cash[x] = Put("Cash bundle", x, .36f, -.35f, .52f);
        }
        void Block(Barrier p)
        {
            var t = Put(p.kind switch { Prop.Barrel => "Explosive barrel", Prop.Wall => p.hp == p.max ? "Intact concrete block" : "Damaged concrete block", _ => "Wooden supply crate" }, p.x, 0, p.home ? .88f : Duel.Distance - .66f, 1, p.home ? 180 : 0);
            float baseH = p.kind == Prop.Wall ? .36f : p.kind == Prop.Crate ? .65f : 1;
            t.localScale = new Vector3(p.kind == Prop.Barrel ? p.width / .74f : p.width, p.height / baseH, p.kind == Prop.Wall ? 1.46f : 1);
            if (p.hp < p.max && p.kind == Prop.Crate) t.rotation *= Quaternion.Euler(0, 7, 4);
            blocks[p] = t;
        }
        public void Damage(Barrier p)
        {
            if (blocks.Remove(p, out var t))
            {
                if (p.hp == 0) BreakApart(t);
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
            }
            if (p.hp > 0) Block(p);
        }

        // The fragments inherit the prop's UVs and material. Their motion is cosmetic.
        readonly List<(Transform part, Mesh mesh, Vector3 origin, Vector3 velocity, float start)> debris = new();
        void BreakApart(Transform source)
        {
            var filter = source.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            if (!mesh.isReadable) return;
            var points = mesh.vertices;
            var indices = mesh.triangles;
            var chunks = new List<int>[6];
            for (int i = 0; i < 6; i++) chunks[i] = new List<int>();
            var center = filter.GetComponent<Renderer>().bounds.center;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var point = filter.transform.TransformPoint(points[indices[i]]) - center;
                int slot = (point.x < -.17f ? 0 : point.x > .17f ? 2 : 1) + (point.y < 0 ? 0 : 3);
                for (int k = 0; k < 3; k++) chunks[slot].Add(indices[i + k]);
            }
            for (int i = 0; i < 6; i++)
            {
                if (chunks[i].Count == 0) continue;
                var piece = Object.Instantiate(mesh);
                piece.SetTriangles(chunks[i], 0);
                var pivot = new GameObject("Debris").transform;
                pivot.SetParent(root, false);
                pivot.position = center;
                var fragment = new GameObject("Painted fragment").transform;
                fragment.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                fragment.localScale = filter.transform.lossyScale;
                fragment.SetParent(pivot, true);
                fragment.gameObject.AddComponent<MeshFilter>().sharedMesh = piece;
                fragment.gameObject.AddComponent<MeshRenderer>().sharedMaterial = filter.GetComponent<Renderer>().sharedMaterial;
                var velocity = new Vector3((i % 3 - 1) * 1.8f, 1.65f + i * .39f, Mathf.Sin(i * 3.7f) * 1.8f);
                debris.Add((pivot, piece, center, velocity, Time.time));
            }
        }
        public void Collect(float x)
        {
            if (cash.Remove(x, out var t)) flying.Add((t, t.position, Time.time));
        }
        public void Tick()
        {
            for (int i = debris.Count - 1; i >= 0; i--)
            {
                var d = debris[i];
                float age = Time.time - d.start;
                d.part.position = d.origin + d.velocity * age - Vector3.up * (7 * age * age);
                d.part.localScale = Vector3.one * Mathf.Clamp01(1 - age * 1.32f);
                d.part.Rotate(230 * Time.deltaTime, 90 * Time.deltaTime, 25 * Time.deltaTime);
                if (age < .77f) continue;
                Object.Destroy(d.mesh);
                Object.Destroy(d.part.gameObject);
                debris.RemoveAt(i);
            }
            foreach (var pair in cash)
            {
                var t = pair.Value; t.position = new Vector3(pair.Key, .4f + .065f * Mathf.Sin(Time.time * 4 + pair.Key), -.42f); t.Rotate(0, 80 * Time.deltaTime, 0);
            }
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var item = flying[i]; float u = Mathf.Clamp01((Time.time - item.start) * 2.5f);
                item.t.position = Vector3.Lerp(item.from, scout.root.position + Vector3.up * 1.72f, u); item.t.localScale = Vector3.one * (.52f * (1 - u));
                if (u >= 1) { Object.Destroy(item.t.gameObject); flying.RemoveAt(i); }
            }
            foreach (var t in boats) t.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.6f) * 1.6f, t.localEulerAngles.y, 0);
        }
        public void Dispose()
        {
            foreach (var d in debris) Object.Destroy(d.mesh);
            foreach (var m in root.GetComponentsInChildren<MeshFilter>()) if (m.name == "Lagoon" || m.name == "Sand spit") Object.Destroy(m.sharedMesh);
            root.gameObject.SetActive(false); Object.Destroy(root.gameObject);
        }
    }
}
