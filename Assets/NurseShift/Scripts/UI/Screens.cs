using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NurseShift
{
    // ====================================================================== DILEMMA MODAL

    public class DilemmaModal : MonoBehaviour
    {
        ShiftSim sim;
        AudioFx audioFx;
        RectTransform root;
        CanvasGroup group;
        Action onClosed;

        public bool Open => root != null;

        public void Init(ShiftSim s, AudioFx a)
        {
            sim = s;
            audioFx = a;
        }

        public void Show(Dilemma d, Transform canvas, Action closed)
        {
            onClosed = closed;
            sim.modalOpen = true;
            audioFx.Play(d.tint == Palette.Critical ? "alarm" : "open");

            root = UIKit.Node("Dilemma", canvas).Fill();
            group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.62f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(d.tint, 0.55f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 730));
            var t = card.transform;

            // header band
            var band = UIKit.Panel(t, "Band", Palette.A(d.tint, 0.18f));
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -58), Vector2.zero);
            var dot = UIKit.Panel(band.transform, "Dot", d.tint, UIKit.Circle);
            dot.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(14, 14));
            var sp = UIKit.Text(band.transform, d.speaker.ToUpper(), 15, d.tint, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            sp.characterSpacing = 5;
            sp.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(52, 0), new Vector2(-140, 0));
            var time = UIKit.Text(band.transform, sim.Now, 20, Palette.Text, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            time.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-26, 0));

            var title = UIKit.Text(t, d.title, 38, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -128), new Vector2(-40, -76));

            var body = UIKit.Text(t, d.body, 22, Palette.A(Palette.Text, 0.9f));
            body.lineSpacing = 8;
            body.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -425), new Vector2(-40, -138));
            body.maxVisibleCharacters = 0;
            typing = body;
            typed = 0f;

            var choiceRoot = UIKit.Node("Choices", t).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(32, 28), new Vector2(-32, 292));
            choiceGroup = choiceRoot.gameObject.AddComponent<CanvasGroup>();
            choiceGroup.alpha = 0f;
            choiceGroup.interactable = false;
            choiceGroup.blocksRaycasts = false;
            unlockAt = -1f;
            current = d;
            choiceList.Clear();
            var vl = choiceRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.LowerCenter;

            int i = 0;
            foreach (var c in d.choices)
            {
                if (c.available != null && !c.available()) continue;
                var choice = c;
                var b = UIKit.Btn(choiceRoot, "", Palette.PanelRaised, Palette.Text, 20, () => Choose(d, choice, outer), out var label);
                choiceList.Add(() => Choose(d, choice, outer));
                var img = b.GetComponent<Image>();
                img.color = Palette.PanelRaised;
                b.gameObject.AddComponent<LayoutElement>().preferredHeight = 82;
                var key = UIKit.Panel(b.transform, "Key", Palette.A(d.tint, 0.9f), UIKit.Circle);
                key.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(34, 34));
                var kt = UIKit.Text(key.transform, (i + 1).ToString(), 16, Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
                kt.rectTransform.Fill();
                label.text = choice.label;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(70, 12), new Vector2(-20, -14));
                var hint = UIKit.Text(b.transform, choice.hint, 16, Palette.TextDim, TextAlignmentOptions.BottomLeft);
                hint.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(70, 12), new Vector2(-20, -14));
                i++;
            }

            StartCoroutine(UIKit.Fade(group, 0, 1, 0.3f));
            StartCoroutine(UIKit.Slide(outer, new Vector2(0, -40), Vector2.zero, 0.45f));
        }

        // typewriter: 60 characters per second, choices unlock 0.6 s after the text is complete
        TextMeshProUGUI typing;
        float typed, unlockAt;
        CanvasGroup choiceGroup;
        Dilemma current;
        readonly List<Action> choiceList = new List<Action>();
        Action continueAction;

        void Update()
        {
            if (!Open) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool skip = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (mouse != null && mouse.leftButton.wasPressedThisFrame && choiceGroup != null && !choiceGroup.interactable);
            if (typing != null)
            {
                int total = typing.textInfo != null ? typing.textInfo.characterCount : typing.text.Length;
                if (total == 0) total = typing.text.Length;
                typed += Time.unscaledDeltaTime * 75f;
                if (skip) typed = total;
                typing.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(typed));
                if (typed >= total)
                {
                    typing.maxVisibleCharacters = 99999;
                    typing = null;
                    unlockAt = Time.unscaledTime + (skip ? 0.25f : 0.6f);
                }
                return;
            }
            if (choiceGroup != null && !choiceGroup.interactable && unlockAt > 0 && Time.unscaledTime >= unlockAt)
            {
                choiceGroup.interactable = true;
                choiceGroup.blocksRaycasts = true;
                StartCoroutine(UIKit.Fade(choiceGroup, 0, 1, 0.3f));
                for (int k = 0; k < choiceGroup.transform.childCount; k++)
                    StartCoroutine(UIKit.Pop(choiceGroup.transform.GetChild(k), 0.3f, k * 0.06f, 0.94f));
            }
            if (kb == null) return;
            if (choiceGroup != null && choiceGroup.interactable)
            {
                for (int k = 0; k < choiceList.Count && k < 4; k++)
                    if (kb[UnityEngine.InputSystem.Key.Digit1 + k].wasPressedThisFrame) { var a = choiceList[k]; choiceList.Clear(); a(); return; }
            }
            if (continueAction != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                var a = continueAction; continueAction = null; a();
            }
        }

        void Choose(Dilemma d, Choice c, RectTransform outer)
        {
            choiceList.Clear();
            choiceGroup = null;
            audioFx.Play("choose");
            c.apply?.Invoke();
            if (string.IsNullOrEmpty(c.outcome)) { Close(); return; }

            // outcome page replaces the card body
            var face = outer.GetChild(0).GetChild(0);
            for (int i = face.childCount - 1; i >= 0; i--)
            {
                var ch = face.GetChild(i);
                if (ch.name == "Band") continue;
                Destroy(ch.gameObject);
            }
            var you = UIKit.Text(face, "YOU CHOSE", 13, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            you.characterSpacing = 6;
            you.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -104), new Vector2(-40, -80));
            var title = UIKit.Text(face, c.label, 30, d.tint, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -190), new Vector2(-40, -108));
            var body = UIKit.Text(face, c.outcome, 22, Palette.Text);
            body.lineSpacing = 10;
            body.fontStyle = FontStyles.Italic;
            body.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -480), new Vector2(-40, -200));
            var g = body.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(UIKit.Fade(g, 0, 1, 0.8f, 0.1f));

            var b = UIKit.Btn(face, "Continue the shift", Palette.Accent, Palette.Panel, 20, Close, out _);
            continueReadyAt = Time.unscaledTime + 0.8f;
            StartCoroutine(EnableContinue());
            ((RectTransform)b.transform).At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(320, 60));
            StartCoroutine(UIKit.Pop(b.transform, 0.35f, 0.5f, 0.8f));
        }

        float continueReadyAt;
        System.Collections.IEnumerator EnableContinue()
        {
            while (Time.unscaledTime < continueReadyAt) yield return null;
            if (Open) continueAction = Close;
        }

        void Close()
        {
            continueAction = null;
            typing = null;
            audioFx.Play("click");
            if (root) Destroy(root.gameObject);
            root = null;
            sim.modalOpen = false;
            onClosed?.Invoke();
        }
    }

    // ====================================================================== TITLE

    public class TitleScreen : MonoBehaviour
    {
        public RectTransform root;

        public void Show(Transform canvas, Action onStart)
        {
            root = UIKit.Node("Title", canvas).Fill();
            var g = root.gameObject.AddComponent<CanvasGroup>();
            var shade = UIKit.Panel(root, "Shade", Palette.A(Palette.Black, 0.9f), UIKit.HGradientSprite);
            shade.type = Image.Type.Simple;
            shade.rectTransform.Place(new Vector2(0, 0), new Vector2(0.7f, 1), Vector2.zero, Vector2.zero);
            var bottom = UIKit.Panel(root, "Bottom", Palette.A(Palette.Black, 0.6f), UIKit.GradientSprite);
            bottom.type = Image.Type.Simple;
            bottom.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0.35f), Vector2.zero, Vector2.zero);

            var kicker = UIKit.Text(root, "A SERIOUS GAME ABOUT ONE NIGHT ON A HOSPITAL WARD", 16, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kicker.characterSpacing = 8;
            kicker.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(120, 330), new Vector2(900, 30));

            var title = UIKit.Text(root, "Nurse<color=" + UIKit.Hex(Palette.Accent) + ">Shift</color>", 150, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.characterSpacing = -2;
            title.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 230), new Vector2(1000, 170));

            var tag = UIKit.Text(root, "One night. Six patients. Every choice stays with you.", 30, Palette.Text, TextAlignmentOptions.TopLeft);
            tag.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(120, 112), new Vector2(900, 44));

            var body = UIKit.Text(root,
                "It is 23:00 on Ward 4B. You are the nurse in charge until the day team arrives at 07:00.\n\n" +
                "<color=" + UIKit.Hex(Palette.Cyan) + ">Read the signs.</color>  Numbers age. A patient can look calm and be dying. Take observations to see the truth.\n" +
                "<color=" + UIKit.Hex(Palette.Warn) + ">Use your team.</color>  Assign colleagues to patients. They get tired. Tired people make mistakes.\n" +
                "<color=" + UIKit.Hex(Palette.High) + ">Escalate.</color>  One doctor covers the whole hospital. Call when the early warning score says so.\n" +
                "<color=" + UIKit.Hex(Palette.Critical) + ">Decide.</color>  Colleagues, families and managers will need answers. There is no perfect one.",
                19, Palette.A(Palette.Text, 0.85f));
            body.lineSpacing = 12;
            body.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(120, -88), new Vector2(820, 300));

            var b = UIKit.Btn(root, "Begin the night shift", Palette.Accent, Palette.Panel, 24, () => onStart?.Invoke(), out _);
            ((RectTransform)b.transform).At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(120, -300), new Vector2(380, 72));

            var foot = UIKit.Text(root, "Early warning scores follow NEWS2 (Royal College of Physicians). Patients and events are fictional.", 13, Palette.TextDim, TextAlignmentOptions.BottomLeft);
            foot.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(120, 24), new Vector2(-40, 60));

            StartCoroutine(UIKit.Fade(g, 0, 1, 1.4f, 0.2f));
            StartCoroutine(UIKit.Slide(title.rectTransform, new Vector2(110, 200), new Vector2(110, 230), 1.4f, 0.3f));
            StartCoroutine(UIKit.Pop(b.transform, 0.6f, 1.2f, 0.85f));
        }

        public void Hide()
        {
            if (!root) return;
            var g = root.GetComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            StartCoroutine(UIKit.Fade(g, 1, 0, 0.7f));
            Destroy(root.gameObject, 0.8f);
        }
    }

    // ====================================================================== MORNING REPORT

    public class ReportScreen : MonoBehaviour
    {
        public void Show(ShiftSim sim, Transform canvas, Action restart, Action quit)
        {
            var root = UIKit.Node("Report", canvas).Fill();
            var g = root.gameObject.AddComponent<CanvasGroup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.78f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Accent, 0.4f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 1000));

            // scroll view
            var viewport = UIKit.Node("Viewport", card.transform).Fill(4);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0.002f);
            var content = UIKit.Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 44, 44);
            vl.spacing = 14; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.scrollSensitivity = 40f; scroll.movementType = ScrollRect.MovementType.Clamped;

            // ---------------- scores
            var unexpectedDeaths = sim.patients.Where(p => p.dead && p.condition != Condition.Palliative).ToList();
            var outcomes = sim.patients.ToDictionary(p => p, p => sim.OutcomeOf(p));
            float safety = 5f;
            foreach (var kv in outcomes)
            {
                switch (kv.Value)
                {
                    case ShiftSim.Outcome.Died: safety -= 2f; break;
                    case ShiftSim.Outcome.ICU: safety -= 1f; break;
                    case ShiftSim.Outcome.Fell: safety -= 1f; break;
                    case ShiftSim.Outcome.Unstable: safety -= 0.75f; break;
                    case ShiftSim.Outcome.DistressedDeath: safety -= 1f; break;
                }
            }
            int bells = sim.flags.Count(f => f.StartsWith("bellIgnored"));
            safety -= bells * 0.25f;
            safety = Mathf.Clamp(Mathf.Round(safety * 2f) / 2f, 0, 5);
            var team = sim.staff.Where(s => s.role != Role.Charge && s.role != Role.Float).ToList();
            float teamScore = Mathf.Clamp(team.Average(s => s.morale * 4f + (1f - s.fatigue) * 1.5f) - sim.nearMisses * 0.5f - (sim.flags.Contains("pushedStaff") ? 0.5f : 0), 0, 5);
            teamScore = Mathf.Round(teamScore * 2f) / 2f;
            float integ = Mathf.Round(sim.integrity / 20f * 2f) / 2f;

            string verdict, verdictSub;
            Color vc;
            bool hidden = sim.flags.Contains("coverUp") && !sim.flags.Contains("cameClean");
            var bakker = sim.P("Bakker");
            if (hidden && bakker != null && (bakker.dead || bakker.icu))
            { verdict = "Under investigation"; verdictSub = "A patient was harmed, and the truth was hidden. The review starts on Monday."; vc = Palette.Critical; }
            else if (hidden)
            { verdict = "A secret you keep"; verdictSub = "Everyone made it to morning. You know what happened at 02:30."; vc = Palette.High; }
            else if (unexpectedDeaths.Count > 0)
            { verdict = "A night that stays with you"; verdictSub = unexpectedDeaths.Count == 1 ? $"{unexpectedDeaths[0].name} did not survive the night." : $"{unexpectedDeaths.Count} patients did not survive the night."; vc = Palette.Critical; }
            else if (safety >= 4 && teamScore >= 3 && integ >= 4)
            { verdict = "Safe hands"; verdictSub = "Everyone was seen, heard and kept safe. This is what good nursing looks like at 03:00."; vc = Palette.Good; }
            else if (safety >= 3)
            { verdict = "You got them through"; verdictSub = "Not perfect. Nights never are. But you held the ward."; vc = Palette.Warn; }
            else
            { verdict = "Barely holding on"; verdictSub = "Too many things slipped through. The day team has a lot to catch up on."; vc = Palette.High; }

            Txt(content, "07:00  -  MORNING REPORT", 15, Palette.Accent, FontStyles.Bold, 6);
            Txt(content, verdict, 64, vc, FontStyles.Bold);
            Txt(content, verdictSub, 22, Palette.Text, FontStyles.Italic);
            Space(content, 6);

            var scoreRow = UIKit.Node("Scores", content);
            scoreRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
            var hl = scoreRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 16; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            ScoreTile(scoreRow, "Patient safety", safety, Palette.Cyan);
            ScoreTile(scoreRow, "Your team", teamScore, Palette.Good);
            ScoreTile(scoreRow, "Integrity", integ, Palette.Accent);

            Space(content, 10);
            Txt(content, "YOUR PATIENTS", 14, Palette.TextDim, FontStyles.Bold, 6);
            foreach (var p in sim.patients) PatientRow(content, sim, p, outcomes[p]);

            var after = Aftermath(sim);
            if (after.Count > 0)
            {
                Space(content, 10);
                Txt(content, "WHAT HAPPENED NEXT", 14, Palette.TextDim, FontStyles.Bold, 6);
                foreach (var a in after) Txt(content, "-  " + a, 18, Palette.A(Palette.Text, 0.9f), FontStyles.Normal);
            }

            Space(content, 10);
            Txt(content, "YOUR NIGHT, DECISION BY DECISION", 14, Palette.TextDim, FontStyles.Bold, 6);
            foreach (var e in sim.log) Txt(content, e.text, 16, Color.Lerp(e.color, Palette.Text, 0.35f), FontStyles.Normal);

            Space(content, 16);
            var btnRow = UIKit.Node("Buttons", content);
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 66;
            var bh = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 16; bh.childControlWidth = true; bh.childForceExpandWidth = true; bh.childControlHeight = true;
            UIKit.Btn(btnRow, "Live this night again", Palette.Accent, Palette.Panel, 22, () => restart?.Invoke(), out _);
            UIKit.Btn(btnRow, "Quit", Palette.PanelRaised, Palette.Text, 22, () => quit?.Invoke(), out _);

            StartCoroutine(UIKit.Fade(g, 0, 1, 1.2f));
            StartCoroutine(UIKit.Pop(outer, 0.6f, 0.2f, 0.94f));
        }

        static void Space(Transform parent, float h)
        {
            var s = UIKit.Node("Space", parent);
            s.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
        }

        static TextMeshProUGUI Txt(Transform parent, string s, float size, Color c, FontStyles style, float spacing = 0)
        {
            var t = UIKit.Text(parent, s, size, c, TextAlignmentOptions.TopLeft, style);
            t.characterSpacing = spacing;
            return t;
        }

        static void ScoreTile(Transform parent, string label, float score, Color c)
        {
            var tile = UIKit.Panel(parent, label, Palette.A(c, 0.1f));
            var l = UIKit.Text(tile.transform, label.ToUpper(), 14, c, TextAlignmentOptions.Top, FontStyles.Bold);
            l.characterSpacing = 5;
            l.rectTransform.Fill(16);
            var row = UIKit.Node("Dots", tile.transform).At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(5 * 40, 32));
            for (int i = 0; i < 5; i++)
            {
                float fillAmount = Mathf.Clamp01(score - i);
                var back = UIKit.Panel(row, "Dot", Palette.A(Palette.PanelLine, 1f), UIKit.Circle);
                back.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 40 + 4, 0), new Vector2(28, 28));
                if (fillAmount > 0)
                {
                    var f = UIKit.Panel(back.transform, "Fill", c, UIKit.Circle);
                    f.rectTransform.Fill(fillAmount >= 1 ? 0 : 7);
                }
            }
        }

        static void PatientRow(Transform parent, ShiftSim sim, Patient p, ShiftSim.Outcome o)
        {
            string label;
            Color c;
            switch (o)
            {
                case ShiftSim.Outcome.Recovering: label = p.condition == Condition.Palliative ? "Still with us, comfortable" : "Recovering"; c = Palette.Good; break;
                case ShiftSim.Outcome.Improving: label = "Improving"; c = Palette.Good; break;
                case ShiftSim.Outcome.Unstable: label = p.condition == Condition.Palliative ? "Still with us, distressed" : "Unstable at handover"; c = Palette.Warn; break;
                case ShiftSim.Outcome.ICU: label = "Intensive care"; c = Palette.High; break;
                case ShiftSim.Outcome.Died: label = "Died"; c = Palette.Critical; break;
                case ShiftSim.Outcome.PeacefulDeath: label = "Died peacefully"; c = Palette.Calm; break;
                case ShiftSim.Outcome.DistressedDeath: label = "Died - not the death he wanted"; c = Palette.High; break;
                case ShiftSim.Outcome.Fell: label = "Fell - surgery again"; c = Palette.Critical; break;
                default: label = o.ToString(); c = Palette.Text; break;
            }
            var row = UIKit.Panel(parent, p.name, Palette.A(Palette.PanelRaised, 0.9f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 92;
            var stripe = UIKit.Panel(row.transform, "Stripe", c, UIKit.RoundedSmall);
            stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(10, 14), new Vector2(15, -14));
            var n = UIKit.Text(row.transform, $"<b>{p.name}</b>  <color={UIKit.Hex(Palette.TextDim)}>{p.age}, {p.diagnosis}</color>", 19, Palette.Text);
            n.rectTransform.Place(new Vector2(0, 1), new Vector2(0.72f, 1), new Vector2(32, -40), new Vector2(0, -12));
            var oc = UIKit.Text(row.transform, label.ToUpper(), 14, c, TextAlignmentOptions.TopRight, FontStyles.Bold);
            oc.characterSpacing = 3;
            oc.rectTransform.Place(new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(0, -40), new Vector2(-22, -14));
            var ep = UIKit.Text(row.transform, Epilogue(sim, p, o), 15, Palette.A(Palette.Text, 0.78f), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            ep.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(32, 8), new Vector2(-22, -44));
        }

        static string Epilogue(ShiftSim sim, Patient p, ShiftSim.Outcome o)
        {
            switch (p.condition)
            {
                case Condition.Sepsis:
                    if (o == ShiftSim.Outcome.Recovering || o == ShiftSim.Outcome.Improving) return "Her sepsis was caught in time. She went home six days later and sent the ward a box of chocolates.";
                    if (o == ShiftSim.Outcome.ICU) return "Septic shock. Four days on a ventilator. She survived, but she will never be quite the same.";
                    if (o == ShiftSim.Outcome.Died) return "Sepsis. Her daughter had said 'Mum is not herself'. Nobody acted on it in time.";
                    return "Still feverish and fast-breathing at handover. The day team started the sepsis bundle at 07:30.";
                case Condition.GIBleed:
                    if (o == ShiftSim.Outcome.Died) return "He bled. A blood thinner that should never have been given, and signs that were seen too late.";
                    if (o == ShiftSim.Outcome.ICU) return "A major bleed overnight. Emergency endoscopy, eight units of blood. He lived.";
                    return sim.flags.Contains("errorReported") ? "The reversal plan worked. His endoscopy went ahead the next day." : "Endoscopy found a small ulcer. He went home on day four.";
                case Condition.HipDelirium:
                    if (o == ShiftSim.Outcome.Fell) return "Her new hip dislocated in the fall. A second operation at 86. She never went back to her own home.";
                    if (sim.flags.Contains("vosSedated")) return "She slept through the night, then was drowsy for two days. She does not remember the ward at all.";
                    return "By morning she knew where she was. She asked Joost about his chickens.";
                case Condition.COPD:
                    if (o == ShiftSim.Outcome.Died) return "Too much oxygen. His CO2 rose until he stopped breathing. It happens more often than anyone likes to admit.";
                    if (o == ShiftSim.Outcome.ICU) return "His CO2 levels climbed overnight. He needed a mask ventilator in intensive care for three days.";
                    return "With the right oxygen he settled. He was back to complaining about the hospital coffee by breakfast.";
                case Condition.HeartFailure:
                    if (o == ShiftSim.Outcome.Died) return "Her lungs filled with fluid. A missed water tablet, a long night, and nobody looking.";
                    if (o == ShiftSim.Outcome.ICU) return "Flash pulmonary oedema. She needed a breathing mask in intensive care.";
                    if (o == ShiftSim.Outcome.Unstable) return "She spent the night upright and gasping. The day team gave her diuretics at 08:00.";
                    return "Two litres of fluid off overnight. She slept lying down for the first time in a week.";
                case Condition.Palliative:
                    if (o == ShiftSim.Outcome.PeacefulDeath) return p.familyPresent ? "He died with his daughter holding his hand, in a quiet bay, without pain." : "He died without pain, in a quiet bay, with a nurse beside him.";
                    if (o == ShiftSim.Outcome.DistressedDeath) return p.cprDone ? "His last minutes were chest compressions he had explicitly refused." : (p.diedAlone ? "He died alone, while the ward was busy." : "His last hours were restless and uncomfortable.");
                    return p.comfort > 50 ? "Still with us at handover. Comfortable, and not alone." : "Still with us at handover, but restless and in pain.";
                case Condition.ChestPain:
                    if (o == ShiftSim.Outcome.Died) return "It was a heart attack. In a corridor bay, between rounds.";
                    if (o == ShiftSim.Outcome.ICU) return "A heart attack on the ward. The cath lab opened his artery at 06:00.";
                    return p.treated ? "His repeat ECG caught a heart attack early. A stent the next morning." : "Troponin came back raised at 08:00. Cardiology took him straight to the cath lab.";
            }
            return "";
        }

        static List<string> Aftermath(ShiftSim sim)
        {
            var l = new List<string>();
            var f = sim.flags;
            if (f.Contains("annaPromise")) l.Add("Anna filed a formal complaint: \"They promised me.\"");
            if (f.Contains("annaHonest")) l.Add("Three weeks later a card arrived from Anna, addressed to 'the night nurse who told me the truth'.");
            if (f.Contains("annaDeferred")) l.Add("Anna told the day team nobody had explained anything to her all night.");
            if (f.Contains("samHome")) l.Add("Sam's daughter recovered. He brought the whole team cake.");
            if (f.Contains("samStayed")) l.Add("Sam handed in his notice in January.");
            if (f.Contains("agency")) l.Add("The agency invoice was queried by finance. Your manager backed you.");
            if (f.Contains("refusedNowak")) l.Add("Mr. Nowak waited nine hours on an ED trolley. His heart attack was found there at 06:00.");
            if (f.Contains("tookNowak") && sim.P("Nowak") != null && sim.P("Nowak").Active) l.Add("Mr. Nowak said the corridor bay was 'better than a trolley'.");
            if (f.Contains("errorReported")) l.Add("The incident review praised Lina's honesty. The drug chart system was changed so a 'hold' can't be missed again.");
            if (f.Contains("cameClean")) l.Add("You were suspended for two weeks pending review, then reinstated. Lina still talks to you.");
            if (f.Contains("coverUp") && !f.Contains("cameClean")) l.Add("Lina never spoke about that night. She left nursing a year later.");
            if (f.Contains("fullHandover")) l.Add("Priya was late for her son. She told him a colleague had taken good care of her patients.");
            if (f.Contains("challengedDoctor")) l.Add("Dr. Kemal thanked you at the morning meeting for stopping his oxygen order.");
            if (f.Contains("pushedStaff")) l.Add("The staff survey that month had one comment: 'Nobody asks how we are.'");
            if (sim.nearMisses > 0) l.Add($"{sim.nearMisses} near miss{(sim.nearMisses > 1 ? "es" : "")} by exhausted staff were caught at the bedside.");
            return l;
        }
    }
}
