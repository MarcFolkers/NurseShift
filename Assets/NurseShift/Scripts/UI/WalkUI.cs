using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NurseShift
{
    // ====================================================================== ACTION MENU

    /// <summary>Context panel for a bed, the phone, the station PC... Time stands still while it is open.</summary>
    public class ActionMenu : MonoBehaviour
    {
        public class Item
        {
            public string label, hint;
            public bool enabled = true;
            public Action act;
            public bool keepOpen;
        }

        RectTransform root;
        AudioFx audioFx;
        List<(Item item, Button b)> buttons = new List<(Item, Button)>();
        Action closed;
        public bool Open => root != null;

        public void Init(AudioFx a) { audioFx = a; }

        public void Show(Transform canvas, string kicker, string title, string body, List<Item> items, Color tint, Action onClosed = null)
        {
            if (root) Destroy(root.gameObject);
            closed = onClosed;
            buttons.Clear();
            root = UIKit.Node("Action menu", canvas).Fill();
            var g = root.gameObject.AddComponent<CanvasGroup>();
            var dim = UIKit.Panel(root, "Dim", Palette.A(Palette.Black, 0.55f), UIKit.HGradientSprite);
            dim.type = Image.Type.Simple;
            dim.rectTransform.Place(new Vector2(0.35f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            dim.rectTransform.localScale = new Vector3(-1, 1, 1);

            const float W = 700f;
            float inner = W - 80f;
            var bodyMeasure = UIKit.Text(root, body ?? "", 22, Palette.Text);
            float bodyH = string.IsNullOrEmpty(body) ? 0 : bodyMeasure.GetPreferredValues(body, inner, 0).y + 10f;
            Destroy(bodyMeasure.gameObject);
            float itemsH = items.Count * 86f;
            float H = Mathf.Min(1000f, 150f + bodyH + itemsH + 30f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.96f), Palette.A(tint, 0.5f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(W, H));
            var t = card.transform;

            var band = UIKit.Panel(t, "Band", Palette.A(tint, 0.16f));
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -48), Vector2.zero);
            var k = UIKit.Text(band.transform, kicker.ToUpper(), 16, tint, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            k.rectTransform.Fill(); k.rectTransform.offsetMin = new Vector2(36, 0);
            var esc = UIKit.Text(band.transform, L.T("ESC  close"), 15, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            esc.rectTransform.Fill(); esc.rectTransform.offsetMax = new Vector2(-26, 0);

            var tt = UIKit.Text(t, title, 34, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            tt.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -118), new Vector2(-40, -62));
            float y = -128f;
            if (bodyH > 0)
            {
                var bt = UIKit.Text(t, body, 22, Palette.A(Palette.Text, 0.88f));
                bt.lineSpacing = 6;
                bt.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, y - bodyH), new Vector2(-40, y));
                y -= bodyH + 8f;
            }
            int i = 0;
            foreach (var it in items)
            {
                var item = it;
                int n = i + 1;
                var b = UIKit.Btn(t, "", item.enabled ? Palette.PanelRaised : Palette.A(Palette.PanelRaised, 0.5f), Palette.Text, 22, () => Pick(item), out var label);
                ((RectTransform)b.transform).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 76), new Vector2(-30, y));
                b.interactable = item.enabled;
                var key = UIKit.Panel(b.transform, "Key", item.enabled ? tint : Palette.Stale, UIKit.Circle);
                key.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(36, 36));
                var kt = UIKit.Text(key.transform, n.ToString(), 18, Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
                kt.rectTransform.Fill();
                label.text = item.label;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.color = item.enabled ? Palette.Text : Palette.TextDim;
                label.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(72, 10), new Vector2(-18, -10));
                if (!string.IsNullOrEmpty(item.hint))
                {
                    var h = UIKit.Text(b.transform, item.hint, 17, Palette.TextDim, TextAlignmentOptions.BottomLeft);
                    h.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(72, 10), new Vector2(-18, -10));
                }
                buttons.Add((item, b));
                StartCoroutine(UIKit.Pop(b.transform, 0.3f, 0.05f + i * 0.04f, 0.94f));
                y -= 86f;
                i++;
            }
            StartCoroutine(UIKit.Fade(g, 0, 1, 0.2f));
            StartCoroutine(UIKit.Slide(outer, new Vector2(20, 0), new Vector2(-60, 0), 0.3f));
            audioFx?.Play("open");
        }

        void Pick(Item item)
        {
            if (!item.enabled) { audioFx?.Play("deny"); return; }
            audioFx?.Play("choose");
            if (!item.keepOpen) Close();
            item.act?.Invoke();
        }

        public static int closedFrame;

        public void Close()
        {
            if (!root) return;
            closedFrame = Time.frameCount;
            Destroy(root.gameObject);
            root = null;
            var c = closed; closed = null;
            c?.Invoke();
        }

        void Update()
        {
            if (!Open) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame && buttons.Count == 0) { audioFx?.Play("click"); Close(); return; }
            for (int i = 0; i < buttons.Count && i < 9; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame) { Pick(buttons[i].item); return; }
        }
    }

    // ====================================================================== WALK HUD

    /// <summary>Minimal HUD while walking: clock, what needs you, the E prompt, a progress bar for your own task.</summary>
    public class WalkHud : MonoBehaviour
    {
        ShiftSim sim;
        public RectTransform root;
        public CanvasGroup group;
        TextMeshProUGUI clock, until, state, objectives, prompt, hints, taskLabel;
        RectTransform promptBox, taskBox;
        Image taskFill;
        public string stateText = "";

        public void Init(ShiftSim s, Transform canvas)
        {
            sim = s;
            root = UIKit.Node("Walk HUD", canvas).Fill();
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var top = UIKit.Card(root, "Clock", Palette.A(Palette.Panel, 0.82f), Palette.A(Palette.PanelLine, 0.9f));
            ((RectTransform)top.transform.parent.parent).At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(360, 120));
            clock = UIKit.Text(top.transform, "23:00", 44, Palette.Text, TextAlignmentOptions.Top, FontStyles.Bold);
            clock.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -2));
            until = UIKit.Text(top.transform, "", 16, Palette.TextDim, TextAlignmentOptions.Bottom);
            until.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, 26), new Vector2(0, 0));
            state = UIKit.Text(top.transform, "", 14, Palette.Accent, TextAlignmentOptions.Bottom, FontStyles.Bold);
            state.characterSpacing = 3;
            state.textWrappingMode = TextWrappingModes.NoWrap;   // one line under the clock; shrinks to fit
            state.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(10, 8), new Vector2(-10, 0));

            var obj = UIKit.Panel(root, "Objectives", Palette.A(Palette.Panel, 0.72f));
            obj.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(520, 300));
            objectives = UIKit.Text(obj.transform, "", 20, Palette.Text);
            objectives.lineSpacing = 6;
            objectives.rectTransform.Fill(18);

            var pr = UIKit.Card(root, "Prompt", Palette.A(Palette.Panel, 0.9f), Palette.A(Palette.Accent, 0.6f));
            promptBox = (RectTransform)pr.transform.parent.parent;
            promptBox.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(760, 84));
            prompt = UIKit.Text(pr.transform, "", 24, Palette.Text, TextAlignmentOptions.Center);
            prompt.rectTransform.Fill(6);

            var tk = UIKit.Card(root, "Task", Palette.A(Palette.Panel, 0.92f), Palette.A(Palette.Cyan, 0.6f));
            taskBox = (RectTransform)tk.transform.parent.parent;
            taskBox.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -220), new Vector2(700, 120));
            taskLabel = UIKit.Text(tk.transform, "", 24, Palette.Text, TextAlignmentOptions.Top, FontStyles.Bold);
            taskLabel.rectTransform.Fill(14);
            var bar = UIKit.Bar(tk.transform, Palette.A(Palette.PanelLine, 0.9f), Palette.Cyan, out taskFill);
            bar.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 18), new Vector2(-30, 28));

            hints = UIKit.Text(root, L.T("<b>WASD</b> walk   <b>Mouse</b> look   <b>Shift</b> brisk   <b>E</b> use   <b>Tab</b> ward board   <b>V</b> camera   <b>Esc</b> pause"), 17, Palette.A(Palette.TextDim, 0.9f), TextAlignmentOptions.BottomLeft);
            hints.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(26, 16), new Vector2(-26, 50));
        }

        public void SetPrompt(string text)
        {
            promptBox.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (!string.IsNullOrEmpty(text)) prompt.text = text;
        }

        public void SetTask(string label, float progress)
        {
            taskBox.gameObject.SetActive(label != null);
            if (label == null) return;
            taskLabel.text = label;
            UIKit.SetBar(taskFill, progress);
        }

        void Update()
        {
            if (sim == null) return;
            clock.text = sim.Now;
            float left = ShiftSim.ShiftLength - sim.minute;
            until.text = L.F("{0}h {1:00}m until {2}", Mathf.FloorToInt(left / 60), Mathf.FloorToInt(left % 60), ShiftSim.NextTeam);
            state.text = stateText;

            var lines = new List<string>();
            foreach (var p in sim.patients.Where(p => p.Active))
            {
                string bed = L.F("Bed {0} {1}", p.bedIndex + 1, p.name);
                if (p.inArrest) lines.Add("<color=" + UIKit.Hex(Palette.Critical) + "><b>" + L.T("CARDIAC ARREST") + "</b>  " + bed + "</color>");
                else if (p.fell && !p.planPrescribed && p.condition == Condition.HipDelirium) lines.Add("<color=" + UIKit.Hex(Palette.Critical) + ">" + L.F("Fallen  {0}", bed) + "</color>");
                else if (p.callBell) lines.Add("<color=" + UIKit.Hex(Palette.Accent) + ">" + L.T("Call bell") + "</color>  " + bed + "  <color=" + UIKit.Hex(Palette.TextDim) + ">" + L.F("{0} min", Mathf.RoundToInt(sim.minute - p.callBellSince)) + "</color>");
                if (p.planPrescribed && !p.treated && !p.dead) lines.Add("<color=" + UIKit.Hex(Palette.High) + ">" + L.T("Give treatment") + "</color>  " + bed);
            }
            foreach (var p in sim.patients.Where(p => p.Active && p.doctorRequested && !p.planPrescribed && p.doctorArrivesAt < 9000f))
                lines.Add("<color=" + UIKit.Hex(Palette.Cyan) + ">" + L.F("Doctor due {0}", ShiftSim.Clock(p.doctorArrivesAt)) + "</color>  " + p.name);
            var stale = sim.patients.Where(p => p.Active && p.ObsStale(sim.minute)).ToList();
            if (stale.Count > 0) lines.Add("<color=" + UIKit.Hex(Palette.TextDim) + ">" + L.F("Obs out of date: {0}", string.Join(", ", stale.Select(p => p.bedIndex + 1))) + "</color>");
            if (lines.Count == 0) lines.Add("<color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("The ward is quiet. For now.") + "</color>");
            objectives.text = string.Join("\n", lines.Take(8));
            var box = (RectTransform)objectives.transform.parent;
            box.sizeDelta = new Vector2(520, objectives.preferredHeight + 36);
        }
    }

    // ====================================================================== PAUSE MENU

    public class PauseMenu : MonoBehaviour
    {
        RectTransform root;
        public bool Open => root != null;

        public void Show(Transform canvas, Action resume, Action restart, Action quit)
        {
            root = UIKit.Node("Pause", canvas).Fill();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.78f);
            var title = UIKit.Text(root, L.T("Paused"), 72, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(140, 365), new Vector2(700, 100));
            var help = UIKit.Text(root,
                "<b>" + (ShiftSim.StartHour == 7 ? L.T("How the shift works") : L.T("How the night works")) + "</b>\n" +
                L.T("Walk the ward. You <i>see</i> your patients (breathing, restlessness, call-bell lights), but you only <i>know</i> their numbers when someone takes observations.") + "\n\n" +
                L.T("Do things yourself at the bedside (E), or delegate from the ward board (Tab). Colleagues get tired, and tired people make mistakes.") + "\n\n" +
                L.T("Time runs at one minute every three seconds. It stops while you read, and runs fast while you work.") + "\n\n" +
                L.T("<b>NEWS2</b>  5-6: urgent review.  7+: emergency response.") + "\n" + L.T("<b>DNACPR</b>  Do not attempt CPR.  <b>SBAR</b>  Situation, Background, Assessment, Recommendation."),
                21, Palette.A(Palette.Text, 0.85f));
            help.lineSpacing = 6;
            help.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(140, 40), new Vector2(820, 520));
            string[] labels = { L.T("Resume"), L.T("Restart the shift"), L.T("Quit") };
            Action[] acts = { () => { Close(); resume?.Invoke(); }, restart, quit };
            for (int i = 0; i < 3; i++)
            {
                var b = UIKit.Btn(root, labels[i], i == 0 ? Palette.Accent : Palette.PanelRaised, i == 0 ? Palette.Panel : Palette.Text, 24, acts[i], out _);
                ((RectTransform)b.transform).At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-180, 270 - i * 90), new Vector2(380, 70));
            }
            SettingsCard.Build(root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-160, -150), null);
        }

        public void Close()
        {
            if (root) Destroy(root.gameObject);
            root = null;
        }
    }
}
