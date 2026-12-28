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
        readonly Mesh chunk, board;
        readonly Material stone, oak, grain, iron, straw, canvas;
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
            iron = Paint(new Color(.26f, .235f, .215f));
            straw = Paint(new Color(.97f,.74f,.27f));
            canvas = Paint(new Color(.64f,.51f,.31f));
            chunk = Solid(false); board = Solid(true);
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

        public void Burst(Barrier b, Vector3 point, bool secondary, float intensity, bool detailed)
        {
            bool wood = b.Wood, fire = b.kind == Prop.Barrel, broken = b.hp == 0;
            Vector3 center = b.Volume.center;
            Vector3 normal = b.Normal(point);
            int count = secondary ? 3 : broken ? (wood ? 16 : 11) : Mathf.RoundToInt(6 * intensity);
            if (b.Metal && !broken) count = 2;
            if (b.Soft && !secondary) count = broken ? 23 : b.kind == Prop.Hay ? 9 : 14;
            if (!detailed) count = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                var p = pieces[pieceIndex++ % (detailed ? pieces.Length : 24)];
                if (b.Soft)
                {
                    bool hay = b.kind == Prop.Hay;
                    bool cloth = !hay && i%4==0;
                    p.filter.sharedMesh = board;
                    p.renderer.sharedMaterial = cloth ? canvas : straw;
                    p.scale = hay ? new Vector3(Range(.07f,.21f),.012f,.009f) :
                        cloth ? new Vector3(Range(.04f,.11f),.034f,.006f) : Vector3.one*Range(.012f,.026f);
                    p.body.localScale = p.scale;
                    p.body.position = broken && i%2==0 ? center+new Vector3(Range(-.41f,.41f)*b.width,Range(-.3f,.3f),normal.z*b.Depth*.49f) : point;
                    p.body.rotation = Quaternion.Euler(0,Range(-32,32),Range(-82,82));
                    p.velocity = normal*Range(.34f,1.21f)+new Vector3(Range(-1,1),Range(-.2f,hay?2.1f:1.2f),0);
                    p.spin = new Vector3(87,112,Range(-330,330));
                    p.bounced = true; p.age = 0; p.life = hay ? .71f : .48f;
                    // A short trickle from the puncture follows the initial puff.
                    if (!hay && !cloth && !broken)
                    {
                        p.age = -.046f * i;
                        p.velocity = normal * Range(.09f,.24f) + new Vector3(Range(-.065f,.065f),-.32f,0);
                        p.body.localScale = Vector3.zero;
                    }
                    p.body.gameObject.SetActive(true);
                    continue;
                }
                bool plank = wood && broken && i < 6;
                p.filter.sharedMesh = wood ? board : chunk;
                p.renderer.sharedMaterial = wood ? (i % 3 == 0 ? grain : oak) : fire || b.Metal ? iron : stone;
                float size = Range(.032f, broken ? .164f : .077f);
                p.scale = b.Metal && !broken ? new Vector3(.028f,.015f,.006f) : b.Metal ? new Vector3(size * 1.6f, size, .018f) :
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
        public void Sand(Vector3 point, float intensity, bool detailed, bool paved, bool field)
        {
            int count = detailed ? 12 : 6;
            for (int i = 0; i < count; i++)
            {
                var p = pieces[pieceIndex++ % (detailed ? pieces.Length : 24)];
                p.filter.sharedMesh = chunk;
                p.renderer.sharedMaterial = paved ? stone : field ? (i%2==0 ? oak : canvas) : straw;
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
                if (p.age < 0) continue;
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
            foreach (Object o in new Object[] { chunk, board, stone, oak, grain, iron, straw, canvas }) Object.Destroy(o);
        }
    }
}
