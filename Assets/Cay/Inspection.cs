using UnityEngine;

namespace Cay
{
    // One small render target exists only while an inventory or crew panel is visible.
    public sealed class Inspection
    {
        readonly Transform root, subject;
        readonly Camera lens;
        readonly RenderTexture buffer;
        readonly Performer model;
        readonly float yaw, tilt;

        public Inspection(CayBook book, Profile profile, InkUI ui, int index, float y, bool crew)
        {
            root = new GameObject("Inspection booth").transform;
            root.position = new Vector3(200, 0, 0);
            lens = new GameObject("Inspection camera").AddComponent<Camera>();
            lens.transform.SetParent(root, false);
            lens.orthographic = true;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.064f, .112f, .17f, 1);
            lens.depth = -5;
            lens.nearClipPlane = .05f;
            lens.farClipPlane = 8;
            lens.allowHDR = false;
            float w = 328, h = crew ? 220 : 114;
            buffer = new RenderTexture((int)w * 2, (int)h * 2, 24);
            lens.targetTexture = buffer;
            if (crew)
            {
                model = new Performer(book, root, index, profile.rifle, profile.helmet, profile.vest);
                subject = model.root;
                lens.orthographicSize = .558f;
                lens.transform.localPosition = new Vector3(0, 1.333f, -3);
                yaw = 161;
            }
            else
            {
                subject = Object.Instantiate(book.Model(book.items[index].model), root).transform;
                bool gun = index < 3;
                lens.orthographicSize = gun ? .264f : .62f;
                lens.transform.localPosition = new Vector3(0, gun ? (index == 2 ? .19f : .135f) : index == 5 ? .31f : .46f, -3);
                yaw = gun ? 172 : 154;
                tilt = gun ? 8 : 0;
            }
            ui.Box(200, y, w, h, Color.white).texture = buffer;
            Tick();
        }

        public void Tick()
        {
            subject.localRotation = Quaternion.Euler(0, yaw + 12 * Mathf.Sin(Time.unscaledTime * .82f), tilt);
            model?.Align();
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
