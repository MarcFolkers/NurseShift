using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>The in-game HUD: top bar, patient list, patient chart, team bar and toasts.</summary>
    public class GameUI : MonoBehaviour
    {
        [System.NonSerialized] public ShiftSim sim;
        public WardView ward;
        public AudioFx audioFx;
        public CameraRig rig;
        public Canvas canvas;
        public RectTransform root;

        [System.NonSerialized] public Patient selectedPatient;
        [System.NonSerialized] public Staff selectedStaff;

        // top bar
        TextMeshProUGUI clockText, shiftText, doctorText;
        Image shiftFill;

        // patient list
        RectTransform listContent;
        readonly Dictionary<Patient, PatientCard> cards = new Dictionary<Patient, PatientCard>();

        // detail
        RectTransform detail;
        TextMeshProUGUI dBed, dName, dSub, dSummary, dNote, dObsTitle, dNews, dGuidance, dStatus, dAssign;
        Image dNewsBg, dNoteBg;
        readonly List<(TextMeshProUGUI label, TextMeshProUGUI value, Image bg)> vitalTiles = new List<(TextMeshProUGUI, TextMeshProUGUI, Image)>();
        readonly Dictionary<TaskKind, (UnityEngine.UI.Button b, TextMeshProUGUI t, TextMeshProUGUI sub)> actionButtons = new Dictionary<TaskKind, (UnityEngine.UI.Button, TextMeshProUGUI, TextMeshProUGUI)>();
        CanvasGroup detailGroup;

        // staff
        RectTransform staffRow;
        readonly Dictionary<Staff, StaffCard> staffCards = new Dictionary<Staff, StaffCard>();

        // toasts
        RectTransform toastRoot;

        public CanvasGroup hudGroup;
        float refresh;

        class PatientCard
        {
            public RectTransform rt;
            public Image stripe, face, newsBg, border, comfortFill;
            public TextMeshProUGUI name, sub, news, obsAge, tag;
        }

        class StaffCard
        {
            public RectTransform rt;
            public Image border, fatigueFill, moraleDot, face;
            public TextMeshProUGUI name, role, task;
        }

        public void Init(ShiftSim s, WardView w, AudioFx a, CameraRig r, Canvas c)
        {
            sim = s; ward = w; audioFx = a; rig = r; canvas = c;
            root = UIKit.Node("HUD", canvas.transform).Fill();
            hudGroup = root.gameObject.AddComponent<CanvasGroup>();
            BuildTopBar();
            BuildPatientList();
            BuildDetail();
            BuildStaffRow();
            toastRoot = UIKit.Node("Toasts", canvas.transform).At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -116), new Vector2(620, 400));
            var vl = toastRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 8; vl.childAlignment = TextAnchor.UpperCenter; vl.childControlHeight = false; vl.childControlWidth = false; vl.childForceExpandHeight = false;

            foreach (var p in sim.patients) AddPatientCard(p);
            foreach (var st in sim.staff) AddStaffCard(st);
            sim.PatientAdded += AddPatientCard;
            sim.StaffAdded += AddStaffCard;
            sim.Toast += ShowToast;
            Select(sim.patients[0]);
            selectedStaff = sim.staff[1];
        }

        // ================================================================== TOP BAR

        void BuildTopBar()
        {
            var bar = UIKit.Card(root, "Top bar", Palette.A(Palette.Panel, 0.88f), Palette.A(Palette.PanelLine, 0.9f));
            ((RectTransform)bar.transform.parent.parent).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -100), new Vector2(-6, 2));

            var logo = UIKit.Text(bar.transform, "<b>NURSE</b><color=" + UIKit.Hex(Palette.Accent) + ">SHIFT</color>", 30, Palette.Text, TextAlignmentOptions.Left);
            logo.characterSpacing = 6;
            logo.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(26, 26), new Vector2(360, -6));
            subText = UIKit.Text(bar.transform, L.F("Ward 4B  |  {0}  |  You are the nurse in charge", ShiftSim.StartHour == 7 ? L.T("Day shift") : L.T("Night shift")), 15, Palette.TextDim, TextAlignmentOptions.Left);
            subText.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(28, 4), new Vector2(520, -44));

            clockText = UIKit.Text(bar.transform, "23:00", 44, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            clockText.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(240, 54));
            var sb = UIKit.Bar(bar.transform, Palette.A(Palette.PanelLine, 0.8f), Palette.Accent, out shiftFill);
            sb.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(300, 7));
            shiftText = UIKit.Text(bar.transform, L.T("8h left"), 13, Palette.TextDim, TextAlignmentOptions.Center);
            shiftText.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(300, 20));

            doctorText = UIKit.Text(bar.transform, "", 15, Palette.TextDim, TextAlignmentOptions.Right);
            doctorText.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-480, 10), new Vector2(-26, -10));
            doctorText.alignment = TextAlignmentOptions.MidlineRight;

            var back = UIKit.Btn(bar.transform, L.T("Back to the ward  (Tab)"), Palette.Accent, Palette.Panel, 17, () => onClose?.Invoke(), out _);
            ((RectTransform)back.transform).At(new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(170, 4), new Vector2(250, 48));
            var wait = UIKit.Btn(bar.transform, L.T("Wait 15 min"), Palette.PanelRaised, Palette.Text, 17, () => onWait?.Invoke(), out _);
            ((RectTransform)wait.transform).At(new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-170, 4), new Vector2(170, 48));
        }

        public System.Action onClose, onWait;
        public bool boardOpen;

        // ================================================================== PATIENT LIST

        void BuildPatientList()
        {
            var panel = UIKit.Card(root, "Patients", Palette.A(Palette.Panel, 0.82f), Palette.A(Palette.PanelLine, 0.8f));
            ((RectTransform)panel.transform.parent.parent).Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(6, 6), new Vector2(420, -92));
            var title = UIKit.Text(panel.transform, L.T("PATIENTS"), 15, Palette.TextDim, TextAlignmentOptions.Left, FontStyles.Bold);
            title.characterSpacing = 8;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -40), new Vector2(-18, -12));
            var hint = UIKit.Text(panel.transform, L.T("click a patient or a bed"), 12, Palette.A(Palette.TextDim, 0.7f), TextAlignmentOptions.Right);
            hint.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -38), new Vector2(-18, -14));

            listContent = UIKit.Node("List", panel.transform).Place(Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -46));
            var vl = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 7; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
        }

        void AddPatientCard(Patient p)
        {
            var c = new PatientCard();
            var border = UIKit.Panel(listContent, "Card " + p.name, Palette.A(Palette.PanelLine, 0.9f));
            c.border = border;
            c.rt = border.rectTransform;
            var le = border.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = sim.patients.Count > 6 ? 92 : 104;
            le.flexibleHeight = 0;
            c.face = UIKit.Panel(border.transform, "Face", Palette.PanelRaised);
            c.face.rectTransform.Fill(1.5f);
            c.face.raycastTarget = false;
            c.stripe = UIKit.Panel(border.transform, "Stripe", Palette.Stale, UIKit.RoundedSmall);
            c.stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(6, 12), new Vector2(11, -12));
            c.stripe.raycastTarget = false;

            var bed = UIKit.Panel(border.transform, "Bed", Palette.A(Palette.PanelLine, 1f), UIKit.Circle);
            bed.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(34, 34));
            bed.raycastTarget = false;
            var bn = UIKit.Text(bed.transform, (p.bedIndex + 1).ToString(), 17, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            bn.rectTransform.Fill();
            if (p.bedIndex >= 6) bn.text = L.T("C");

            c.name = UIKit.Text(border.transform, p.name, 20, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            c.name.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(66, -40), new Vector2(-96, -12));
            c.name.textWrappingMode = TextWrappingModes.NoWrap;
            c.sub = UIKit.Text(border.transform, p.age + "  |  " + p.diagnosis, 14, Palette.TextDim);
            c.sub.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(66, -62), new Vector2(-96, -38));
            c.sub.textWrappingMode = TextWrappingModes.NoWrap;
            c.sub.overflowMode = TextOverflowModes.Ellipsis;

            c.tag = UIKit.Text(border.transform, "", 13, Palette.Accent, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            c.tag.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(66, 10), new Vector2(-152, 32));
            c.tag.characterSpacing = 1;
            c.tag.textWrappingMode = TextWrappingModes.NoWrap;

            var cb = UIKit.Bar(border.transform, Palette.A(Palette.PanelLine, 0.8f), Palette.Good, out c.comfortFill);
            cb.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(22, 34), new Vector2(-260, 38));
            cb.raycastTarget = false;
            cb.gameObject.SetActive(false);

            c.newsBg = UIKit.Panel(border.transform, "News", Palette.Stale);
            c.newsBg.rectTransform.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 12), new Vector2(64, 48));
            c.newsBg.raycastTarget = false;
            c.news = UIKit.Text(c.newsBg.transform, "?", 28, Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
            c.news.rectTransform.Fill();
            c.obsAge = UIKit.Text(border.transform, "", 12, Palette.TextDim, TextAlignmentOptions.BottomRight);
            c.obsAge.rectTransform.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 8), new Vector2(140, 18));
            c.obsAge.textWrappingMode = TextWrappingModes.NoWrap;

            var click = border.gameObject.AddComponent<Clickable>();
            click.onClick = () => { Select(p); audioFx.Play("click"); };
            click.onHover = h => { var bv = ward.BedOf(p); if (bv) bv.SetHover(h); };
            border.gameObject.AddComponent<HoverPop>().amount = 1.015f;
            cards[p] = c;
            StartCoroutine(UIKit.Pop(border.transform, 0.4f, 0.05f * p.id, 0.9f));
        }

        public void Select(Patient p)
        {
            selectedPatient = p;
            foreach (var b in ward.beds) b.selected = b.patient == p;
            var bv = ward.BedOf(p);
            // (camera focus is handled by the player now)
            if (detail) StartCoroutine(UIKit.Pop(detail, 0.25f, 0, 0.97f));
            Refresh();
        }

        public void SelectStaff(Staff s)
        {
            selectedStaff = s;
            foreach (var kv in ward.nurses) kv.Value.selected = kv.Key == s;
            Refresh();
        }

        // ================================================================== DETAIL

        void BuildDetail()
        {
            var panel = UIKit.Card(root, "Patient chart", Palette.A(Palette.Panel, 0.86f), Palette.A(Palette.PanelLine, 0.8f));
            var outer = (RectTransform)panel.transform.parent.parent;
            outer.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-470, 176), new Vector2(-6, -92));
            detail = outer;
            detailGroup = outer.gameObject.AddComponent<CanvasGroup>();
            var t = panel.transform;

            dBed = UIKit.Text(t, L.F("BED {0}", 1), 13, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            dBed.characterSpacing = 6;
            dBed.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -36), new Vector2(-22, -14));
            dName = UIKit.Text(t, "", 30, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            dName.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -74), new Vector2(-22, -34));
            dSub = UIKit.Text(t, "", 16, Palette.TextDim);
            dSub.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -98), new Vector2(-22, -74));
            dSummary = UIKit.Text(t, "", 15, Palette.Text);
            dSummary.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -142), new Vector2(-22, -102));

            dNoteBg = UIKit.Panel(t, "Note", Palette.A(Palette.Accent, 0.12f));
            dNoteBg.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -214), new Vector2(-16, -146));
            dNote = UIKit.Text(dNoteBg.transform, "", 14, Palette.Accent);
            dNote.rectTransform.Fill(10);

            dObsTitle = UIKit.Text(t, "", 13, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            dObsTitle.characterSpacing = 4;
            dObsTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -246), new Vector2(-22, -224));

            // vitals grid: 4 + 3 tiles
            string[] labels = { "RESP", "SpO2", "O2", "BP", "PULSE", "ALERT", "TEMP" };
            for (int i = 0; i < labels.Length; i++)
            {
                int row = i / 4, col = i % 4;
                var tile = UIKit.Panel(t, "Vital " + labels[i], Palette.A(Palette.PanelLine, 0.55f));
                tile.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(18 + col * 102, -252 - row * 74), new Vector2(96, 66));
                var l = UIKit.Text(tile.transform, L.T(labels[i]), 11, Palette.TextDim, TextAlignmentOptions.Top, FontStyles.Bold);
                l.characterSpacing = 3;
                l.rectTransform.Fill(6);
                var v = UIKit.Text(tile.transform, "--", 22, Palette.Text, TextAlignmentOptions.Bottom, FontStyles.Bold);
                v.rectTransform.Fill(8);
                vitalTiles.Add((l, v, tile));
            }
            dNewsBg = UIKit.Panel(t, "NEWS", Palette.Stale);
            dNewsBg.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(18 + 3 * 102, -252 - 74), new Vector2(96, 66));
            dNews = UIKit.Text(dNewsBg.transform, "", 30, Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
            dNews.rectTransform.Fill(4);
            dGuidance = UIKit.Text(t, "", 14, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            dGuidance.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -432), new Vector2(-22, -400));

            dStatus = UIKit.Text(t, "", 14, Palette.Cyan);
            dStatus.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -500), new Vector2(-22, -436));

            // actions
            dAssign = UIKit.Text(t, "", 14, Palette.TextDim, TextAlignmentOptions.BottomLeft);
            dAssign.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(22, 186), new Vector2(-22, 210));

            var kinds = new[] { TaskKind.Observe, TaskKind.Comfort, TaskKind.Escalate, TaskKind.Treat };
            string[] names = { L.T("Take observations"), L.T("Comfort care"), L.T("Escalate to doctor"), L.T("Give treatment") };
            for (int i = 0; i < kinds.Length; i++)
            {
                var k = kinds[i];
                int row = i / 2, col = i % 2;
                var b = UIKit.Btn(t, names[i], NurseView.TaskColor(k), Palette.Panel, 17, () => DoAction(k), out var label);
                var brt = (RectTransform)b.transform;
                brt.Place(new Vector2(col * 0.5f, 0), new Vector2(col * 0.5f + 0.5f, 0), new Vector2(col == 0 ? 16 : 5, 96 - row * 80), new Vector2(col == 0 ? -5 : -16, 170 - row * 80));
                label.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(8, 30), new Vector2(-8, -4));
                var sub = UIKit.Text(b.transform, "", 12, Palette.A(Palette.Panel, 0.8f), TextAlignmentOptions.Center);
                sub.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(6, 3), new Vector2(-6, 32));
                sub.lineSpacing = -8;
                actionButtons[k] = (b, label, sub);
            }
        }

        void DoAction(TaskKind k)
        {
            if (selectedPatient == null) return;
            var s = selectedStaff;
            if (s == null || s.role == Role.Charge || !s.Available || !s.CanDo(k))
            {
                // pick the best free colleague automatically (you do your own tasks at the bedside)
                var auto = sim.staff.Where(x => x.role != Role.Charge && x.Available && x.CanDo(k)).OrderBy(x => x.fatigue).FirstOrDefault();
                if (auto == null) { sim.Say(L.T("Nobody is free. Do it yourself at the bedside, or wait."), Palette.TextDim); audioFx.Play("deny"); return; }
                s = auto;
            }
            if (sim.Assign(s, selectedPatient, k))
            {
                var next = sim.staff.FirstOrDefault(x => x.Available);
                if (next != null) SelectStaff(next);
            }
            Refresh();
        }

        // ================================================================== STAFF

        void BuildStaffRow()
        {
            staffRow = UIKit.Node("Team", root).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(432, 6), new Vector2(-478, 170));
            var hl = staffRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 4; hl.childAlignment = TextAnchor.LowerCenter; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
        }

        void AddStaffCard(Staff s)
        {
            var c = new StaffCard();
            var border = UIKit.Panel(staffRow, "Staff " + s.name, Palette.A(Palette.PanelLine, 0.9f));
            c.border = border;
            c.rt = border.rectTransform;
            var le = border.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 172; le.preferredHeight = 150; le.flexibleWidth = 0;
            c.face = UIKit.Panel(border.transform, "Face", Palette.A(Palette.Panel, 0.92f));
            c.face.rectTransform.Fill(2f);
            c.face.raycastTarget = false;

            var dot = UIKit.Panel(border.transform, "Scrub", s.scrub, UIKit.Circle);
            dot.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(30, 30));
            dot.raycastTarget = false;
            var ini = UIKit.Text(dot.transform, s.name.Substring(0, 1), 15, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            ini.rectTransform.Fill();
            c.name = UIKit.Text(border.transform, s.name, 18, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            c.name.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(52, -38), new Vector2(-10, -12));
            c.role = UIKit.Text(border.transform, s.roleLabel, 11, Palette.TextDim);
            c.role.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -78), new Vector2(-10, -48));
            c.task = UIKit.Text(border.transform, "", 13, Palette.Good, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            c.task.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -114), new Vector2(-10, -80));
            var fl = UIKit.Text(border.transform, L.T("fatigue"), 10, Palette.TextDim, TextAlignmentOptions.BottomLeft);
            fl.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 20), new Vector2(-10, 34));
            var fb = UIKit.Bar(border.transform, Palette.A(Palette.PanelLine, 0.9f), Palette.Warn, out c.fatigueFill);
            fb.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 12), new Vector2(-34, 17));
            fb.raycastTarget = false;
            c.moraleDot = UIKit.Panel(border.transform, "Morale", Palette.Good, UIKit.Circle);
            c.moraleDot.rectTransform.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 8), new Vector2(14, 14));
            c.moraleDot.raycastTarget = false;

            var click = border.gameObject.AddComponent<Clickable>();
            click.onClick = () => { SelectStaff(s); audioFx.Play("click"); };
            border.gameObject.AddComponent<HoverPop>().amount = 1.03f;
            staffCards[s] = c;
            border.gameObject.SetActive(s.present);
        }

        // ================================================================== TOASTS

        void ShowToast(string msg, Color c)
        {
            var img = UIKit.Panel(toastRoot, "Toast", Palette.A(Palette.Panel, 0.94f));
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(600, 46);
            img.raycastTarget = false;
            var stripe = UIKit.Panel(img.transform, "Stripe", c, UIKit.RoundedSmall);
            stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(8, 10), new Vector2(13, -10));
            var t = UIKit.Text(img.transform, msg, 16, Palette.Text, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(26, 0), new Vector2(-14, 0));
            t.enableAutoSizing = false;
            t.fontSize = 16;
            // long messages wrap onto a second line; the toast grows to fit
            float h = t.GetPreferredValues(msg, 600f - 40f, 0f).y;
            rt.sizeDelta = new Vector2(600, Mathf.Max(46f, h + 22f));
            var g = img.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(UIKit.Fade(g, 0, 1, 0.25f));
            StartCoroutine(UIKit.Pop(img.transform, 0.3f, 0, 0.85f));
            StartCoroutine(UIKit.Fade(g, 1, 0, 0.6f, 4.5f));
            Destroy(img.gameObject, 5.3f);
            while (toastRoot.childCount > 5) DestroyImmediate(toastRoot.GetChild(0).gameObject);
        }

        // ================================================================== UPDATE

        void Update()
        {
            HandleWorldInput();
            refresh -= Time.unscaledDeltaTime;
            if (refresh <= 0f) { refresh = 0.1f; Refresh(); }
        }

        void HandleWorldInput()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!boardOpen || mouse == null || rig == null || rig.cam == null || sim.modalOpen || !hudGroup.interactable) return;

            BedView hit = null;
            if (!UIKit.PointerOverUI())
            {
                var ray = rig.cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var info, 100f)) hit = info.collider.GetComponentInParent<BedView>();
            }
            foreach (var b in ward.beds) b.SetHover(b == hit);
            if (hit != null && mouse.leftButton.wasPressedThisFrame) { Select(hit.patient); audioFx.Play("click"); }
        }

        string Ago(float minutes)
        {
            if (minutes < 1) return L.T("just now");
            int m = Mathf.RoundToInt(minutes);
            return m < 60 ? L.F("{0}m ago", m) : L.F("{0}h{1:00} ago", m / 60, m % 60);
        }

        TextMeshProUGUI subText;

        public void Refresh()
        {
            if (sim == null) return;
            clockText.text = sim.Now;
            if (subText) subText.text = L.F("Ward 4B  |  {0}  |  You are the nurse in charge", ShiftSim.StartHour == 7 ? L.T("Day shift") : L.T("Night shift"));
            UIKit.SetBar(shiftFill, sim.minute / ShiftSim.ShiftLength);
            float left = ShiftSim.ShiftLength - sim.minute;
            shiftText.text = L.F("{0}h {1:00}m until {2}  -  time stands still while the board is open", Mathf.FloorToInt(left / 60), Mathf.FloorToInt(left % 60), ShiftSim.NextTeam);
            int waiting = sim.patients.Count(p => p.doctorRequested && !p.planPrescribed && p.Active);
            doctorText.text = L.T("Dr. Kemal (on call for 9 wards)") + "\n<color=" + UIKit.Hex(waiting > 0 ? Palette.Warn : Palette.Good) + ">" + (waiting > 0 ? L.F("{0} review(s) pending", waiting) : L.T("available by phone")) + "</color>";

            foreach (var kv in cards) RefreshCard(kv.Key, kv.Value);
            foreach (var kv in staffCards) RefreshStaff(kv.Key, kv.Value);
            RefreshDetail();
        }

        void RefreshCard(Patient p, PatientCard c)
        {
            bool stale = p.ObsStale(sim.minute);
            Color status = Palette.ForNews(p.observedNews, stale);
            c.stripe.color = p.Active ? status : Palette.Stale;
            c.newsBg.color = p.Active ? status : Palette.A(Palette.Stale, 0.4f);
            c.news.text = !p.Active ? "-" : (stale ? "?" : p.observedNews.ToString());
            c.obsAge.text = p.Active ? (p.hasObs ? L.F("obs {0}", Ago(p.ObsAge(sim.minute))) : L.T("no obs")) : "";
            c.border.color = p == selectedPatient ? Palette.Cyan : Palette.A(Palette.PanelLine, 0.9f);
            c.face.color = p == selectedPatient ? Color.Lerp(Palette.PanelRaised, Palette.Cyan, 0.08f) : Palette.PanelRaised;

            string tag;
            Color tc;
            if (p.dead) { tag = L.F("DIED {0}", ShiftSim.Clock(p.deathMinute)); tc = Palette.TextDim; }
            else if (p.icu) { tag = L.T("TRANSFERRED TO ICU"); tc = Palette.High; }
            else if (p.inArrest) { tag = L.T("EMERGENCY"); tc = Palette.Critical; }
            else if (p.callBell) { tag = L.F("CALL BELL  {0}m", Mathf.RoundToInt(sim.minute - p.callBellSince)); tc = Palette.Accent; }
            else if (p.fell) { tag = L.T("FELL - INJURED"); tc = Palette.Critical; }
            else if (p.doctorRequested && !p.planPrescribed) { tag = L.F("DOCTOR ~{0}", ShiftSim.Clock(p.doctorArrivesAt)); tc = Palette.Warn; }
            else if (p.planPrescribed && !p.treated) { tag = L.T("TREATMENT PRESCRIBED"); tc = Palette.High; }
            else if (p.treated) { tag = L.T("TREATED"); tc = Palette.Good; }
            else if (p.sitter) { tag = L.T("1:1 SITTER"); tc = Palette.CurtainAlt; }
            else { tag = ""; tc = Palette.TextDim; }
            var working = sim.staff.FirstOrDefault(s => s.task != null && s.task.patient == p);
            if (working != null && p.Active && !p.inArrest) { tag = $"{working.name.ToUpper()}: {ShiftSim.Verb(working.task.kind).ToUpper()}"; tc = NurseView.TaskColor(working.task.kind); }
            c.tag.text = tag;
            c.tag.color = tc;
            c.name.color = p.Active ? Palette.Text : Palette.TextDim;
        }

        void RefreshStaff(Staff s, StaffCard c)
        {
            if (c.rt.gameObject.activeSelf != s.present) c.rt.gameObject.SetActive(s.present);
            c.border.color = s == selectedStaff ? Palette.Accent : Palette.A(Palette.PanelLine, 0.9f);
            UIKit.SetBar(c.fatigueFill, s.fatigue);
            c.fatigueFill.color = s.fatigue > 0.75f ? Palette.Critical : (s.fatigue > 0.5f ? Palette.High : Palette.Warn);
            c.moraleDot.color = s.morale > 0.6f ? Palette.Good : (s.morale > 0.35f ? Palette.Warn : Palette.Critical);
            if (s.task != null)
            {
                int left = Mathf.CeilToInt(s.task.end - sim.minute);
                c.task.text = s.task.label + "\n<size=11><color=" + UIKit.Hex(Palette.TextDim) + ">" + L.F("{0} min left", left) + "</color></size>";
                c.task.color = NurseView.TaskColor(s.task.kind);
            }
            else
            {
                c.task.text = L.T("Available");
                c.task.color = Palette.Good;
            }
        }

        void RefreshDetail()
        {
            var p = selectedPatient;
            if (p == null) return;
            dBed.text = p.bedIndex < 6 ? L.F("BED {0}", p.bedIndex + 1) : L.T("CORRIDOR BAY");
            dName.text = p.name;
            dSub.text = L.F("{0} years  |  {1}", p.age, p.diagnosis) + (p.dnacpr ? "  |  <color=" + UIKit.Hex(Palette.Critical) + ">" + L.T("DNACPR") + "</color>" : "");
            dSummary.text = p.summary;
            if (p.notesKnown) { dNote.text = "<b>" + L.T("HANDOVER:") + "</b> " + p.handoverNote; dNote.color = Palette.Accent; dNoteBg.color = Palette.A(Palette.Accent, 0.12f); }
            else { dNote.text = "<b>" + L.T("HANDOVER:") + "</b> " + L.T("no details passed on for this patient."); dNote.color = Palette.TextDim; dNoteBg.color = Palette.A(Palette.PanelLine, 0.4f); }

            bool stale = p.ObsStale(sim.minute);
            dObsTitle.text = p.hasObs
                ? L.F("OBSERVATIONS  {0}  ({1})", ShiftSim.Clock(p.lastObsMin), Ago(p.ObsAge(sim.minute))) + (stale ? L.T("  -  OUT OF DATE") : "")
                : L.T("OBSERVATIONS  -  none");
            dObsTitle.color = stale ? Palette.High : Palette.TextDim;

            var v = p.observed;
            string[] vals =
            {
                Mathf.RoundToInt(v.rr).ToString(), Mathf.RoundToInt(v.spo2) + "%", v.onO2 ? "O2" : L.T("Air"),
                Mathf.RoundToInt(v.sbp).ToString(), Mathf.RoundToInt(v.hr).ToString(),
                v.avpu == Avpu.Alert ? "A" : (v.avpu == Avpu.Confused ? "C" : v.avpu.ToString().Substring(0, 1)),
                v.temp.ToString("0.0")
            };
            int[] scores =
            {
                News2.Rr(v.rr), News2.Spo2(v.spo2, v.onO2, p.scale2), News2.Air(v.onO2), News2.Sbp(v.sbp), News2.Hr(v.hr),
                News2.Conscious(v.avpu), News2.Temp(v.temp)
            };
            for (int i = 0; i < vitalTiles.Count; i++)
            {
                var (label, value, bg) = vitalTiles[i];
                value.text = p.hasObs ? vals[i] : "--";
                var sc = Palette.ForSubScore(scores[i]);
                value.color = stale ? Palette.Stale : sc;
                bg.color = scores[i] > 0 && !stale ? Palette.A(sc, 0.16f) : Palette.A(Palette.PanelLine, 0.55f);
            }
            dNewsBg.color = Palette.ForNews(p.observedNews, stale);
            dNews.text = (stale ? "?" : p.observedNews.ToString()) + "<size=11>\nNEWS2</size>";
            dGuidance.text = stale ? L.T("These numbers are old. You don't know how this patient is now.") : News2.Guidance(p.observedNews);
            dGuidance.color = stale ? Palette.High : Palette.ForNews(p.observedNews);
            if (p.scale2 && p.notesKnown && !stale) dGuidance.text += "\n<size=12><color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("SpO2 scale 2: target 88-92%") + "</color></size>";

            string st;
            if (p.dead) st = L.F("Died at {0}.", ShiftSim.Clock(p.deathMinute));
            else if (p.icu) st = L.T("Transferred to intensive care.");
            else if (p.treated) st = L.F("Treated: {0}.", p.treatText);
            else if (p.planPrescribed) st = "<color=" + UIKit.Hex(Palette.High) + ">" + L.F("Prescribed: {0}. Give the treatment.", p.planText) + "</color>";
            else if (p.doctorRequested) st = L.F("Doctor expected around {0}.", ShiftSim.Clock(p.doctorArrivesAt));
            else st = p.dnacpr ? L.T("Comfort care. The doctor can prescribe medicines for symptoms.") : L.T("Not reviewed by a doctor tonight.");
            st += "\n<color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("Comfort") + "</color> <color=" + UIKit.Hex(p.comfort > 55 ? Palette.Good : p.comfort > 30 ? Palette.Warn : Palette.Critical) + ">" + ComfortWord(p.comfort) + "</color>";
            if (p.condition == Condition.HipDelirium && !p.sitter && (p.comfort < 40 || p.sedated) && p.Active) st += "  <color=" + UIKit.Hex(Palette.Critical) + ">" + L.T("- restless, at risk of falling") + "</color>";
            dStatus.text = st;
            dStatus.color = Palette.Cyan;

            var who = selectedStaff != null && selectedStaff.Available && selectedStaff.role != Role.Charge ? selectedStaff : null;
            dAssign.text = who != null ? L.F("Assign to {0} (or pick someone below)", "<color=" + UIKit.Hex(Palette.Accent) + "><b>" + who.name + "</b></color>") : L.T("Pick a free team member below, or I'll choose one");

            foreach (var kv in actionButtons)
            {
                var k = kv.Key;
                var (b, label, sub) = kv.Value;
                var anyone = sim.staff.Where(x => x.role != Role.Charge && x.Available && x.CanDo(k)).OrderBy(x => x.fatigue).FirstOrDefault();
                var tester = who != null && who.role != Role.Charge && who.CanDo(k) ? who : anyone;
                string why = tester == null ? L.T("No colleague free - do it yourself") : sim.CanAssign(tester, p, k);
                b.interactable = why == null;
                float dur = tester != null ? tester.DurationFor(ShiftSim.BaseMinutes(k)) : ShiftSim.BaseMinutes(k);
                sub.text = why ?? L.F("{0} min  -  {1}", Mathf.RoundToInt(dur), tester != null ? tester.name : "");
                if (k == TaskKind.Escalate) label.text = p.hasObs && !stale && p.observedNews >= 7 && !p.dnacpr ? L.T("Rapid response!") : L.T("Escalate to doctor");
                if (k == TaskKind.Comfort) label.text = p.condition == Condition.Palliative ? L.T("End of life care") : L.T("Comfort care");
            }
            detailGroup.alpha = 1f;
        }

        static string ComfortWord(float c) => c > 75 ? L.T("settled") : c > 55 ? L.T("okay") : c > 30 ? L.T("uncomfortable") : L.T("distressed");
    }

}
