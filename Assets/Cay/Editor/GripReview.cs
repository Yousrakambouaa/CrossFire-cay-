using UnityEngine;
using UnityEditor;
using System.Collections;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;
namespace Cay
{
    public static class GripReview
    {
        [MenuItem("Cay/Grip review")] static void After() => Start("After");
        static void Start(string stage)
        {
            SessionState.SetString("CayGrip", stage); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            string stage = SessionState.GetString("CayGrip", "");
            if (stage == "") return;
            SessionState.EraseString("CayGrip");
            var g = Object.FindFirstObjectByType<CayGame>(); g.StartCoroutine(Guard(Test(g, stage)));
        }
        static IEnumerator Guard(IEnumerator test)
        {
            try { while (test.MoveNext()) yield return test.Current; }
            finally { EditorApplication.isPlaying = false; }
        }
        static IEnumerator Test(CayGame g, string stage)
        {
            Application.runInBackground = true;
            string dir = "Temp/Grip" + stage + "/"; Directory.CreateDirectory(dir);
            yield return null;
            g.enabled = false;
            Object.FindFirstObjectByType<Canvas>().enabled = false;
            var c = Camera.main; c.orthographic = true; c.nearClipPlane = .01f;
            var rt = new RenderTexture(540, 360, 24); c.targetTexture = rt;
            var tex = new Texture2D(540, 360, TextureFormat.RGB24, false);
            void Capture(string name, Vector3 center, Vector3 view, float radius, Vector3 up)
            {
                c.orthographicSize = radius;
                c.transform.position = center + view.normalized * 1.6f;
                c.transform.rotation = Quaternion.LookRotation(-view, up);
                var prior = RenderTexture.active;
                c.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 540, 360), 0, 0); tex.Apply();
                File.WriteAllBytes(dir + name + ".png", tex.EncodeToPNG()); RenderTexture.active = prior;
            }
            var group = new GameObject("Grip checks");
            File.WriteAllText(dir + "test.txt", "Starting\n");
            foreach (var mesh in Resources.Load<GripLibrary>("GripLibrary").hands)
            {
                var verts = mesh.vertices;
                var tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i++)
                    if (Vector3.Distance(verts[tris[i]], verts[tris[i % 3 == 2 ? i - 2 : i + 1]]) > .06f)
                        throw new System.Exception("Invalid palm topology " + mesh.name);
            }
            int cases = 0, samples = 0; float maxError = 0;
            for (int a = 0; a < 4; a++) for (int w = 0; w < 3; w++)
                {
                    string key = a + "_" + w;
                    var f = new Performer(g.book, group.transform, a, w, false, false);
                    var anim = f.anim;
                    Transform Bone(HumanBodyBones b) => anim.GetBoneTransform(b);
                    anim.enabled = false;
                    var hands = f.root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.EndsWith(" hand")).ToArray();
                    if (hands.Length != 2) throw new System.Exception("Missing palms");
                    Vector3[] rest = null;
                    bool first = true;
                    foreach (string state in new[] { "Rifle Idle", "Rifle Aiming Idle", "Firing Rifle", "Reloading", "Hit Reaction", "Stand To Crouch", "Idle Crouching", "Crouch Walk Strafe Left", "Crouch Walk Strafe Right", "Crouch To Standing With Rifle", "Walking", "Strafe Left", "Strafe Right", "Run Left", "Run Right", "Rifle Run" })
                    {
                        if (a % 2 != 0) f.root.rotation = Quaternion.Euler(0, 180, 0);
                        f.Pose(state, state == "Firing Rifle" ? .035f : .1f);
                        int ticks = state == "Firing Rifle" ? 3 : state == "Reloading" ? 22 : 12;
                        void Step()
                        {
                            anim.Update(1f / 30); f.Align(1f / 30);
                            var gripFrame = Quaternion.Inverse(f.rifle.rotation);
                            var positions = hands.Select(r => gripFrame * (r.transform.position - f.rifle.position)).ToArray();
                            if (first) { rest = positions; first = false; }
                            for (int h = 0; h < 2; h++)
                            {
                                float distance = (positions[h] - rest[h]).magnitude;
                                var r = hands[h];
                                float twist = Quaternion.Angle(gripFrame * r.transform.rotation, Quaternion.Euler(0, -90, 0));
                                if (!float.IsFinite(distance) || distance > .001f || twist > .15f || !r.enabled || r.sharedMaterial.shader.name.Contains("Error"))
                                    throw new System.Exception($"Hand drift {key} {state} {distance} {twist}");
                                maxError = Mathf.Max(maxError, distance);
                            }
                            samples++;
                        }
                        for (int i = 0; i < ticks; i++) Step();
                        cases++;
                        yield return null;
                        Vector3 R = Bone(HumanBodyBones.RightHand).position, L = Bone(HumanBodyBones.LeftHand).position;
                        var q = f.rifle.rotation * Quaternion.Euler(0, -90, 0);
                        Vector3 center = (R + L) * .5f + q * Vector3.up * .025f;
                        string id = key + state.Replace(" ", "");
                        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(state)) throw new System.Exception("Wrong clip " + state);
                        Capture(id, center, q * new Vector3(-1, .17f, .35f), .205f, q * Vector3.up);
                        Capture(id + "R", R + q * Vector3.forward * .055f, q * new Vector3(1, -.22f, .4f), .148f, q * Vector3.up);
                        Capture(id + "L", L + q * new Vector3(.047f, .045f, .065f), q * new Vector3(.78f, -.48f, 1), .125f, q * Vector3.up);
                        Capture(id + "Back", R + q * Vector3.forward * .10f, q * new Vector3(-1, -.84f, 1), .135f, q * Vector3.up);
                        if (w == 0) Capture(id + "Full", Bone(HumanBodyBones.Chest).position + Vector3.up * .09f, f.root.rotation * new Vector3(-.3f, .1f, 1), .43f, Vector3.up);
                        float duration = anim.GetCurrentAnimatorStateInfo(0).length;
                        for (int i = ticks; i < Mathf.CeilToInt(30 * duration); i++) Step();
                        File.AppendAllText(dir + "test.txt", id + " " + R.ToString("F3") + " " + L.ToString("F3") + "\n");
                    }
                    f.root.gameObject.SetActive(false); Object.Destroy(f.root.gameObject);
                    yield return null;
                }
            c.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(tex);
            File.AppendAllText(dir + "test.txt", $"PASS {cases} combinations, {samples} samples, max wrist drift {maxError * 1000:F4} mm.\nDONE\n");

        }
    }
}
