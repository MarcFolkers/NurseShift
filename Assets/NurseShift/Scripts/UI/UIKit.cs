using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>Tiny code-only UI kit: rounded sprites, panels, text, buttons, tweens.</summary>
    public static class UIKit
    {
        public static TMP_FontAsset Font;
        public static Sprite Rounded, RoundedSmall, Circle, Glow, GradientSprite, HGradientSprite;

        public static void Init(TMP_FontAsset font)
        {
            Font = font ? font : TMP_Settings.defaultFontAsset;
            Rounded = MakeRounded(64, 18);
            RoundedSmall = MakeRounded(32, 8);
            Circle = MakeRounded(64, 32);
            Glow = MakeGlow(64);
            GradientSprite = MakeGradient();
            HGradientSprite = MakeHGradient();
        }

        static Sprite MakeRounded(int n, float r)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Tex.RoundRectDist(x + 0.5f, y + 0.5f, n, n, r);
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
            }
            t.SetPixels(px);
            t.Apply();
            float b = Mathf.Min(r + 1, n / 2f - 1);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeGlow(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Tex.RoundRectDist(x + 0.5f, y + 0.5f, n, n, 28f);
                float a = Mathf.Clamp01(1f - (d + 24f) / 24f);
                px[y * n + x] = new Color(1, 1, 1, a * a * 0.9f);
            }
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(30, 30, 30, 30));
        }

        static Sprite MakeGradient()
        {
            var t = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[4 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 4; x++)
                px[y * 4 + x] = new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, y / 63f));
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeHGradient()
        {
            var t = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[64 * 4];
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 64; x++)
                px[y * 64 + x] = new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, x / 63f));
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 64, 4), new Vector2(0.5f, 0.5f));
        }

        public static bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        // ------------------------------------------------------------------ builders

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float pad = 0f)
            => rt.Place(Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));

        /// <summary>Anchor at a point with a fixed size.</summary>
        public static RectTransform At(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color c, Sprite sprite = null)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite ? sprite : Rounded;
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        /// <summary>A glassy card: soft outer glow, rounded fill and a hairline border.</summary>
        public static Image Card(Transform parent, string name, Color fill, Color line)
        {
            var glow = Panel(parent, name, Palette.A(Palette.Black, 0.55f), Glow);
            glow.raycastTarget = false;
            var inner = Panel(glow.transform, "Fill", line);
            inner.rectTransform.Fill(14f);
            var face = Panel(inner.transform, "Face", fill);
            face.rectTransform.Fill(1.5f);
            return face;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font) t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            // Shrink-to-fit: text never spills out of its box (longer Dutch strings, live values).
            // Preferred sizes (layout groups, fitters) still use the full size, so fitting text is unchanged.
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Max(9f, size * 0.6f);
            rt.gameObject.AddComponent<TextFitGuard>();
            return t;
        }

        /// <summary>Sets the size of a text made by UIKit.Text (respects shrink-to-fit).</summary>
        public static void SetSize(TextMeshProUGUI t, float size)
        {
            if (!t) return;
            t.fontSize = size;
            if (t.enableAutoSizing) { t.fontSizeMax = size; t.fontSizeMin = Mathf.Max(9f, size * 0.6f); }
        }

        public static UnityEngine.UI.Button Btn(Transform parent, string label, Color fill, Color textColor, float fontSize, Action onClick, out TextMeshProUGUI text)
        {
            var img = Panel(parent, "Button " + label, fill);
            var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.colorMultiplier = 1.3f;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            b.onClick.AddListener(() => onClick?.Invoke());
            img.gameObject.AddComponent<HoverPop>();
            text = Text(img.transform, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            text.rectTransform.Fill(6f);
            return b;
        }

        public static Image Bar(Transform parent, Color back, Color front, out Image fill)
        {
            var bg = Panel(parent, "Bar", back, RoundedSmall);
            var f = Panel(bg.transform, "Fill", front, RoundedSmall);
            f.rectTransform.Place(Vector2.zero, new Vector2(1, 1), Vector2.zero, Vector2.zero);
            f.rectTransform.pivot = new Vector2(0, 0.5f);
            fill = f;
            return bg;
        }

        public static void SetBar(Image fill, float v)
        {
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ------------------------------------------------------------------ tweens

        public static IEnumerator Fade(CanvasGroup g, float from, float to, float dur, float delay = 0f)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            float t = 0;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                if (g == null) yield break;
                g.alpha = Mathf.Lerp(from, to, Ease(t / dur));
                yield return null;
            }
            if (g) g.alpha = to;
        }

        public static IEnumerator Pop(Transform tr, float dur = 0.35f, float delay = 0f, float from = 0.92f)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            float t = 0;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                if (tr == null) yield break;
                float k = Ease(t / dur);
                float overshoot = Mathf.Sin(k * Mathf.PI) * 0.03f;
                tr.localScale = Vector3.one * (Mathf.Lerp(from, 1f, k) + overshoot);
                yield return null;
            }
            if (tr) tr.localScale = Vector3.one;
        }

        public static IEnumerator Slide(RectTransform rt, Vector2 from, Vector2 to, float dur, float delay = 0f)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            float t = 0;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                if (rt == null) yield break;
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, Ease(t / dur));
                yield return null;
            }
            if (rt) rt.anchoredPosition = to;
        }

        public static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - Mathf.Pow(1f - x, 3f);
        }
    }

    /// <summary>Gentle scale on hover for buttons and cards.</summary>
    public class HoverPop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public float amount = 1.03f;
        float target = 1f;
        public void OnPointerEnter(PointerEventData e) { target = amount; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void OnDisable() { target = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 14f);
            transform.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Generic click target for non-button UI elements.</summary>
    public class Clickable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action onClick;
        public Action<bool> onHover;
        public void OnPointerClick(PointerEventData e) => onClick?.Invoke();
        public void OnPointerEnter(PointerEventData e) => onHover?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => onHover?.Invoke(false);
    }

    /// <summary>
    /// Texts whose box has (almost) no height are meant to overflow (labels placed on a point): turn shrink-to-fit
    /// off for those once the layout has settled, so they keep their full size.
    /// </summary>
    public class TextFitGuard : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            yield return null;
            var t = GetComponent<TextMeshProUGUI>();
            if (!t || !t.enableAutoSizing) yield break;
            var r = t.rectTransform.rect;
            bool clips = t.overflowMode == TextOverflowModes.Ellipsis || t.overflowMode == TextOverflowModes.Truncate;
            if (clips || r.height < t.fontSizeMax * 0.9f || r.width < t.fontSizeMax * 1.5f)
            {
                t.enableAutoSizing = false;
                t.fontSize = t.fontSizeMax;
            }
            Destroy(this);
        }
    }
}
