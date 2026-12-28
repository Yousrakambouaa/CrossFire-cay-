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
        readonly List<Bounds> beaches = new();
        readonly List<(Transform t, Vector3 from, float start)> flying = new();
        public Performer scout, rival;
        public Transform chest, hinge;
        readonly ArenaSet set;
        readonly bool paved, field;
        public Island(CayBook book, int arena = 0)
        {
            b = book; root = new GameObject("Palm Point").transform;
            if (arena > 0)
            {
                root.name = CayBook.Arenas[arena];
                paved = arena >= 3; field = arena == 2;
                set = new ArenaSet(root, book, arena);
                beaches.Add(new Bounds(new Vector3(0, 0, 10), new Vector3(12, .01f, 44)));
                return;
            }
            Surface("Lagoon", b.wave, new Vector3(0, -.44f, 10), 320, 320, false);
            Surface("Sand spit", b.sand, new Vector3(0, 0, -2.5f), 16, 19, true);
            Surface("Sand spit", b.sand, new Vector3(0, 0, 23.6f), 16, 18, true);
            for (int i = 0; i < 4; i++) Put("structure-platform-dock", -3.45f, -.82f, 7.59f + i * 2.14f, 1).localScale = new Vector3(1, .66f, .852f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 13; i++)
                {
                    float z = i * 3.05f - 7, x = side * (6.85f + .47f * Mathf.Sin(i * 7.3f));
                    float scale = 1.8f + .86f * Mathf.Cos(i * 4.1f);
                    if (z > 4 && z < 19 || Mathf.Abs(z - 21) < 1.9f || Mathf.Abs(z) < 1.25f || z > 22) continue;
                    Put("Coastal rock", x, -.44f, z, scale, RockYaw(x, z, (i % 3 - 1) * 13));
                    if (i % 3 != 1) Put(i % 2 == 0 ? "green bunch" : "green bunch (1)", x - side * .92f, -.1f, z + .38f, 1.6f + .7f * Mathf.Cos(i), i * 52);
                    if (i % 3 == 0 || i == 5) Put("Palm tree", side * 5.55f, -.18f, z, 4.65f + 1.1f * Mathf.Cos(i), i * 166);
                }
                float pier = side < 0 ? 4.8f : 17.3f;
                for (int k = 0; k < 4; k++)
                    Put("structure-platform-dock", side * (7.31f + k * 2.514f), -.98f, pier, 1, 90);
                Put("structure-roof", side * 9.83f, -.18f, pier, 1, 0);
                Put("flag-high", side * 7.36f, -.12f, pier, 1, side < 0 ? 180 : 0);
                boats.Add(Put("boat-row-large", side * 10, -.6f, side < 0 ? 8.4f : 13.7f, 1.3f, 32));
                Put("Coastal rock", side * 5.48f, -.38f, 24, 3.55f, RockYaw(side * 5.48f, 24, -9));
                Put("Palm tree", side * 4.58f, -.14f, 25.9f, 6.8f, 58 * side);
                Put("green bunch", side * 3.66f, -.08f, 22.63f, 2.45f, 60);
                for (int i = 0; i < 4; i++) Put("Coastal rock", side * (12 + i * 4), -1, 43 + 3 * i, 9 - i, RockYaw(side * (12 + i * 4), 43 + 3 * i, i * 7 - 14));
            }
            boats.Add(Put("ship-large", 1, -.57f, 41, .84f, 61));
            Put("tower-watch", -2.56f, -.07f, 29.45f, 1.24f, 18);
            Put("mast-ropes", 2.56f, -.08f, 29.1f, .79f, -28);
        }
        // The carved face of the source rock points along local +Z.
        static float RockYaw(float x, float z, float variation) =>
            Mathf.Atan2(-x, -4.45f - z) * Mathf.Rad2Deg + variation;

        void Surface(string name, Material mat, Vector3 center, float width, float length, bool beach)
        {
            int segments = 36;
            if (beach) beaches.Add(new Bounds(center, new Vector3(width * .76f, .001f, length * (1 - 2f / segments))));
            var v = new Vector3[(segments + 1) * 4]; var uv = new Vector2[v.Length]; var tris = new int[segments * 18];
            for (int i = 0; i <= segments; i++)
            {
                float z = i / (float)segments;
                for (int j = 0; j < 4; j++)
                {
                    float x = j switch { 0 => -.5f, 1 => -.38f, 2 => .38f, _ => .5f };
                    bool edge = beach && (j == 0 || j == 3 || i == 0 || i == segments);
                    int ix = i * 4 + j;
                    v[ix] = new Vector3(width * x + (edge ? Mathf.Sin(17 * z + j) : 0), edge ? -.71f : 0, (z - .5f) * length);
                    uv[ix] = new Vector2(v[ix].x, v[ix].z) / (beach ? width : 145f);
                    if (j < 3 && i < segments) { int k = (i * 3 + j) * 6; tris[k] = ix; tris[k + 1] = ix + 4; tris[k + 2] = ix + 1; tris[k + 3] = ix + 1; tris[k + 4] = ix + 4; tris[k + 5] = ix + 5; }
                }
            }
            var mesh = new Mesh { name = name, vertices = v, uv = uv, triangles = tris }; mesh.RecalculateNormals();
            var g = new GameObject(name); g.transform.SetParent(root); g.transform.position = center;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        // Only the level part of either generated sand mesh can receive a ground burst.
        public bool SandHit(Vector3 from, Vector3 through, out Vector3 contact)
        {
            contact = default;
            if (through.y >= from.y) return false;
            contact = Vector3.LerpUnclamped(from, through, from.y / (from.y - through.y));
            foreach (var beach in beaches) if (beach.Contains(contact)) return true;
            return false;
        }
        public void SandBurst(Vector3 at, float power, bool detailed) => breakage.Sand(at, power, detailed, paved, field);
        public Transform Put(string name, float x, float y, float z, float scale, float yaw = 0)
        {
            var t = Object.Instantiate(b.Model(name), root).transform;
            t.position = new Vector3(x, y, z); t.rotation = Quaternion.Euler(0, yaw, 0); t.localScale = Vector3.one * scale; return t;
        }
        public void Battle(Profile profile, Duel d)
        {
            scout = new Performer(b, root, profile.actor, profile.rifle, profile.helmet, profile.vest);
            rival = new Performer(b, root, d.level.rival, d.level.rival - 1, false, false);
            breakage = new Breakage(root, b);
            foreach (var p in d.props) Block(p);
            foreach (var x in d.pickups) cash[x] = Put("Cash bundle", x, .36f, -.35f, .52f);
        }
        void Block(Barrier p)
        {
            if (p.kind is Prop.Fence or Prop.Bags or Prop.Steel or Prop.Hay)
            {
                blocks[p] = set.Cover(p);
                if (p.Soft) soft[p] = new SoftCover(set, p, blocks[p], root, b.sand);
                return;
            }
            var t = Put(p.kind switch { Prop.Barrel => "Explosive barrel", Prop.Wall => "Intact concrete block", _ => "Wooden supply crate" }, p.x, p.bottom, p.Z, 1, p.home || p.kind != Prop.Crate ? 180 : 0);
            var mf = t.GetComponentInChildren<MeshFilter>();
            // Use the painted mesh's true dimensions, for both collision and drawing.
            var size = mf.GetComponent<Renderer>().bounds.size;
            t.localScale = new Vector3(p.width / size.x, p.height / size.y, Depth(p) / size.z);
            blocks[p] = t;
        }
        internal static float Depth(Barrier p) => p.Depth;
        Breakage breakage;
        readonly MaterialPropertyBlock fracture = new();
        static readonly int Scar = Shader.PropertyToID("_Fracture");
        static readonly int FirstScar = Shader.PropertyToID("_FirstScar");
        readonly Dictionary<Barrier, float> kicks = new();
        readonly Dictionary<Barrier,SoftCover> soft = new();
        public void Damage(Barrier p, Vector3 point, bool secondary, float intensity, bool detailed, CombatVfx effects=null)
        {
            if (!blocks.TryGetValue(p, out var t)) return;
            breakage.Burst(p, point, secondary, intensity, detailed);
            if (p.Soft) soft[p].Strike(point,effects);
            if (p.hp == 0)
            {
                blocks.Remove(p);
                kicks.Remove(p);
                if (p.Soft) return;
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
                return;
            }
            if (p.Soft) return;
            if (p.kind == Prop.Crate) kicks[p] = Time.time;
            if (p.kind == Prop.Wall)
            {
                // Keep the mesh, authored UVs, tint and orientation. Coordinates
                // relative to the base follow a block when its support falls.
                var renderer = t.GetComponentInChildren<MeshRenderer>();
                renderer.GetPropertyBlock(fracture);
                float damage = 1f - (float)p.hp / p.max;
                Vector4 mark = new Vector4(Mathf.Clamp(point.x - p.x, -.47f * p.width, .47f * p.width),
                    Mathf.Clamp(point.y - p.bottom, .014f, p.height - .014f), damage, 1);
                if (fracture.GetVector(FirstScar).w == 0) fracture.SetVector(FirstScar, mark);
                fracture.SetVector(Scar, mark);
                renderer.SetPropertyBlock(fracture);
            }
            else ArenaSet.Scar(t, p, point);
        }
        public Vector3 Collect(float x)
        {
            if (!cash.Remove(x, out var t)) return scout.root.position;
            flying.Add((t, t.position, Time.time));
            return t.position;
        }
        public void Tick()
        {
            breakage?.Tick(Time.deltaTime);
            foreach (var cover in soft.Values) cover.Tick();
            foreach (var pair in blocks)
            {
                var p = pair.Key;
                var t = pair.Value;
                if (t.position.y != p.bottom)
                    t.position = new Vector3(p.x, p.bottom, t.position.z);
                if (kicks.TryGetValue(p, out var start))
                {
                    float u = Mathf.Clamp01((Time.time - start) * 5);
                    t.rotation = Quaternion.Euler(0, p.home ? 180 : 0, 2.4f * Mathf.Sin(u * 7) * (1 - u));
                    if (u >= 1) kicks.Remove(p);
                }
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
            foreach (var cover in soft.Values) cover.Dispose();
            breakage?.Dispose();
            set?.Dispose();
            foreach (var m in root.GetComponentsInChildren<MeshFilter>()) if (m.name == "Lagoon" || m.name == "Sand spit") Object.Destroy(m.sharedMesh);
            root.gameObject.SetActive(false); Object.Destroy(root.gameObject);
        }
    }
}
