using System;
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
