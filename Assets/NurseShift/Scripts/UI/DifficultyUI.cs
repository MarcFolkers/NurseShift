using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// Small rounded "pill" buttons for the title screen, in the same card style as DayNight.BuildTitleToggle:
    /// a coloured dot on the left, a dim kicker line and the current value underneath. Clicking calls onClick,
    /// after which the label and dot are refreshed from the getters.
    /// </summary>
    internal static class TitlePill
    {
        public static GameObject Make(RectTransform parent, string name, Vector2 anchoredPos, Vector2 size,
            string kicker, Func<string> value, Func<Color> dot, Action onClick)
        {
            TextMeshProUGUI label = null;
            Image icon = null, iconGlow = null;
            Button btn = null;
            void Refresh()
            {
                var c = dot != null ? dot() : Palette.Accent;
                if (label) label.text = "<size=62%><color=" + UIKit.Hex(Palette.TextDim) + ">" + kicker + "</color></size>\n" + (value != null ? value() : "");
                if (icon) icon.color = c;
                if (iconGlow) iconGlow.color = Palette.A(c, 0.45f);
            }
            btn = UIKit.Btn(parent, name, Palette.A(Palette.PanelRaised, 0.92f), Palette.Text, 19, () =>
            {
                onClick?.Invoke();
                Refresh();
                if (btn) btn.StartCoroutine(UIKit.Pop(btn.transform, 0.25f, 0f, 0.94f));
            }, out label);
            var rt = (RectTransform)btn.transform;
            rt.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), anchoredPos, size);
            var outline = btn.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.A(Palette.PanelLine, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            iconGlow = UIKit.Panel(btn.transform, "Icon glow", Color.white, UIKit.Glow);
            iconGlow.raycastTarget = false;
            iconGlow.type = Image.Type.Simple;
            iconGlow.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(50, 50));
            icon = UIKit.Panel(btn.transform, "Icon", Color.white, UIKit.Circle);
            icon.raycastTarget = false;
            icon.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(18, 18));
            label.alignment = TextAlignmentOptions.Left;
            label.lineSpacing = -6f;
            label.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(54, 2), new Vector2(-10, -2));
            label.transform.SetAsLastSibling();
            Refresh();
            return btn.gameObject;
        }
    }

    /// <summary>Title-screen toggle that cycles Calm night / Normal / Winter pressure (stored in GameDifficulty).</summary>
    public static class DifficultyUI
    {
        public static Color ColorOf(Difficulty d) => d == Difficulty.Calm ? Palette.Good : d == Difficulty.Winter ? Palette.High : Palette.Calm;

        public static Difficulty Next(Difficulty d) => d == Difficulty.Calm ? Difficulty.Normal : d == Difficulty.Normal ? Difficulty.Winter : Difficulty.Calm;

        /// <summary>
        /// Builds the pill on the title root (anchored middle-left like the shift toggle). Suggested: pos (802, -412),
        /// right of the "Sound settings" button. Each click cycles the difficulty, saves it and calls changed.
        /// </summary>
        public static GameObject BuildTitleToggle(RectTransform parent, Vector2 pos, Action<Difficulty> changed)
        {
            return TitlePill.Make(parent, "Difficulty", pos, new Vector2(220, 60), L.T("DIFFICULTY  ·  change"),
                () => GameDifficulty.Label(GameDifficulty.Level),
                () => ColorOf(GameDifficulty.Level),
                () =>
                {
                    GameDifficulty.Level = Next(GameDifficulty.Level);
                    changed?.Invoke(GameDifficulty.Level);
                });
        }
    }
}
