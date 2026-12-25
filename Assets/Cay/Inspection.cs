using UnityEngine;

namespace Cay
{
    // One small render target exists only while an inventory or crew panel is visible.
    public sealed class Inspection
    {
        readonly Transform root, subject;
        readonly Camera lens;
        readonly RenderTexture buffer;
        readonly float yaw, tilt;
        readonly UnityEngine.UI.RawImage display;
        readonly float entered;
        readonly bool operative;

        public Inspection(CayBook book, Profile profile, InkUI ui, int index, float y, bool crew, float x = 200, float width = 328, float height = 0, bool clear = false)
        {
            root = new GameObject("Inspection booth").transform;
            root.position = new Vector3(200, 0, 0);
            lens = new GameObject("Inspection camera").AddComponent<Camera>();
            lens.transform.SetParent(root, false);
            lens.orthographic = true;
            lens.clearFlags = CameraClearFlags.SolidColor;
            operative = crew;
            entered = Time.unscaledTime;
            lens.backgroundColor = crew || clear ? Color.clear : new Color(.064f, .112f, .17f, 1);
            lens.depth = -5;
            lens.nearClipPlane = .05f;
            lens.farClipPlane = 8;
            lens.allowHDR = false;
            float w = width, h = height > 0 ? height : crew ? 220 : 114;
            float density = crew ? Mathf.Min(profile.high ? 2 : 1.5f, 1024f / Mathf.Max(w,h)) : 2;
            buffer = new RenderTexture((int)(w*density), (int)(h*density), 24, RenderTextureFormat.ARGB32);
            lens.targetTexture = buffer; lens.aspect = (float)buffer.width / buffer.height;
            if (crew)
            {
                var model = new Performer(book, root, index, profile.rifle, profile.helmet, profile.vest);
                subject = model.root;
                model.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                model.anim.updateMode = AnimatorUpdateMode.UnscaledTime;
                model.anim.Play("Rifle Idle", 0, .16f);
                model.anim.Update(0);
                var lighting = new MaterialPropertyBlock();
                foreach (var r in subject.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(lighting);
                    lighting.SetFloat("_Studio", 1);
                    r.SetPropertyBlock(lighting);
                }
                lens.orthographicSize = Mathf.Max(1.015f, .76f / lens.aspect);
                lens.transform.localPosition = new Vector3(Mathf.Lerp(.255f, .19f, Mathf.InverseLerp(.82f,1.03f,lens.aspect)), .91f, -3);
                yaw = 161;
            }
            else
            {
                subject = Object.Instantiate(book.Model(book.items[index].model), root).transform;
                bool gun = index < 3;
                lens.orthographicSize = gun ? Mathf.Max(.228f, .75f / lens.aspect) : Mathf.Max(.62f, .68f / lens.aspect);
                lens.transform.localPosition = new Vector3(0, gun ? (index == 2 ? .19f : .135f) : index == 5 ? .31f : .46f, -3);
                yaw = gun ? 172 : 154;
                tilt = gun ? 8 : 0;
            }
            display = ui.Box(x, y, w, h, Color.white);
            display.texture = buffer;
            Tick();
        }

        public void Tick()
        {
            if (operative)
            {
                float t = Mathf.Clamp01((Time.unscaledTime-entered)*4.5f);
                float ease = 1 - Mathf.Pow(1-t,3);
                subject.localRotation = Quaternion.Euler(0, yaw - 13*(1-ease) + 4*Mathf.Sin(Time.unscaledTime*.66f), 0);
                display.color = new Color(1,1,1,.45f+.55f*ease);
                display.rectTransform.localScale = Vector3.one*(.955f+.045f*ease);
                return;
            }
            subject.localRotation = Quaternion.Euler(0, yaw + 12 * Mathf.Sin(Time.unscaledTime * .82f), tilt);
        }

        public void Close()
        {
            lens.targetTexture = null;
            root.gameObject.SetActive(false);
            buffer.Release();
            Object.Destroy(buffer);
            Object.Destroy(root.gameObject);
        }
    }
}
