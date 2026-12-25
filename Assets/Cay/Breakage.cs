using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Cay
{
    // Fixed-size pool shared by both lanes. Fragments never enter combat collision.
    sealed class Breakage
    {
        sealed class Piece
        {
            public Transform body;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Vector3 velocity, spin, scale;
            public float age, life;
            public bool bounced;
        }
        readonly Piece[] pieces;
        readonly Mesh chunk, board, split;
        readonly Material stone, oak, grain, charcoal, iron;
        int pieceIndex;
        readonly Transform root;
        readonly System.Random rng = new(9501);
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public Breakage(Transform parent, CayBook book)
        {
            root = parent;
            pieces = new Piece[48];
            Material Paint(Color tint)
            {
                var m = new Material(book.sand);
                m.mainTexture = Texture2D.whiteTexture;
                m.color = tint; m.SetFloat("_Ink", .82f);
                return m;
            }
            stone = Paint(new Color(.61f, .565f, .49f));
            stone.SetFloat("_Ink", .18f);
            oak = Paint(new Color(.51f, .235f, .085f));
            grain = Paint(new Color(.83f, .465f, .19f));
            charcoal = Paint(new Color(.114f, .067f, .043f));
            iron = Paint(new Color(.26f, .235f, .215f));
            chunk = Solid(false); board = Solid(true);
            split = Scars();
            for (int i = 0; i < pieces.Length; i++)
            {
                var go = new GameObject("Chip");
                go.transform.SetParent(root, false);
                go.SetActive(false);
                var p = pieces[i] = new Piece { body = go.transform, filter = go.AddComponent<MeshFilter>(), renderer = go.AddComponent<MeshRenderer>() };
                p.renderer.shadowCastingMode = ShadowCastingMode.Off;
                p.renderer.receiveShadows = false;
            }
        }

        // Extrude a jagged silhouette, closing both ends and each side with flat normals.
        static Mesh Solid(bool wood)
        {
            Vector2[] rim = wood ? new Vector2[]{
                new(-.5f,-.5f),new(.43f,-.5f),new(.5f,-.22f),new(.39f,.02f),new(.48f,.49f),new(-.48f,.5f),new(-.39f,.18f),new(-.5f,.08f)
            } : new Vector2[] { new(-.5f, -.16f), new(-.24f, -.5f), new(.4f, -.3f), new(.49f, .1f), new(.08f, .5f), new(-.44f, .27f) };
            List<Vector3> v = new();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); }
            Vector3 End(Vector2 p) => new(p.x * (wood ? 1 : .66f), p.y * (wood ? 1 : .77f), .44f);
            Vector3 Back(Vector2 p) => new(p.x, p.y, -.45f);
            for (int i = 0; i < rim.Length; i++)
            {
                var a = rim[i]; var b = rim[(i + 1) % rim.Length];
                Tri(Vector3.forward * .44f, End(a), End(b));
                Tri(Vector3.back * .45f, Back(b), Back(a));
                Tri(Back(a), Back(b), End(b)); Tri(End(b), End(a), Back(a));
            }
            var mesh = new Mesh { name = wood ? "Fractured plank" : "Concrete rubble" };
            mesh.SetVertices(v); int[] order = new int[v.Count];
            for (int i = 0; i < v.Count; i++) order[i] = i;
            mesh.triangles = order; mesh.RecalculateNormals(); return mesh;
        }

        static Mesh Scars()
        {
            var vertices = new List<Vector3>();
            const int rays = 6;
            for (int i = 0; i < rays; i++)
            {
                float angle = i * Mathf.PI * 2 / rays;
                var d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .31f, 0);
                var n = new Vector3(-d.y, d.x, 0).normalized;
                var elbow = d * .48f + n * (i % 2 == 0 ? .12f : -.11f);
                var tip = d * (i % 3 == 0 ? .66f : 1);
                Vector3 a = d * .1f + n * .082f, b = d * .1f - n * .082f;
                vertices.AddRange(new[] { a, b, elbow + n * .03f, b, elbow - n * .03f, elbow + n * .03f, elbow + n * .03f, elbow - n * .03f, tip });
                var next = (i + 1) * Mathf.PI * 2 / rays;
                vertices.AddRange(new[] { Vector3.zero, d * .27f, new Vector3(Mathf.Cos(next), Mathf.Sin(next), 0) * .27f });
            }
            var mesh = new Mesh { name = "Impact fissure" }; mesh.SetVertices(vertices);
            int[] order = new int[vertices.Count];
            for (int i = 0; i < vertices.Count; i++) order[i] = vertices.Count - 1 - i;
            mesh.triangles = order; mesh.RecalculateNormals(); return mesh;
        }

        public void Mark(Barrier b, Transform host, Vector3 point)
        {
            if (Mathf.Abs(b.Normal(point).z) < .5f) return;
            float damage = 1 - (float)b.hp / b.max;
            float radius = .15f + .22f * damage;
            var mark = new GameObject("Impact scar");
            mark.transform.SetParent(root, false);
            float x = Mathf.Clamp(point.x, b.x - b.width * .5f + .025f, b.x + b.width * .5f - .025f);
            float y = Mathf.Clamp(point.y, b.bottom + .025f, b.Top - .025f);
            mark.transform.position = new Vector3(x, y, point.z + b.Normal(point).z * (.003f + damage * .01f));
            mark.transform.rotation = Quaternion.Euler(0, b.home ? 180 : 0, Range(-8, 8));
            mark.transform.localScale = new Vector3(Mathf.Min(radius, b.width * .5f - Mathf.Abs(x - b.x)), Mathf.Min(radius * 1.55f, Mathf.Min(y - b.bottom, b.Top - y) * 3), 1);
            mark.transform.SetParent(host, true);
            mark.AddComponent<MeshFilter>().sharedMesh = split;
            var r = mark.AddComponent<MeshRenderer>(); r.sharedMaterial = charcoal; r.shadowCastingMode = ShadowCastingMode.Off;
            // A sliver of exposed grain along the lower edge.
            var lip = Object.Instantiate(mark, host);
            lip.transform.position += new Vector3(0, -.014f, -.002f * b.Normal(point).z);
            lip.GetComponent<MeshRenderer>().sharedMaterial = grain;
        }
        public void Burst(Barrier b, Vector3 point, bool secondary, float intensity, bool detailed)
        {
            bool wood = b.Wood, fire = b.kind == Prop.Barrel, broken = b.hp == 0;
            Vector3 center = b.Volume.center;
            Vector3 normal = b.Normal(point);
            int count = secondary ? 3 : broken ? (wood ? 16 : 11) : Mathf.RoundToInt(6 * intensity);
            if (!detailed) count = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                var p = pieces[pieceIndex++ % (detailed ? pieces.Length : 24)];
                bool plank = wood && broken && i < 6;
                p.filter.sharedMesh = wood ? board : chunk;
                p.renderer.sharedMaterial = wood ? (i % 3 == 0 ? grain : oak) : fire || b.Metal ? iron : b.kind == Prop.Bags ? grain : stone;
                float size = Range(.032f, broken ? .164f : .077f);
                p.scale = b.Metal ? new Vector3(size * 1.6f, size, .018f) :
                    plank ? new Vector3(Range(.31f, .63f) * b.width, .105f, .07f) :
                    wood ? new Vector3(Range(.084f, .256f), .021f, .029f) : new Vector3(size, size * .82f, size * .85f);
                p.body.localScale = p.scale;
                p.body.position = broken ? center + new Vector3(Range(-.36f, .36f) * b.width, Range(-.37f, .37f) * b.height, Range(-.085f, .085f)) : point;
                if (plank)
                {
                    // Release the original rows from the front of the box before they tumble.
                    p.body.position = center + new Vector3((i % 2 == 0 ? -.23f : .23f) * b.width, (i / 2 - 1) * b.height * .34f, normal.z * b.Depth * .44f);
                }
                p.body.rotation = Quaternion.Euler(0, Range(-23, 23), Range(-18, 18));
                Vector3 direction = fire ? (p.body.position - center).normalized : normal;
                p.velocity = direction * Range(.65f, fire ? 3.5f : 1.7f)
                    + new Vector3(Range(-1.45f, 1.45f), plank ? Range(-.6f, .7f) : Range(.55f, 2.2f), Range(-.42f, .42f));
                if (!wood && !fire) p.velocity *= broken ? .78f : .62f;
                if (!broken) p.velocity *= intensity;
                p.spin = new Vector3(Range(-270, 270), Range(-155, 155), Range(-340, 340));
                p.bounced = false; p.age = 0; p.life = plank ? 1.18f : broken ? .85f : .46f;
                p.body.gameObject.SetActive(true);
            }
        }
        public void Sand(Vector3 point, float intensity, bool detailed, bool paved)
        {
            int count = detailed ? 12 : 6;
            for (int i = 0; i < count; i++)
            {
                var p = pieces[pieceIndex++ % (detailed ? pieces.Length : 24)];
                p.filter.sharedMesh = chunk;
                p.renderer.sharedMaterial = paved ? stone : i % 3 == 0 ? oak : grain;
                p.scale = new Vector3(.034f, .052f, .031f) * Range(.64f, 1.24f);
                p.body.localScale = p.scale;
                p.body.SetPositionAndRotation(point, Quaternion.Euler(0, Range(0, 360), Range(-40, 40)));
                p.velocity = new Vector3(Range(-1.35f, 1.35f), Range(1.1f, 2.7f), Range(-.94f, .94f)) * intensity;
                p.spin = new Vector3(80, 110, 260);
                p.bounced = false; p.age = 0; p.life = Range(.23f, .39f);
                p.body.gameObject.SetActive(true);
            }
        }
        public void Tick(float dt)
        {
            if (dt <= 0) return;
            // Integrate short substeps even on slow devices. Keep the initial impulse visible.
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 90), 1, 8);
            for (int i = 0; i < steps; i++) Advance(dt / steps);
        }
        void Advance(float dt)
        {
            foreach (var p in pieces)
            {
                if (!p.body.gameObject.activeSelf) continue;
                if ((p.age += dt) >= p.life) { p.body.gameObject.SetActive(false); continue; }
                p.velocity.y -= dt * 12;
                var at = p.body.position + p.velocity * dt;
                float floor = p.scale.y * .5f + Mathf.Abs(p.body.right.y) * p.scale.x * .37f;
                if (at.y < floor)
                {
                    at.y = floor;
                    p.velocity *= .43f; p.velocity.y = p.bounced ? 0 : -p.velocity.y * .31f;
                    p.spin *= .25f; p.bounced = true;
                }
                p.body.position = at; p.body.Rotate(p.spin * dt);
                if (p.bounced && p.scale.x > .3f)
                {
                    var flat = Quaternion.Euler(0, p.body.eulerAngles.y, 0);
                    p.body.rotation = Quaternion.RotateTowards(p.body.rotation, flat, dt * 560);
                }
                p.body.localScale = p.scale * Mathf.Clamp01((p.life - p.age) * 5);
            }
        }
        public void Dispose()
        {
            foreach (Object o in new Object[] { chunk, board, split, stone, oak, grain, charcoal, iron }) Object.Destroy(o);
        }
    }
}
