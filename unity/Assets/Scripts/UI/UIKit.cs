using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HoldingSim.UI
{
    /// <summary>
    /// Arayüzü tamamen kodla kuran küçük yardımcı. Sahne ya da prefab düzenlemek gerekmez;
    /// bu sayede proje bilgisayarda Unity açmadan, bulutta derlenebilir.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Bg = Hex("#18252a");
        public static readonly Color Card = Hex("#22323a");
        public static readonly Color Card2 = Hex("#2b3c45");
        public static readonly Color Line = Hex("#33464f");
        public static readonly Color Acc = Hex("#f4c24d");
        public static readonly Color AccDark = Hex("#3a3214");
        public static readonly Color Green = Hex("#5fd38d");
        public static readonly Color Red = Hex("#ff7a6e");
        public static readonly Color Blue = Hex("#7cc4ff");
        public static readonly Color Text = Hex("#eef3f6");
        public static readonly Color Dim = Hex("#9bb0ba");

        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform r, float l = 0, float t = 0, float rr = 0, float b = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
            return r;
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 30, Color? color = null, FontStyle style = FontStyle.Normal,
                                 TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var r = Rect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color ?? Text;
            t.fontStyle = style; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string text, UnityAction onClick, bool primary = true, int size = 30)
        {
            var img = Panel(parent, primary ? Acc : Card2, "Button");
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); b.colors = cb;
            b.onClick.AddListener(onClick);
            var t = Label(img.transform, text, size, primary ? Hex("#1a1205") : Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 16, 0, 16, 0);
            Height(img.gameObject, 96);
            return b;
        }

        public static void SetButtonText(Button b, string text) { var t = b.GetComponentInChildren<Text>(); if (t) t.text = text; }

        public static InputField Input(Transform parent, string placeholder, bool password = false, InputField.ContentType type = InputField.ContentType.Standard)
        {
            var img = Panel(parent, Hex("#0f1a1e"), "Input");
            Height(img.gameObject, 96);
            var f = img.gameObject.AddComponent<InputField>();
            var txt = Label(img.transform, "", 32);
            txt.supportRichText = false;
            Stretch(txt.rectTransform, 24, 0, 24, 0);
            var ph = Label(img.transform, placeholder, 32, Dim, FontStyle.Italic);
            Stretch(ph.rectTransform, 24, 0, 24, 0);
            f.textComponent = txt; f.placeholder = ph;
            f.contentType = password ? InputField.ContentType.Password : type;
            return f;
        }

        public static RectTransform VStack(Transform parent, float spacing = 18, int padding = 0, string name = "VStack")
        {
            var r = Rect(name, parent);
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return r;
        }

        public static RectTransform HStack(Transform parent, float spacing = 14, string name = "HStack")
        {
            var r = Rect(name, parent);
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = false;
            return r;
        }

        /// <summary>Sabit genişlikli öğeleri (resim, ikon) germeyen satır; esnemesi gereken öğeye Flex() uygula</summary>
        public static RectTransform Row(Transform parent, float spacing = 14)
        {
            var r = HStack(parent, spacing, "Row");
            r.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            return r;
        }

        public static T Flex<T>(T c) where T : Component
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1; le.minWidth = 0;
            return c;
        }

        /// <summary>İçeriğine göre büyüyen kart</summary>
        public static RectTransform CardBox(Transform parent, Color? color = null, int padding = 28, float spacing = 14)
        {
            var img = Panel(parent, color ?? Card, "Card");
            var v = img.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            img.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return img.rectTransform;
        }

        public static LayoutElement Height(GameObject go, float h)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = h; le.preferredHeight = h;
            return le;
        }

        public static LayoutElement Width(GameObject go, float w, bool flexible = false)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredWidth = w; le.minWidth = w; le.flexibleWidth = flexible ? 1 : 0;
            return le;
        }

        /// <summary>Dikey kaydırılabilir alan. Dönen nesneye içerik eklenir.</summary>
        public static RectTransform Scroll(Transform parent, out ScrollRect scroll, int padding = 32, float spacing = 24)
        {
            var root = Rect("Scroll", parent);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 40;
            var vp = Rect("Viewport", root);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var vpImg = vp.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0);
            var content = Rect("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(padding, padding, padding, padding + 40);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vp; scroll.content = content;
            return content;
        }

        /* ---------------- Görseller (Resources/Art, Resources/Icons) ---------------- */
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        public static Texture2D Tex(string path)
        {
            if (texCache.TryGetValue(path, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>(path);
            texCache[path] = t;
            return t;
        }

        /// <summary>Sabit boyutlu resim; boyut 0 ise genişliği esner, yükseklik en-boy oranından gelir</summary>
        public static RawImage Img(Transform parent, string path, float w, float h, Color? tint = null)
        {
            var r = Rect("Img_" + path, parent);
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = Tex(path);
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            if (w > 0) { le.preferredWidth = w; le.minWidth = w; le.flexibleWidth = 0; }
            else le.flexibleWidth = 1;
            if (img.texture == null) img.color = new Color(0, 0, 0, 0);
            return img;
        }

        /// <summary>Beyaz çizgi ikonu verilen renkte çizer</summary>
        public static RawImage Icon(Transform parent, string name, float size, Color color) => Img(parent, "Icons/" + name, size, size, color);

        /// <summary>Resim, kutuyu kaplayacak biçimde ortalanır ve kırpılır (object-fit: cover)</summary>
        public static RawImage Cover(Transform parent, string path, float h, float aspect = 800f / 700f)
        {
            var box = Rect("Cover", parent);
            box.gameObject.AddComponent<RectMask2D>();
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h; le.flexibleWidth = 1;
            var r = Rect("Img", box);
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = Tex(path);
            img.raycastTarget = false;
            var fit = r.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = aspect;
            if (img.texture == null) img.color = new Color(0, 0, 0, 0);
            return img;
        }

        /// <summary>Projenin ilerlemesine göre şantiye çizimi: 1 temel, 2 kaba, 3 ince işçilik, 4 teslim</summary>
        public static string SitePhase(double progress, bool done)
        {
            if (done) return "Art/santiye-4";
            if (progress < 0.2) return "Art/santiye-1";
            if (progress < 0.6) return "Art/santiye-2";
            return "Art/santiye-3";
        }

        public static Image ProgressBar(Transform parent, float value, Color? fill = null, float height = 18)
        {
            var bg = Panel(parent, Hex("#0f1a1e"), "Bar");
            Height(bg.gameObject, height);
            var f = Panel(bg.transform, fill ?? Acc, "Fill");
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
            f.rectTransform.offsetMin = Vector2.zero; f.rectTransform.offsetMax = Vector2.zero;
            return f;
        }

        public static void SetProgress(Image fill, float value) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1);

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }


        /* ---------------- Açılır pencere, seçim, sayaç ---------------- */
        public static RectTransform OverlayHost;

        /// <summary>Alttan açılan pencere. İçerik eklenecek alanı döndürür; close ile kapatılır.</summary>
        public static RectTransform Sheet(string title, out Action close)
        {
            var root = Rect("Sheet", OverlayHost);
            Stretch(root);
            root.SetAsLastSibling();
            var back = Panel(root, new Color(0, 0, 0, 0.62f), "Backdrop");
            Stretch(back.rectTransform);
            var go = root.gameObject;
            Action doClose = () => { if (go != null) UnityEngine.Object.Destroy(go); };
            var bb = back.gameObject.AddComponent<Button>(); bb.transition = Selectable.Transition.None; bb.onClick.AddListener(() => doClose());
            var panel = Panel(root, Card, "SheetPanel");
            panel.rectTransform.anchorMin = new Vector2(0, 0); panel.rectTransform.anchorMax = new Vector2(1, 0.9f);
            panel.rectTransform.offsetMin = Vector2.zero; panel.rectTransform.offsetMax = Vector2.zero;
            var head = Panel(panel.transform, Card2, "SheetHead");
            head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1); head.rectTransform.pivot = new Vector2(0.5f, 1);
            head.rectTransform.sizeDelta = new Vector2(0, 130); head.rectTransform.anchoredPosition = Vector2.zero;
            var t = Label(head.transform, title, 38, Text, FontStyle.Bold);
            Stretch(t.rectTransform, 36, 0, 220, 0);
            var cb = Button(head.transform, "Kapat", () => doClose(), false, 28);
            var cr = (RectTransform)cb.transform; cr.anchorMin = new Vector2(1, 0.5f); cr.anchorMax = new Vector2(1, 0.5f); cr.pivot = new Vector2(1, 0.5f);
            cr.sizeDelta = new Vector2(180, 88); cr.anchoredPosition = new Vector2(-24, 0);
            var body = Rect("SheetBody", panel.transform);
            Stretch(body, 0, 130, 0, 0);
            var content = Scroll(body, out _, 32, 20);
            Stretch((RectTransform)content.parent.parent);
            close = doClose;
            return content;
        }

        /// <summary>Yan yana seçim düğmeleri. Seçim değişince onChange çağrılır.</summary>
        public static void Segment(Transform parent, string[] labels, int selected, Action<int> onChange, int size = 26)
        {
            var row = HStack(parent, 10);
            var buttons = new Button[labels.Length];
            Action<int> paint = sel =>
            {
                for (int k = 0; k < buttons.Length; k++)
                {
                    buttons[k].GetComponent<Image>().color = k == sel ? Acc : Card2;
                    buttons[k].GetComponentInChildren<Text>().color = k == sel ? Hex("#1a1205") : Text;
                }
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                buttons[i] = Button(row, labels[i], () => { paint(idx); onChange(idx); }, false, size);
                Height(buttons[i].gameObject, 84);
            }
            paint(selected);
        }

        /// <summary>Eksi / değer / artı sayacı</summary>
        public static Text Stepper(Transform parent, string label, int value, int min, int max, Action<int> onChange)
        {
            var row = HStack(parent, 12);
            var l = Label(row, label, 30, Dim);
            Width(l.gameObject, 300, true);
            int v = value;
            Text val = null;
            var minus = Button(row, "−", () => { if (v > min) { v--; val.text = v.ToString(); onChange(v); } }, false, 40);
            Width(minus.gameObject, 110);
            val = Label(row, v.ToString(), 40, Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            Width(val.gameObject, 130);
            var plus = Button(row, "+", () => { if (v < max) { v++; val.text = v.ToString(); onChange(v); } }, false, 40);
            Width(plus.gameObject, 110);
            return val;
        }

        /// <summary>Anahtar · değer satırları</summary>
        public static Text KV(Transform parent, string key, string value, Color? valueColor = null)
        {
            var row = HStack(parent, 10);
            var k = Label(row, key, 28, Dim);
            Width(k.gameObject, 420, true);
            var v = Label(row, value, 28, valueColor ?? Text, FontStyle.Bold, TextAnchor.MiddleRight);
            Width(v.gameObject, 420, true);
            return v;
        }

        public static void Divider(Transform parent)
        {
            var d = Panel(parent, Line, "Divider");
            Height(d.gameObject, 2);
        }

        public static string Pct(double v, int dec = 0) => "%" + (v * 100).ToString(dec == 0 ? "0" : "0." + new string('0', dec), Tr);
        public static string N0(double v) => v.ToString("#,0", Tr);
        public static string Fmt(double v, string format) => v.ToString(format, Tr);
        public static string TrUpper(string s) => (s ?? "").Replace("i", "İ").Replace("ı", "I").ToUpperInvariant();

        public static double ParseNum(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            s = s.Replace(".", "").Replace(" ", "").Replace("TL", "").Replace(",", ".");
            double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var r);
            return r;
        }

        /* ---------------- Biçimlendirme ---------------- */
        static readonly System.Globalization.NumberFormatInfo Tr = new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

        public static string Money(double v)
        {
            double a = Math.Abs(v);
            string s = a >= 1e9 ? (v / 1e9).ToString("0.#", Tr) + " Mr" : a >= 1e6 ? (v / 1e6).ToString("0.#", Tr) + " Mn"
                     : a >= 1e3 ? (v / 1e3).ToString("0.#", Tr) + " B" : v.ToString("0", Tr);
            return s + " TL";
        }

        public static string Full(double v) => v.ToString("#,0", Tr) + " TL";

        public static string Duration(TimeSpan t)
        {
            if (t.TotalSeconds <= 0) return "hazır";
            if (t.TotalHours >= 24) return $"{(int)t.TotalDays} gün {t.Hours} sa";
            if (t.TotalMinutes >= 60) return $"{(int)t.TotalHours} sa {t.Minutes} dk";
            if (t.TotalSeconds >= 60) return $"{t.Minutes} dk {t.Seconds} sn";
            return $"{t.Seconds} sn";
        }
    }
}
