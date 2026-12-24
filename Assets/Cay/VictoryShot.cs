using UnityEngine;

namespace Cay
{
    public partial class CayGame
    {
        VictoryShot round;
        Vector3 departure, axis, side;

        // Centers of the three imported muzzle rims, in scaled rifle space.
        // Keep the existing gameplay sight and enemy targeting coordinates untouched.
        static Vector3 CinematicMuzzle(Transform rifle, int weapon)
        {
            Vector3 offset = weapon switch
            {
                0 => new Vector3(-.582f, .173f, -.019f),
                1 => new Vector3(-.582f, .186f, -.010f),
                _ => new Vector3(-.529f, .369f, -.046f)
            };
            return rifle.position + rifle.rotation * offset;
        }

        void Launch(Vector3 muzzle)
        {
            departure = muzzle;
            axis = (duel.FlightTarget - muzzle).normalized;
            side = Vector3.Cross(Vector3.up, axis).normalized * (muzzle.x > 0 ? -1 : 1);
            round = new GameObject("Finishing round").AddComponent<VictoryShot>();
            round.transform.SetParent(island.root, false);
            round.transform.rotation = Quaternion.LookRotation(axis);
            round.Build(book.sand);
            FollowShot(0);
        }

        void FollowShot(float t)
        {
            // Ease out of the barrel, track alongside the brass, then let it outrun the lens.
            float track = Mathf.SmoothStep(0, 1, t / .32f);
            float arrival = Mathf.SmoothStep(0, 1, (t - .76f) / .24f);
            float distance = Mathf.Lerp(Mathf.SmoothStep(0, 1, t * t * (2 - t)), t, .115f);
            Vector3 tip = Vector3.Lerp(departure, duel.FlightTarget, distance);
            round.transform.position = tip;
            round.transform.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(tip, departure) / .24f, .01f, 1);
            Vector3 offset = side * Mathf.Lerp(u.Wide ? 1.06f : 1.77f, .47f, track)
                + Vector3.up * (Mathf.Lerp(.29f, .115f, track) + arrival * .44f)
                + axis * (Mathf.Lerp(.16f, -.39f, track) - arrival * 2.24f);
            // Clear neighboring stacks when tracking low hits or a barrel detonation.
            float clearance = Mathf.Max(0, 1.86f - duel.FlightTarget.y - .555f);
            offset.y += clearance * arrival;
            Vector3 focus = tip - axis * Mathf.Lerp(u.Wide ? .43f : .49f, .105f, track);
            cam.transform.SetPositionAndRotation(tip + offset, Quaternion.LookRotation(focus - tip - offset));
            cam.fieldOfView = (u.Wide ? 36 : 55) + (1 - track) * 9 + arrival * 6;
        }

        void ReturnToWinner(float elapsed, Vector3 position, Quaternion facing, float fov)
        {
            float t = Mathf.InverseLerp(1.94f, Duel.CheerAt, elapsed);
            float move = Mathf.SmoothStep(0, 1, t);
            float push = Mathf.SmoothStep(0, 1, (elapsed - Duel.CheerAt) / 2.1f);
            var hero = island.scout.root.position;
            var end = hero + new Vector3(.58f, 2.04f, (u.Wide ? 2.98f : 3.22f) - push * .32f);
            float title = Mathf.SmoothStep(0, 1, (elapsed - Duel.CheerAt - 1.51f) / .59f);
            var focus = hero + Vector3.up * (u.Wide ? 1.25f : 1.19f + .49f * title);
            if (u.Wide) focus.x -= .45f * push;
            var eye = Vector3.Lerp(position, end, move);
            eye.y += Mathf.Sin(Mathf.PI * move) * 1.95f;
            var look = Quaternion.LookRotation(focus - eye);
            float turn = Mathf.SmoothStep(0, 1, t / .54f);
            var forward = Quaternion.Slerp(facing, look, turn) * Vector3.forward;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(forward));
            cam.fieldOfView = Mathf.Lerp(fov, u.Wide ? 43 : 49, move);
        }
    }

    // A small, faceted jacket with a tapered nose and contrasting bands.
    // Local origin is the tip, so contact coincides with the registered hit.
    public sealed class VictoryShot : MonoBehaviour
    {
        Mesh mesh;
        Material paint;
        Texture2D jacket;

        public void Build(Material palette)
        {
            const int segments = 16;
            float[] z = { -.39f, -.205f, -.2f, -.19f, -.17f, -.16f, -.15f, -.09f, -.048f, -.013f, 0 };
            float[] radius = { 0, .018f, .032f, .036f, .036f, .031f, .036f, .036f, .028f, .012f, 0 };
            int[] band = { 2, 2, 0, 1, 0, 0, 1, 3, 3, 1 };
            // One tiny palette and one draw call. Duplicate rings at color boundaries.
            Color[] colors = { new Color(.32f, .12f, .04f), new Color(1, .76f, .24f), new Color(1, .94f, .58f), new Color(1, .47f, .12f) };
            jacket = new Texture2D(4, 8, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float[] shade = { .45f, .68f, .56f, .83f, .94f, 1, .9f, .63f };
            for (int x = 0; x < colors.Length; x++)
                for (int y = 0; y < shade.Length; y++)
                {
                    Color c = colors[x];
                    if (x != 2) c = y == 5 ? Color.Lerp(c, Color.white, .72f) : c * shade[y];
                    jacket.SetPixel(x, y, c);
                }
            jacket.Apply(false, true);
            var vertices = new Vector3[band.Length * segments * 2];
            var uv = new Vector2[vertices.Length];
            var faces = new int[band.Length * segments * 6];
            int f = 0;
            for (int i = 0; i < band.Length; i++)
                for (int j = 0; j < segments; j++)
                {
                    float a = 2 * Mathf.PI * j / segments;
                    int k = i * segments * 2 + j, n = i * segments * 2 + (j + 1) % segments;
                    for (int ring = i; ring <= i + 1; ring++)
                    {
                        int index = k + (ring - i) * segments;
                        vertices[index] = new Vector3(Mathf.Cos(a) * radius[ring], Mathf.Sin(a) * radius[ring], z[ring]);
                        uv[index] = new Vector2((band[i] + .5f) / 4, .5f + .48f * Mathf.Sin(a));
                    }
                    faces[f++] = k; faces[f++] = n; faces[f++] = k + segments;
                    faces[f++] = k + segments; faces[f++] = n; faces[f++] = n + segments;
                }
            mesh = new Mesh { vertices = vertices, uv = uv, triangles = faces };
            mesh.RecalculateNormals();
            paint = new Material(palette) { mainTexture = jacket, color = Color.white, mainTextureScale = Vector2.one };
            paint.SetFloat("_Flow", 0);
            paint.SetFloat("_Ink", .65f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(jacket);
            Destroy(paint);
        }
    }
}
