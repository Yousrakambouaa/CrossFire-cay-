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
        public float W { get; private set; }
        public bool Wide { get; private set; }
        public float Center => W * .5f;
        public Vector2 screenCenter { get; private set; }
        public Vector2 extent { get; private set; }
        public float shortScale => 400f / Mathf.Min(frame.width, frame.height) * scale;
        Vector2 offset;
        Vector2Int dimensions;
#if UNITY_EDITOR
        public Rect? testSafeArea;
#endif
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
#if UNITY_EDITOR
            if(testSafeArea.HasValue)r=testSafeArea.Value;
#endif
            var size = new Vector2Int(width(), height());
            if (size.x < 1 || size.y < 1 || r.width < 1 || r.height < 1) return false;
            if (frame == r && size == dimensions) return false;
            dimensions = size; frame = r;
            Wide = size.x > size.y;
            scale = Wide ? Mathf.Min(r.width / 680, r.height / 400) : Mathf.Min(r.width / 400, r.height / 690);
            W = Wide ? r.width / scale : 400;
            H = r.height / scale;
            extent = new Vector2(size.x, size.y) / scale;
            offset = (r.center - new Vector2(size.x, size.y) * .5f) / scale;
            screenCenter = new Vector2(Center - offset.x, mid + offset.y);
            canvas.scaleFactor = scale;
            cam.rect = new Rect(0, 0, 1, 1);
            return true;
        }
        public Vector2 Point(Vector2 px) => new Vector2((px.x - frame.center.x) / scale + Center, (frame.yMax - px.y) / scale);
        public Vector2 Viewport(Vector3 v) => screenCenter + Vector2.Scale(new Vector2(v.x - .5f, .5f - v.y), extent);
        public void Flood(Color color) => Box(screenCenter.x, screenCenter.y, extent.x, extent.y, color);
        public void Clear()
        {
            buttons.Clear();
            if (page) { page.gameObject.SetActive(false); Object.Destroy(page.gameObject); }
            page = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(baseLayer, false); page.anchorMin = page.anchorMax = page.pivot = new Vector2(.5f, .5f);
            page.anchoredPosition = offset; page.sizeDelta = new Vector2(W, H); page.localScale = Vector3.one;
        }
        public void Animate(float t)
        {
            if (!page) return;
            page.anchoredPosition = offset;
            foreach (var a in buttons) a.rect.localScale = Vector3.Lerp(a.rect.localScale, Vector3.one * (a.down ? .92f : 1), Time.unscaledDeltaTime * 32);
        }
        public ActionZone Zone(RectTransform rect, Rect bounds, Action click)
        {
            var zone = new ActionZone { rect = rect, bounds = bounds, act = click };
            buttons.Add(zone);
            return zone;
        }
        public ActionZone Find(Vector2 v)
        {
            for (int i = buttons.Count - 1; i >= 0; i--) if (buttons[i].bounds.Contains(v)) return buttons[i]; return null;
        }
        public RectTransform Node(string name, float x, float y, float w, float h, Transform parent = null)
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
        public void Back(bool shop = false, int arena = 0)
        {
            string id = shop ? "BackdropShop" : "BackdropCay";
            var tex = arena == 0 ? b.Pic(id) : Resources.Load<Texture2D>("Arenas/Home" + arena);
            float aspect = (float)tex.width / tex.height;
            float w = Mathf.Max(extent.x, extent.y * aspect), h = w / aspect;
            float x = shop || Wide ? screenCenter.x : Mathf.Max(screenCenter.x + (extent.x - w) * .5f, 274 - w * .222f);
            Box(arena == 0 ? x : screenCenter.x, screenCenter.y + (h - extent.y) * (shop ? .28f : .5f), w, h, White).texture = tex;
            if (shop) Flood(new Color(.025f, .065f, .11f, .65f));
        }
        public void ShopScene(float y, float height)
        {
            var tex = b.Pic("BackdropShop");
            float aspect = (float)tex.width / tex.height;
            float w = Mathf.Max(extent.x, height * aspect);
            Art("BackdropShop", screenCenter.x, y, w, w / aspect, false);
        }
        public Text Label(string text, float x, float y, float w, float h, int size, Color color, bool italic = false, bool edge = false, Transform parent = null)
        {
            var label = Node("Type", x, y, w, h, parent).gameObject.AddComponent<Text>();
            label.font = italic ? b.display : b.body; label.fontSize = size; label.text = text; label.color = color;
            label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
            if (text.Length > 0 && label.preferredWidth > w - 2)
            {
                label.fontSize = Mathf.Max(10, Mathf.FloorToInt(size * (w - 2) / label.preferredWidth));
            }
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
        public void Panel(float y, float h, float w = 365, float x = 200)
        {
            Box(x, y + 3, w + 4, h + 4, new Color(.015f, .025f, .04f, .86f));
            Box(x, y, w, h, new Color(.064f, .112f, .17f, .94f)); Box(x, y - h / 2, w, 3, Gold);
        }
        public Text Wallet(int cash)
        {
            Box(80, 38, 132, 38, new Color(.024f, .056f, .09f, .93f));
            Art("Gear6", 39, 37, 41, 32); return Label("$ " + cash, 99, 37, 83, 34, 19, Mint, true);
        }
    }
}
