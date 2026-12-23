using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Cay
{
    public class InkUI
    {
        public static readonly Color Ink = new Color32(15, 26, 39, 255), Gold = new Color32(255, 203, 59, 255), Mint = new Color32(92, 242, 179, 255), Red = new Color32(255, 91, 68, 255), White = Color.white;
        readonly CayBook b;
        readonly Canvas canvas;
        readonly Transform baseLayer;
        readonly Func<int> width, height;
        readonly Func<Rect> safe;
        RectTransform page;
        public float H { get; private set; }
        public float mid => H * .5f;
        public float scale { get; private set; }
        public Rect frame;
        public class ActionZone
        {
            public Rect bounds;
            public Action act;
            public RectTransform rect;
            public bool down;
        }
        readonly List<ActionZone> buttons = new();
        public InkUI(CayBook book, Camera cam)
        {
            b = book;
            canvas = new GameObject("Field HUD", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = .15f;
            baseLayer = canvas.transform;
            width = () => cam.targetTexture ? cam.targetTexture.width : Screen.width;
            height = () => cam.targetTexture ? cam.targetTexture.height : Screen.height;
            safe = () => cam.targetTexture ? new Rect(0, 0, width(), height()) : Screen.safeArea;
            Layout(cam);
        }
        public bool Layout(Camera cam)
        {
            var r = safe(); if (r.width <= 0 || r.height <= 0) r = new Rect(0, 0, width(), height());
            float w = Mathf.Min(r.width, r.height * 400 / 690f); var newFrame = new Rect(r.center.x - w / 2, r.y, w, r.height);
            if (frame == newFrame) return false;
            frame = newFrame; scale = w / 400; H = frame.height / scale; canvas.scaleFactor = scale;
            cam.rect = new Rect(frame.x / width(), frame.y / height(), frame.width / width(), frame.height / height());
            return true;
        }
        public Vector2 Point(Vector2 px) => new Vector2((px.x - frame.x) / scale, (frame.yMax - px.y) / scale);
        public void Clear()
        {
            buttons.Clear();
            if (page) { page.gameObject.SetActive(false); Object.Destroy(page.gameObject); }
            page = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(baseLayer, false); page.anchorMin = page.anchorMax = page.pivot = new Vector2(.5f, .5f);
            page.anchoredPosition = Vector2.zero; page.sizeDelta = new Vector2(400, H); page.localScale = Vector3.one;
        }
        public void Animate(float t)
        {
            if (!page) return;
            page.anchoredPosition = new Vector2(0, -Mathf.Pow(Mathf.Clamp01(1 - t * 6), 3) * scale * 26);
            foreach (var a in buttons) a.rect.localScale = Vector3.Lerp(a.rect.localScale, Vector3.one * (a.down ? .92f : 1), Time.unscaledDeltaTime * 32);
        }
        public ActionZone Find(Vector2 v)
        {
            for (int i = buttons.Count - 1; i >= 0; i--) if (buttons[i].bounds.Contains(v)) return buttons[i]; return null;
        }
        RectTransform Node(string name, float x, float y, float w, float h, Transform parent = null)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent ? parent : page, false); rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = Vector2.one * .5f;
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h); return rt;
        }
        public RawImage Box(float x, float y, float w, float h, Color color, Transform parent = null)
        {
            var img = Node("Ink", x, y, w, h, parent).gameObject.AddComponent<RawImage>();
            img.color = color; img.raycastTarget = false; return img;
        }
        public RawImage Art(string name, float x, float y, float w, float h, bool fit = true, Transform parent = null)
        {
            var tex = b.Pic(name);
            if (fit && tex) { float s = Mathf.Min(w / tex.width, h / tex.height); w = s * tex.width; h = s * tex.height; }
            var raw = Box(x, y, w, h, White, parent); raw.name = name; raw.texture = tex; return raw;
        }
        public void Back(bool shop = false)
        {
            float fill = H * 1.7768f;
            Art(shop ? "BackdropShop" : "BackdropCay", shop ? 200 : 274 - fill * .222f, mid, fill, H, false);
            if (shop) Box(200, mid, 400, H, new Color(.025f, .065f, .11f, .65f));
        }
        public Text Label(string text, float x, float y, float w, float h, int size, Color color, bool italic = false, bool edge = false, Transform parent = null)
        {
            var label = Node("Type", x, y, w, h, parent).gameObject.AddComponent<Text>();
            label.font = italic ? b.display : b.body; label.fontSize = size; label.text = text; label.color = color;
            label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            if (edge) { var v = label.gameObject.AddComponent<Outline>(); v.effectColor = Ink; v.effectDistance = new Vector2(Mathf.Max(1, size * .055f), -Mathf.Max(1, size * .06f)); }
            return label;
        }
        public RawImage Button(string text, float x, float y, float w, float h, Action act, int plate = 3, int size = 18, string icon = null)
        {
            var rt = Node(text, x, y, w, h);
            Box(w * .5f, h * .5f + 3, w - 9, h - 2, new Color(0, 0, 0, .58f), rt);
            var a = Art("Plate" + plate, w * .5f, h * .5f, w, h, false, rt);
            if (icon != null) Art(icon, text.Length == 0 ? w * .5f : w * .17f, h * .5f, h * .66f, h * .7f, true, rt);
            if (text.Length > 0) Label(text, w * (icon == null ? .5f : .56f), h * .49f, w, h, size, plate == 3 || plate == 0 ? Ink : White, true, plate != 3 && plate != 0, rt);
            if (act == null) { a.color = new Color(.42f, .46f, .49f, 1); }
            else buttons.Add(new ActionZone { bounds = new Rect(x - w / 2, y - h / 2, w, h), rect = rt, act = act });
            return a;
        }
        public void Panel(float y, float h, float w = 365)
        {
            Box(200, y + 3, w + 4, h + 4, new Color(.015f, .025f, .04f, .86f));
            Box(200, y, w, h, new Color(.064f, .112f, .17f, .94f)); Box(200, y - h / 2, w, 3, Gold);
        }
        public Text Wallet(int cash)
        {
            Box(80, 38, 132, 38, new Color(.024f, .056f, .09f, .93f));
            Art("Gear6", 39, 37, 41, 32); return Label("$ " + cash, 99, 37, 83, 34, 19, Mint, true);
        }
    }
}
