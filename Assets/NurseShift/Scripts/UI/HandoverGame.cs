using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// End-of-shift bedside handover, played just before the morning report. The day nurse asks for what
    /// matters: for every patient still on the ward the player picks the 1-2 most important points out of 4,
    /// all built from the real state of the night (last NEWS, trend, escalations, falls, DNACPR, telemetry,
    /// treatment still pending). Score 0-100 (LastScore, for the report). Skippable at any time.
    /// Keyboard: 1-4 toggle, Enter hand over / next, Esc skip.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class HandoverGame : MonoBehaviour
    {
        public static HandoverGame Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.root != null;
        /// <summary>Last handover score 0-100, or -1 if skipped / not played.</summary>
        public static int LastScore = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; LastScore = -1; }

        const int MaxPicks = 2;
        const string DayNurse = "Priya";

        class Point
        {
            public string text;
            public int weight;   // 3 must hand over, 2 important, 1 useful, 0 small talk
        }

        class Item
        {
            public Patient p;
            public List<Point> options = new List<Point>();
            public bool[] picked;
            public float ratio;
            public bool answered;
        }

        ShiftSim sim;
        Action done;
        RectTransform root, stage;
        TextMeshProUGUI titleText;
        RectTransform pips;
        readonly List<Item> items = new List<Item>();
        readonly List<Image> optionImages = new List<Image>();
        readonly List<TextMeshProUGUI> optionTags = new List<TextMeshProUGUI>();
        readonly List<Action> keys = new List<Action>();
        Action enter, esc;
        int index;
        bool feedback, finished;
        float readyAt;
        TextMeshProUGUI counter;
        readonly System.Random rng = new System.Random();

        static string Hex(Color c) => UIKit.Hex(c);

        void Awake() { Instance = this; }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ================================================================== content

        static string Him(Patient p) => L.NL ? (p.female ? "haar" : "hem") : (p.female ? "her" : "him");

        List<Point> Candidates(Patient p)
        {
            var l = new List<Point>();
            void C(string text, int w) { l.Add(new Point { text = text, weight = w }); }
            float now = sim.minute;

            // treatment and escalation
            if (p.planPrescribed && !p.treated) C(L.F("Prescribed but NOT given yet: {0}", p.planText), 3);
            else if (p.doctorRequested && !p.planPrescribed) C(L.F("Doctor asked to review at {0} - not seen yet, chase it", ShiftSim.Clock(p.doctorArrivesAt < 9999f ? p.doctorArrivesAt : now)), 3);

            // last NEWS
            if (!p.hasObs || p.ObsStale(now))
                C(p.hasObs ? L.F("Last obs at {0} - overdue, needs a full set now", ShiftSim.Clock(p.lastObsMin)) : L.T("No observations recorded this shift"), 3);
            else if (p.observedNews >= 5) C(L.F("NEWS {0} at {1} - {2}", p.observedNews, ShiftSim.Clock(p.lastObsMin), News2.Guidance(p.observedNews).ToLower()), 3);
            else if (p.observedNews >= 3) C(L.F("NEWS {0} at {1} - keep obs hourly", p.observedNews, ShiftSim.Clock(p.lastObsMin)), 2);
            else C(L.F("NEWS {0} at {1} - settled", p.observedNews, ShiftSim.Clock(p.lastObsMin)), 1);

            // trend over the night
            var o = sim.OutcomeOf(p);
            if (p.condition != Condition.Palliative)
            {
                if (o == ShiftSim.Outcome.Unstable) C(p.treated ? L.T("Still deteriorating despite treatment - needs senior review") : L.T("Getting worse through the night"), 3);
                else if (p.treated) C(L.F("Treated tonight ({0}) - improving, check the response", p.treatText), o == ShiftSim.Outcome.Improving ? 2 : 1);
                else if (o == ShiftSim.Outcome.Recovering) C(L.T("Stable all night"), 1);
            }
            if (p.rapidResponse) C(L.F("Rapid response team was called for {0} tonight", Him(p)), 2);

            // safety
            if (p.fell) C(L.T("Fell tonight - post-fall checks, the hip needs an X-ray"), 3);
            else if (p.condition == Condition.HipDelirium) C(p.sitter ? L.T("Delirious after dark, high falls risk") : L.F("Delirious after dark, high falls risk - keep {0} close to the station", Him(p)), 2);
            if (p.dnacpr) C(L.T("DNACPR in place - comfort care, not resuscitation"), 3);
            if (p.condition == Condition.Palliative)
                C(p.familyPresent ? L.T("Family at the bedside - likely in the last hours") : L.T("Dying, family not here yet - phone them early"), 2);
            if (p.onTelemetry) C(p.leadsOff ? L.T("On telemetry, but the leads are off - no signal at the station") : L.T("On cardiac telemetry overnight"), p.leadsOff ? 2 : 1);
            if (p.scale2) C(L.T("CO2 retainer - target saturation 88-92%, careful with oxygen"), 2);
            if (p.condition == Condition.GIBleed) C(L.T("Blood thinners ON HOLD because of the bleed"), 2);
            if (p.condition == Condition.HeartFailure) C(L.T("Strict fluid balance, weigh before breakfast"), 1);
            if (p.condition == Condition.ChestPain) C(L.T("Chest pain overnight - repeat ECG and troponin this morning"), 2);
            if (p.comfort < 30f) C(L.T("Distressed and in pain for much of the night"), 2);
            return l;
        }

        // English keys; translated where they are put on screen (Build), not here: statics outlive a language change.
        static readonly string[] SmallTalk =
        {
            "Watched the late film on the ward TV",
            "Prefers the blinds half open",
            "Asked what is for breakfast",
            "Slippers are in the bedside locker",
            "Takes two sugars in tea",
            "Says the pillow is too flat",
            "Wants to phone a friend after ten",
            "Has a crossword on the go",
            "Likes the radio on quietly",
        };

        Item Build(Patient p)
        {
            var it = new Item { p = p };
            var cands = Candidates(p).OrderByDescending(c => c.weight).ThenBy(c => rng.Next()).ToList();
            // the two most important, one plausible lesser point, then small talk up to four
            var opts = new List<Point>();
            opts.AddRange(cands.Take(2));
            var lesser = cands.Skip(2).Where(c => c.weight <= 1).FirstOrDefault() ?? cands.Skip(2).FirstOrDefault();
            if (lesser != null) opts.Add(lesser);
            var talk = SmallTalk.OrderBy(_ => rng.Next()).ToList();
            int t = 0;
            while (opts.Count < 4 && t < talk.Count) opts.Add(new Point { text = L.T(talk[t++]), weight = 0 });
            it.options = opts.OrderBy(_ => rng.Next()).ToList();
            it.picked = new bool[it.options.Count];
            return it;
        }

        int Best(Item it) => it.options.Select(o => o.weight).OrderByDescending(w => w).Take(MaxPicks).Sum();

        // ================================================================== open / close

        /// <summary>Shows the handover; calls done when it is finished or skipped (immediately if nobody is left on the ward).</summary>
        public void Show(ShiftSim s, Transform canvas, Action onDone)
        {
            Instance = this;
            sim = s;
            done = onDone;
            LastScore = -1;
            finished = false;
            items.Clear();
            foreach (var p in sim.patients.Where(x => x.Active).OrderBy(x => x.bedIndex)) items.Add(Build(p));
            if (items.Count == 0) { Finish(false); return; }
            index = 0;

            if (root) Destroy(root.gameObject);
            root = UIKit.Node("Handover", canvas).Fill();
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.8f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Cyan, 0.45f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1440, 860));
            var t = card.transform;

            var band = UIKit.Panel(t, "Band", Palette.A(Palette.Cyan, 0.16f));
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -48), Vector2.zero);
            var k = UIKit.Text(band.transform, L.F("BEDSIDE HANDOVER  ·  {0}  ·  TO {1}", sim.Now, ShiftSim.NextTeam.ToUpper()), 16, Palette.Cyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            k.rectTransform.Fill(); k.rectTransform.offsetMin = new Vector2(36, 0);
            var hint = UIKit.Text(band.transform, L.T("1-4  pick     ENTER  hand over     ESC  skip"), 15, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            hint.rectTransform.Fill(); hint.rectTransform.offsetMax = new Vector2(-26, 0);

            titleText = UIKit.Text(t, "", 32, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            titleText.rectTransform.Place(new Vector2(0, 1), new Vector2(0.75f, 1), new Vector2(40, -112), new Vector2(0, -62));
            pips = UIKit.Node("Pips", t).Place(new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(-40, -70));
            stage = UIKit.Node("Stage", t).Place(Vector2.zero, Vector2.one, new Vector2(40, 28), new Vector2(-40, -126));

            sim.Play("open");
            StartCoroutine(UIKit.Fade(group, 0, 1, 0.4f));
            StartCoroutine(UIKit.Pop(outer, 0.3f, 0f, 0.96f));
            ShowPatient();
        }

        void Finish(bool played)
        {
            if (finished) return;
            finished = true;
            if (root) Destroy(root.gameObject);
            root = null;
            ActionMenu.closedFrame = Time.frameCount;
            if (played && items.Count > 0)
            {
                LastScore = Mathf.Clamp(Mathf.RoundToInt(items.Average(i => i.ratio) * 100f), 0, 100);
                if (LastScore >= 80) sim.Integrity(3f);
                else if (LastScore >= 50) sim.Integrity(1f);
                else if (LastScore < 35) sim.Integrity(-1f);
                sim.Log(L.F("{0}  Bedside handover to {1}: {2}/100.", sim.Now, ShiftSim.NextTeam, LastScore), LastScore >= 70 ? Palette.Good : LastScore >= 45 ? Palette.Calm : Palette.Warn);
            }
            else if (sim != null && items.Count > 0)
                sim.Log(L.F("{0}  You left a written handover for {1}.", sim.Now, ShiftSim.NextTeam), Palette.Calm);
            var d = done;
            done = null;
            d?.Invoke();
        }

        void Skip()
        {
            // count what was already handed over; the rest is left in writing
            var answered = items.Where(i => i.answered).ToList();
            if (answered.Count >= Mathf.Max(1, items.Count / 2))
            {
                items.RemoveAll(i => !i.answered);
                Finish(true);
            }
            else Finish(false);
        }

        // ================================================================== screens

        void Clear(RectTransform rt)
        {
            if (!rt) return;
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        void ResetKeys(float delay = 0.25f)
        {
            keys.Clear();
            enter = null;
            esc = Skip;
            readyAt = Time.unscaledTime + delay;
        }

        void UpdatePips()
        {
            Clear(pips);
            float x = 0f;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                Color c = !it.answered ? (i == index ? Palette.Text : Palette.PanelLine)
                    : it.ratio >= 0.99f ? Palette.Good : it.ratio >= 0.5f ? Palette.Warn : Palette.High;
                var pip = UIKit.Panel(pips, "Pip", c, UIKit.Circle);
                pip.rectTransform.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-x, 0), new Vector2(18, 18));
                x += 28f;
            }
        }

        static TextMeshProUGUI Label(Transform parent, string s, float size, Color c, float yTop, float yBottom, float padL = 0f, float padR = 0f,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal)
        {
            var t = UIKit.Text(parent, s, size, c, align, style);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(padL, yBottom), new Vector2(-padR, yTop));
            return t;
        }

        void ShowPatient()
        {
            feedback = false;
            Clear(stage);
            optionImages.Clear();
            optionTags.Clear();
            ResetKeys();
            var it = items[index];
            var p = it.p;
            titleText.text = index == 0
                ? L.F("{0}, {1}: \"Just what matters, I have the notes.\"", DayNurse, ShiftSim.NextTeam)
                : p.female ? L.F("\"And Mrs. {0}?\"", p.shortName) : L.F("\"And Mr. {0}?\"", p.shortName);
            UpdatePips();

            // ---- left: who
            var left = UIKit.Node("Left", stage).Place(new Vector2(0, 0), new Vector2(0.33f, 1), Vector2.zero, Vector2.zero);
            var lp = UIKit.Panel(left, "Patient", Palette.PanelRaised);
            lp.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -330), new Vector2(0, -6));
            var lt = lp.transform;
            var kick = Label(lt, L.F("BED {0}  ·  {1} OF {2}", p.bedIndex + 1, index + 1, items.Count), 15, Palette.Cyan, -18, -40, 26, 20, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 5;
            Label(lt, p.name, 30, Palette.Text, -46, -88, 26, 20, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            Label(lt, L.F("{0} years  ·  {1}", p.age, p.diagnosis) + (p.dnacpr ? "\n<color=" + Hex(Palette.Critical) + ">" + L.T("DNACPR") + "</color>" : ""), 19, Palette.TextDim, -94, -170, 26, 20);
            bool stale = p.ObsStale(sim.minute);
            string news = p.hasObs ? (stale ? "?" : p.observedNews.ToString()) : "-";
            var chip = UIKit.Panel(lt, "News", Palette.A(Palette.ForNews(p.observedNews, stale || !p.hasObs), 0.22f), UIKit.RoundedSmall);
            chip.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 20), new Vector2(-20, 110));
            var ct = UIKit.Text(chip.transform, "<size=70%>" + L.T("LAST NEWS") + "</size>\n<b>" + news + "</b>", 30, Palette.ForNews(p.observedNews, stale || !p.hasObs), TextAlignmentOptions.Center);
            ct.rectTransform.Fill(4f);

            Label(left, L.T("Pick the one or two things the next nurse must know. Not everything true is important."), 18, Palette.TextDim, -350, -430);

            // ---- right: options
            var right = UIKit.Node("Right", stage).Place(new Vector2(0.36f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var q = Label(right, L.T("What do you hand over?"), 15, Palette.TextDim, -6, -30, 0, 0, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            q.characterSpacing = 5;
            counter = Label(right, "", 16, Palette.TextDim, -6, -30, 0, 0, TextAlignmentOptions.TopRight, FontStyles.Bold);
            for (int i = 0; i < it.options.Count; i++)
            {
                int ii = i;
                var b = CampaignUI.KeyBtn(right, i + 1, it.options[i].text, false, () => Toggle(ii), 0, 0, 21);
                var rt = (RectTransform)b.transform;
                rt.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40 - (i + 1) * 92f + 12f), new Vector2(0, -40 - i * 92f));
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                if (label) { label.alignment = TextAlignmentOptions.MidlineLeft; label.fontStyle = FontStyles.Normal; }
                optionImages.Add(b.GetComponent<Image>());
                var tag = UIKit.Text(b.transform, "", 14, Palette.Good, TextAlignmentOptions.TopRight, FontStyles.Bold);
                tag.characterSpacing = 3;
                tag.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-14, -6));
                optionTags.Add(tag);
                keys.Add(() => Toggle(ii));
                StartCoroutine(UIKit.Pop(b.transform, 0.28f, 0.04f + i * 0.04f, 0.94f));
            }

            var go = CampaignUI.KeyBtn(right, 0, L.T("Hand over  (Enter)"), true, Confirm, 0, 0, 22);
            ((RectTransform)go.transform).At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(300, 72));
            var skip = CampaignUI.KeyBtn(stage, 0, L.T("Skip: leave a written handover  (Esc)"), false, Skip, 0, 0, 18);
            ((RectTransform)skip.transform).At(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(400, 60));
            enter = Confirm;
            Refresh();
        }

        int PickedCount(Item it) => it.picked.Count(x => x);

        void Toggle(int i)
        {
            if (feedback || Time.unscaledTime < readyAt) return;
            var it = items[index];
            if (i < 0 || i >= it.options.Count) return;
            if (!it.picked[i] && PickedCount(it) >= MaxPicks)
            {
                // already two picked: the new one replaces the first of them
                for (int j = 0; j < it.picked.Length; j++) if (it.picked[j]) { it.picked[j] = false; break; }
            }
            it.picked[i] = !it.picked[i];
            sim.Play("click");
            Refresh();
        }

        void Refresh()
        {
            var it = items[index];
            for (int i = 0; i < optionImages.Count; i++)
                if (optionImages[i]) optionImages[i].color = it.picked[i] ? Palette.A(Palette.Cyan, 0.42f) : Palette.PanelRaised;
            int n = PickedCount(it);
            if (counter) counter.text = L.F("{0} of {1} picked", n, MaxPicks);
        }

        void Confirm()
        {
            if (feedback || Time.unscaledTime < readyAt) return;
            var it = items[index];
            if (PickedCount(it) == 0) { sim.Say(L.T("Pick at least one point to hand over."), Palette.TextDim); sim.Play("deny"); return; }
            int best = Mathf.Max(1, Best(it));
            int got = 0;
            for (int i = 0; i < it.options.Count; i++) if (it.picked[i]) got += it.options[i].weight;
            it.ratio = Mathf.Clamp01(got / (float)best);
            it.answered = true;
            ShowFeedback(it);
        }

        void ShowFeedback(Item it)
        {
            feedback = true;
            ResetKeys(0.3f);
            UpdatePips();

            int top = it.options.Max(o => o.weight);
            var ranked = it.options.Select((o, i) => (o, i)).OrderByDescending(x => x.o.weight).ToList();
            var key = new HashSet<int>(ranked.Take(MaxPicks).Where(x => x.o.weight >= 2 || x.o.weight == top).Select(x => x.i));
            for (int i = 0; i < it.options.Count; i++)
            {
                var o = it.options[i];
                bool picked = it.picked[i];
                bool isKey = key.Contains(i);
                if (optionImages[i])
                    optionImages[i].color = isKey ? Palette.A(Palette.Good, picked ? 0.5f : 0.22f)
                        : picked ? Palette.A(o.weight == 0 ? Palette.High : Palette.Warn, 0.32f) : Palette.A(Palette.PanelRaised, 0.6f);
                var b = optionImages[i] ? optionImages[i].GetComponent<Button>() : null;
                if (b) b.interactable = false;
                optionTags[i].text = isKey ? L.T("MATTERS") : o.weight == 0 ? L.T("SMALL TALK") : "";
                optionTags[i].color = isKey ? Palette.Good : Palette.TextDim;
            }

            string say;
            Color c;
            if (it.ratio >= 0.99f) { say = L.T("\"Got it. That's exactly what I needed.\""); c = Palette.Good; }
            else if (it.ratio >= 0.5f) { say = L.T("\"Okay... anything else I should know?\""); c = Palette.Warn; }
            else { say = L.T("\"Hm. I'll read the notes then.\""); c = Palette.High; }
            titleText.text = $"<color={Hex(c)}>{DayNurse}: {say}</color>";
            if (counter) counter.text = $"{Mathf.RoundToInt(it.ratio * 100f)}%";
            sim.Play(it.ratio >= 0.99f ? "ping" : "click");

            bool last = index >= items.Count - 1;
            var next = CampaignUI.KeyBtn(stage, 0, last ? L.T("Finish the handover  (Enter)") : L.T("Next patient  (Enter)"), true, Next, 0, 0, 22);
            ((RectTransform)next.transform).At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(340, 72));
            next.transform.SetAsLastSibling();
            enter = Next;
        }

        void Next()
        {
            if (!feedback || Time.unscaledTime < readyAt) return;
            index++;
            if (index >= items.Count) ShowScore();
            else ShowPatient();
        }

        void ShowScore()
        {
            feedback = false;
            Clear(stage);
            ResetKeys(0.5f);
            esc = Done;
            UpdatePips();
            int score = Mathf.Clamp(Mathf.RoundToInt(items.Average(i => i.ratio) * 100f), 0, 100);
            Color c = score >= 80 ? Palette.Good : score >= 50 ? Palette.Warn : Palette.High;
            titleText.text = L.T("Handover done");

            var big = Label(stage, $"<color={Hex(c)}>{score}</color><size=40%><color={Hex(Palette.TextDim)}> / 100</color></size>", 140, Palette.Text, -10, -180, 0, 0, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            big.textWrappingMode = TextWrappingModes.NoWrap;
            string verdict = score >= 80 ? L.F("{0} knows exactly where to start. Nothing important stays behind with you.", DayNurse)
                : score >= 50 ? L.F("{0} has the main points, but will have to dig for the rest in the notes.", DayNurse)
                : L.F("{0} will have to rediscover the night for herself. The notes are there - the urgency is not.", DayNurse);
            Label(stage, verdict, 24, Palette.Text, -190, -260, 0, 480);

            float y = -280f;
            foreach (var it in items)
            {
                Color ic = it.ratio >= 0.99f ? Palette.Good : it.ratio >= 0.5f ? Palette.Warn : Palette.High;
                var row = UIKit.Text(stage, $"<color={Hex(ic)}><b>{Mathf.RoundToInt(it.ratio * 100f)}%</b></color>   " + L.F("Bed {0}  {1}", it.p.bedIndex + 1, it.p.name), 20, Palette.Text, TextAlignmentOptions.TopLeft);
                row.rectTransform.Place(new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(0, y - 30), new Vector2(0, y));
                y -= 34f;
            }

            var doneBtn = CampaignUI.KeyBtn(stage, 0, L.T("To the morning report  (Enter)"), true, Done, 0, 0, 22);
            ((RectTransform)doneBtn.transform).At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(420, 76));
            enter = Done;
            sim.Play(score >= 80 ? "choose" : "ping");
        }

        void Done() => Finish(true);

        // ================================================================== keys

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) ActionMenu.closedFrame = Time.frameCount;
            if (Time.unscaledTime < readyAt) return;
            for (int k = 0; k < keys.Count && k < 9; k++)
            {
                if (keys[k] == null) continue;
                if (kb[Key.Digit1 + k].wasPressedThisFrame || kb[Key.Numpad1 + k].wasPressedThisFrame) { keys[k](); return; }
            }
            if (enter != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { enter(); return; }
            if (esc != null && kb.escapeKey.wasPressedThisFrame) esc();
        }
    }
}
