using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// The learning book: every "Why it matters" note that has come up in any shift, to read back afterwards.
    /// Opened from the title screen; the morning report lists the notes of the shift with the same blocks.
    /// </summary>
    public class LearnBook : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { IsOpen = false; }

        /// <summary>One note as a block for a vertical layout: title, body and source.</summary>
        public static void NoteBlock(Transform content, string key)
        {
            if (!LearnCards.TryGet(key, out var note)) return;
            var box = UIKit.Panel(content, "Note " + key, Palette.A(Palette.Cyan, 0.07f), UIKit.RoundedSmall);
            var vl = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(26, 22, 14, 16);
            vl.spacing = 6; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;

            var bar = UIKit.Panel(box.transform, "Accent", Palette.A(Palette.Cyan, 0.85f), UIKit.RoundedSmall);
            bar.raycastTarget = false;
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(8, 12), new Vector2(12, -12));

            UIKit.Text(box.transform, L.T(note.title), 20, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            var body = UIKit.Text(box.transform, L.T(note.body), 16, Palette.A(Palette.Text, 0.88f));
            body.lineSpacing = 3;
            UIKit.Text(box.transform, L.T(note.source), 13, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Italic);
        }

        /// <summary>Title-screen button that opens the book. Placed under the right-hand panels.</summary>
        public static GameObject BuildTitleButton(RectTransform parent, Action<string> sfx)
        {
            var b = UIKit.Btn(parent, "Learning book", Palette.A(Palette.PanelRaised, 0.92f), Palette.Text, 19, () =>
            {
                sfx?.Invoke("click");
                Open(parent.parent, sfx);
            }, out var label);
            label.text = L.T("Learning book") + "  <size=75%><color=" + UIKit.Hex(Palette.Cyan) + ">" + L.F("{0} of {1} notes", LearnCards.LearnedCount, LearnCards.Total) + "</color></size>";
            ((RectTransform)b.transform).At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-88, -412), new Vector2(356, 60));
            var outline = b.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.A(Palette.PanelLine, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return b.gameObject;
        }

        public static void Open(Transform canvas, Action<string> sfx)
        {
            if (IsOpen || canvas == null) return;
            var go = new GameObject("Learning book");
            go.transform.SetParent(canvas, false);
            go.AddComponent<RectTransform>();
            var book = go.AddComponent<LearnBook>();
            book.sfx = sfx;
            book.Build();
        }

        Action<string> sfx;
        float readyAt;

        void Build()
        {
            IsOpen = true;
            readyAt = Time.unscaledTime + 0.3f;
            var root = ((RectTransform)transform).Fill();
            var dim = gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.8f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Cyan, 0.45f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 960));
            var t = card.transform;

            var kick = UIKit.Text(t, L.T("LEARNING BOOK"), 15, Palette.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -64), new Vector2(-56, -36));
            var head = UIKit.Text(t, L.T("What you have learned on the ward"), 36, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            head.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -116), new Vector2(-56, -66));
            var count = UIKit.Text(t, L.F("{0} of {1} notes collected. New notes come up during your shifts, with learning mode on or off.", LearnCards.LearnedCount, LearnCards.Total), 16, Palette.TextDim);
            count.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -150), new Vector2(-56, -120));

            // scroll list
            var viewport = UIKit.Node("Viewport", t).Place(Vector2.zero, Vector2.one, new Vector2(4, 104), new Vector2(-4, -160));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.002f);
            var content = UIKit.Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(52, 52, 12, 24);
            vl.spacing = 12; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
            scroll.scrollSensitivity = 40f; scroll.movementType = ScrollRect.MovementType.Clamped;

            int locked = 0;
            foreach (var key in LearnCards.AllKeys)
            {
                if (LearnCards.Learned(key)) NoteBlock(content, key);
                else locked++;
            }
            if (LearnCards.LearnedCount == 0)
                UIKit.Text(content, L.T("Nothing here yet. Play a shift: every dilemma and key moment adds a note."), 18, Palette.TextDim);
            if (locked > 0)
            {
                var row = UIKit.Panel(content, "Locked", Palette.A(Palette.PanelRaised, 0.6f), UIKit.RoundedSmall);
                var rl = row.gameObject.AddComponent<VerticalLayoutGroup>();
                rl.padding = new RectOffset(26, 22, 14, 14); rl.childControlHeight = true; rl.childControlWidth = true; rl.childForceExpandHeight = false;
                UIKit.Text(row.transform, locked == 1 ? L.T("1 more note to find. It comes up during a shift.") : L.F("{0} more notes to find. They come up during your shifts.", locked), 16, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Italic);
            }

            // bottom bar
            var sep = UIKit.Panel(t, "Separator", Palette.A(Palette.PanelLine, 0.9f), UIKit.RoundedSmall);
            sep.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 96), new Vector2(-40, 98));
            var close = UIKit.Btn(t, L.T("Close"), Palette.Accent, Palette.Black, 20, Close, out _);
            ((RectTransform)close.transform).At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(320, 56));
            var hint = UIKit.Text(t, L.T("Esc or Enter  close  ·  scroll to read"), 13, Palette.TextDim, TextAlignmentOptions.Right);
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(180, 40), new Vector2(-56, 68));
            StartCoroutine(UIKit.Pop(outer, 0.25f, 0f, 0.96f));
        }

        void Close()
        {
            if (!IsOpen) return;
            sfx?.Invoke("click");
            IsOpen = false;
            Destroy(gameObject);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Time.unscaledTime < readyAt) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Close();
        }

        void OnDestroy() { if (IsOpen) IsOpen = false; }
    }
}
