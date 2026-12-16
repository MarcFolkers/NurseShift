using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NurseShift
{
    // ====================================================================== SAVE DATA

    /// <summary>Best result for one slot: a career night ("career1".."career7") or the free shift ("freeNight", "freeDay").</summary>
    [Serializable]
    public class RecordEntry
    {
        public string slot = "";
        public int stars = -1;          // -1 = never played
        public float avg;               // the score: average of safety, team and integrity (0-5, as in Campaign)
        public float safety, team, integ;
        public int plays;
        public int perfect;             // perfect nights in this slot
    }

    /// <summary>Personal bests and free-play achievements (PlayerPrefs "NurseShift.Records", JsonUtility). Kept apart from the career save.</summary>
    [Serializable]
    public class RecordsSave
    {
        public int version = 1;
        public List<RecordEntry> entries = new List<RecordEntry>();
        public List<string> unlocked = new List<string>();
        public int shifts;
        public int perfectNights;
    }

    // ====================================================================== RECORDS

    /// <summary>
    /// Local personal bests per career night and per free shift (night and day apart), the "Perfect night" challenge
    /// and eight extra achievements with an unlock toast. Scores come from <see cref="Campaign.Scores"/>.
    /// GameBootstrap calls <see cref="Install"/> once; the morning report calls <see cref="RecordShift"/>; the title
    /// screen shows <see cref="BuildPanel"/>.
    /// </summary>
    public static class Records
    {
        public const string Key = "NurseShift.Records";

        /// <summary>Perfect night: every score at least this, no unexpected death, no falls, every bell answered within BellLimit.</summary>
        public const float PerfectScore = 4f;
        public const float PerfectBellLimit = 15f;
        public const float QuickBellLimit = 10f;
        public const float EarlyCallLimit = 30f;

        // English keys: translate where shown (L.T(a.name), L.T(a.desc)).
        public static readonly BadgeDef[] Achievements =
        {
            new BadgeDef { id = "rec.perfect", name = "Perfect night", glyph = "P", tint = Palette.Accent, desc = "All three scores 4+, no unexpected death, no falls, every bell answered within 15 minutes" },
            new BadgeDef { id = "rec.rounds", name = "Intentional rounding", glyph = "R3", tint = Palette.Cyan, desc = "Three comfort rounds of the whole ward in one shift" },
            new BadgeDef { id = "rec.jobs", name = "Nothing left undone", glyph = "J", tint = Palette.Good, desc = "Crash trolley, fridge, CD count, linen, care plans and teaching all done in one shift" },
            new BadgeDef { id = "rec.bells", name = "Quick to the bell", glyph = "10", tint = Palette.Warn, desc = "No call bell waited over 10 minutes (at least three bells)" },
            new BadgeDef { id = "rec.news", name = "Early caller", glyph = "N5", tint = Palette.High, desc = "Called the doctor within 30 minutes of every NEWS of 5 or more" },
            new BadgeDef { id = "rec.trolley", name = "Ready for anything", glyph = "CT", tint = Palette.Critical, desc = "Checked the crash trolley in the first hour" },
            new BadgeDef { id = "rec.clock", name = "Round the clock", glyph = "24", tint = Palette.Calm, desc = "Three stars on a free night shift and on a free day shift" },
            new BadgeDef { id = "rec.regular", name = "Part of the furniture", glyph = "10x", tint = Palette.Wood, desc = "Finish ten shifts" },
        };

        static RecordsSave save;
        static RecordsTracker tracker;
        static ShiftSim recordedSim;
        static string recordedLine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            save = null;
            tracker = null;
            recordedSim = null;
            recordedLine = null;
        }

        // ------------------------------------------------------------------ save

        public static RecordsSave Save
        {
            get
            {
                if (save == null) Load();
                return save;
            }
        }

        static void Load()
        {
            save = null;
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { save = JsonUtility.FromJson<RecordsSave>(json); }
                catch (Exception) { save = null; }
            }
            if (save == null) save = new RecordsSave();
            if (save.entries == null) save.entries = new List<RecordEntry>();
            if (save.unlocked == null) save.unlocked = new List<string>();
        }

        public static void Persist()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Save));
            PlayerPrefs.Save();
        }

        public static bool Has(string id) => Save.unlocked.Contains(id);

        public static BadgeDef Achievement(string id)
        {
            foreach (var a in Achievements) if (a.id == id) return a;
            return null;
        }

        /// <summary>Best so far for a slot, or null if never played.</summary>
        public static RecordEntry Best(string slot)
        {
            foreach (var e in Save.entries) if (e.slot == slot) return e;
            return null;
        }

        static RecordEntry Entry(string slot)
        {
            var e = Best(slot);
            if (e == null) { e = new RecordEntry { slot = slot }; Save.entries.Add(e); }
            return e;
        }

        /// <summary>The slot this scene's shift is recorded under.</summary>
        public static string CurrentSlot =>
            Campaign.InCareerNight ? "career" + Campaign.CurrentNight : (ShiftSim.StartHour == 7 ? "freeDay" : "freeNight");

        public static string SlotLabel(string slot)
        {
            if (slot == "freeNight") return L.T("Free shift, night");
            if (slot == "freeDay") return L.T("Free shift, day");
            if (slot != null && slot.StartsWith("career", StringComparison.Ordinal) && int.TryParse(slot.Substring(6), out int n))
            {
                var d = Campaign.Def(n);
                return L.F("Night {0}, {1}", n, L.T(d.day));
            }
            return slot;
        }

        // ------------------------------------------------------------------ live tracking

        /// <summary>
        /// Call once in GameBootstrap.Awake (after the canvas exists). Watches the shift for bell waiting times,
        /// NEWS 5+ escalations, comfort rounds and jobs, and shows achievement toasts on the canvas.
        /// </summary>
        public static void Install(ShiftSim sim, Transform canvas)
        {
            if (sim == null) return;
            var go = new GameObject("Records tracker");
            tracker = go.AddComponent<RecordsTracker>();
            tracker.sim = sim;
            tracker.canvas = canvas;
            recordedSim = null;
            recordedLine = null;
        }

        /// <summary>Unlocks an achievement (saved at once) and shows the toast. Returns false if it was already unlocked.</summary>
        public static bool Unlock(string id)
        {
            if (Has(id) || Achievement(id) == null) return false;
            Save.unlocked.Add(id);
            Persist();
            if (tracker) tracker.Toast(Achievement(id));
            return true;
        }

        // ------------------------------------------------------------------ shift facts

        static int ComfortRounds(ShiftSim sim)
        {
            // The log line is written (and translated) by WardJobs; match the English and the current language.
            string local = L.T("{0}  You did a comfort round of the whole ward.");
            int hole = local.IndexOf("{0}", StringComparison.Ordinal);
            if (hole >= 0) local = local.Substring(hole + 3);
            local = local.Trim().TrimEnd('.');
            int n = 0;
            foreach (var e in sim.log)
                if (e.text != null && (e.text.IndexOf("comfort round of the whole ward", StringComparison.OrdinalIgnoreCase) >= 0
                    || (local.Length > 0 && e.text.IndexOf(local, StringComparison.OrdinalIgnoreCase) >= 0))) n++;
            return n;
        }

        static bool AllJobsDone(ShiftSim sim)
        {
            foreach (var j in WardJobs.Jobs)
            {
                if (j.id == "job:teach" && sim.S("Lina") == null) continue;
                if (!sim.flags.Contains(j.id)) return false;
            }
            return true;
        }

        internal static void CheckLive(ShiftSim sim, RecordsTracker t)
        {
            if (!Has("rec.rounds") && ComfortRounds(sim) >= 3) Unlock("rec.rounds");
            if (!Has("rec.jobs") && AllJobsDone(sim)) Unlock("rec.jobs");
            if (!Has("rec.trolley") && t != null && t.trolleyAt >= 0f && t.trolleyAt <= 60f) Unlock("rec.trolley");
        }

        // ------------------------------------------------------------------ the morning

        /// <summary>
        /// Call once from the report (safe to call again: the same text comes back). Saves the personal best and
        /// checks the Perfect night and the achievements. Returns one or two lines of rich text for the report,
        /// e.g. "New personal best!  Free shift, night: 3 stars, score 4.2 (was 2 stars, 3.5)".
        /// Pass the career's NightResult when you have it (its stars and weighted average are used); otherwise they are computed here.
        /// </summary>
        public static string RecordShift(ShiftSim sim, NightResult result = null)
        {
            if (sim == null) return "";
            if (recordedSim == sim && recordedLine != null) return recordedLine;
            recordedSim = sim;

            Campaign.Scores(sim, out float safety, out float team, out float integ);
            bool unexpectedDeath = false, fell = false;
            foreach (var p in sim.patients)
            {
                if (p.dead && p.condition != Condition.Palliative) unexpectedDeath = true;
                if (p.fell) fell = true;
            }
            float avg; int stars;
            if (result != null && result.night == Campaign.CurrentNight)
            {
                avg = result.avg; stars = result.stars;
            }
            else
            {
                avg = (safety + team + integ) / 3f;
                stars = Campaign.StarsFor(safety, team, integ, unexpectedDeath);
            }
            avg = Mathf.Round(avg * 10f) / 10f;

            // bells: tracked live when installed; otherwise the sim's own 45-minute flag is all we have
            float maxBell = tracker && tracker.sim == sim ? tracker.MaxBellWait : -1f;
            bool anyBellIgnored = false;
            foreach (var f in sim.flags) if (f.StartsWith("bellIgnored", StringComparison.Ordinal)) anyBellIgnored = true;
            bool bellsOk = maxBell >= 0f ? maxBell <= PerfectBellLimit : !anyBellIgnored;

            bool perfect = safety >= PerfectScore && team >= PerfectScore && integ >= PerfectScore && !unexpectedDeath && !fell && bellsOk;

            // ---- personal best
            string slot = CurrentSlot;
            var e = Entry(slot);
            bool first = e.plays == 0 || e.stars < 0;
            int oldStars = e.stars;
            float oldAvg = e.avg;
            bool better = first || stars > e.stars || (stars == e.stars && avg > e.avg + 0.001f);
            e.plays++;
            if (better)
            {
                e.stars = stars; e.avg = avg; e.safety = safety; e.team = team; e.integ = integ;
            }
            if (perfect) { e.perfect++; Save.perfectNights++; }
            Save.shifts++;

            var lines = new List<string>();
            string label = SlotLabel(slot);
            string dim = UIKit.Hex(Palette.TextDim), good = UIKit.Hex(Palette.Good), acc = UIKit.Hex(Palette.Accent);
            if (first)
                lines.Add(L.F("<color={0}><b>First personal best</b></color>  {1}: {2}, score {3:0.0}", acc, label, StarCount(stars), avg));
            else if (better)
                lines.Add(L.F("<color={0}><b>New personal best!</b></color>  {1}: {2}, score {3:0.0}  <color={4}>(was {5}, {6:0.0})</color>", good, label, StarCount(stars), avg, dim, StarCount(oldStars), oldAvg));
            else
                lines.Add(L.F("<color={0}>Personal best</color>  {1}: {2}, score {3:0.0}  <color={0}>(tonight {4}, {5:0.0})</color>", dim, label, StarCount(e.stars), e.avg, stars, avg));

            if (perfect)
                lines.Add(L.F("<color={0}><b>Perfect night!</b></color>  <color={1}>All scores 4+, nobody lost or hurt, every bell answered within 15 minutes. Perfect nights so far: {2}</color>", acc, dim, Save.perfectNights));
            else
            {
                var miss = new List<string>();
                if (safety < PerfectScore || team < PerfectScore || integ < PerfectScore) miss.Add(L.T("a score under 4"));
                if (unexpectedDeath) miss.Add(L.T("an unexpected death"));
                if (fell) miss.Add(L.T("a fall"));
                if (!bellsOk) miss.Add(maxBell >= 0f ? L.F("a bell waited {0} minutes", Mathf.RoundToInt(maxBell)) : L.T("a bell left ringing"));
                if (miss.Count > 0 && miss.Count <= 2)
                    lines.Add(L.F("<color={0}>Perfect night missed by {1}.</color>", dim, string.Join(" " + L.T("and") + " ", miss)));
            }

            // ---- achievements decided in the morning (the live ones are re-checked too)
            var newOnes = new List<string>();
            void Try(string id, bool cond) { if (cond && Unlock(id)) newOnes.Add(L.T(Achievement(id).name)); }
            Try("rec.perfect", perfect);
            Try("rec.rounds", ComfortRounds(sim) >= 3);
            Try("rec.jobs", AllJobsDone(sim));
            if (tracker && tracker.sim == sim)
            {
                Try("rec.trolley", tracker.trolleyAt >= 0f && tracker.trolleyAt <= 60f);
                Try("rec.bells", tracker.bellsRung >= 3 && tracker.MaxBellWait <= QuickBellLimit);
                Try("rec.news", tracker.EarlyCallerOk(sim));
            }
            var night = Best("freeNight");
            var day = Best("freeDay");
            Try("rec.clock", night != null && night.stars >= 3 && day != null && day.stars >= 3);
            Try("rec.regular", Save.shifts >= 10);
            // live unlocks earlier in the shift are shown too, so the report lists everything won tonight
            if (tracker && tracker.sim == sim)
                foreach (var id in tracker.unlockedTonight)
                {
                    var a = Achievement(id);
                    if (a != null && !newOnes.Contains(L.T(a.name))) newOnes.Add(L.T(a.name));
                }
            if (newOnes.Count > 0)
                lines.Add($"<color={acc}><b>" + (newOnes.Count > 1 ? L.T("Achievements:") : L.T("Achievement:")) + $"</b></color>  {string.Join("  ·  ", newOnes)}");

            Persist();
            recordedLine = string.Join("\n", lines);
            return recordedLine;
        }

        static string StarCount(int n) => L.F(n == 1 ? "{0} star" : "{0} stars", n);

        // ------------------------------------------------------------------ title panel

        /// <summary>
        /// "Personal bests" panel for the title screen: top right, above the career panel (560 x 204).
        /// Returns the panel; re-anchor it with .At(...) if it needs to go elsewhere.
        /// </summary>
        public static RectTransform BuildPanel(Transform parent)
        {
            var s = Save;
            var panel = UIKit.Panel(parent, "Personal bests", Palette.A(Palette.Panel, 0.78f));
            panel.raycastTarget = false;
            var rt = panel.rectTransform;
            rt.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-90, -20), new Vector2(560, 204));
            var line = UIKit.Panel(panel.transform, "Line", Palette.A(Palette.Cyan, 0.8f), UIKit.RoundedSmall);
            line.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -6), new Vector2(-30, -2));
            var t = panel.transform;

            var kick = UIKit.Text(t, L.T("PERSONAL BESTS"), 14, Palette.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -38), new Vector2(-30, -16));
            var perfect = UIKit.Text(t, L.F("Perfect nights  <color={0}><b>{1}</b></color>   <color={2}>·</color>   Shifts  <b>{3}</b>", UIKit.Hex(Palette.Accent), s.perfectNights, UIKit.Hex(Palette.TextDim), s.shifts), 14, Palette.TextDim, TextAlignmentOptions.TopRight);
            perfect.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -38), new Vector2(-30, -16));

            // free shifts: two halves
            FreeSlot(t, "freeNight", L.T("Night shift"), 0f);
            FreeSlot(t, "freeDay", L.T("Day shift"), 0.5f);

            // career nights: Mon..Sun with mini stars
            for (int i = 0; i < Campaign.Nights; i++)
            {
                var e = Best("career" + (i + 1));
                float x = 30 + i * 72;
                var l = UIKit.Text(t, Campaign.DayShort(i + 1) + (e != null && e.stars >= 0 ? $" <color={UIKit.Hex(Palette.Text)}>{e.avg:0.0}</color>" : ""), 12, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                l.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -94), new Vector2(70, 18));
                var st = CampaignUI.Stars(t, e != null ? Mathf.Max(0, e.stars) : 0, 13, 2);
                st.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -114), new Vector2(45, 14));
                if (e == null) foreach (var img in st.GetComponentsInChildren<Image>()) img.color = Palette.A(Palette.PanelLine, 0.6f);
            }

            // achievements
            int have = 0;
            foreach (var a in Achievements) if (Has(a.id)) have++;
            var ak = UIKit.Text(t, L.T("ACHIEVEMENTS") + $"  <color={UIKit.Hex(Palette.Text)}>{have} / {Achievements.Length}</color>", 12, Palette.Cyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            ak.characterSpacing = 4;
            ak.rectTransform.At(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, -152), new Vector2(190, 26));
            for (int i = 0; i < Achievements.Length; i++)
            {
                var a = Achievements[i];
                var chip = CampaignUI.BadgeChip(t, a, Has(a.id), 28, false);
                chip.At(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(232 + i * 37, -138), new Vector2(30, 30));
            }
            BadgeDef next = null;
            foreach (var a in Achievements) if (!Has(a.id)) { next = a; break; }
            var nx = UIKit.Text(t, next != null
                    ? L.F("Next: <color={0}>{1}</color>  <color={2}>{3}</color>", UIKit.Hex(Palette.Text), L.T(next.name), UIKit.Hex(Palette.TextDim), L.T(next.desc))
                    : $"<color={UIKit.Hex(Palette.Good)}>{L.T("Every achievement unlocked.")}</color>", 12, Palette.TextDim, TextAlignmentOptions.TopLeft);
            nx.textWrappingMode = TextWrappingModes.NoWrap;
            nx.overflowMode = TextOverflowModes.Ellipsis;
            nx.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -194), new Vector2(-30, -174));
            return rt;
        }

        static void FreeSlot(Transform t, string slot, string label, float x0)
        {
            var e = Best(slot);
            var node = UIKit.Node(label, t).Place(new Vector2(x0, 1), new Vector2(x0 + 0.5f, 1), new Vector2(30, -80), new Vector2(-10, -46));
            var l = UIKit.Text(node, label, 16, Palette.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            l.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            if (e == null || e.stars < 0)
            {
                var n = UIKit.Text(node, L.T("not played yet"), 13, Palette.TextDim, TextAlignmentOptions.MidlineRight);
                n.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
                return;
            }
            var st = CampaignUI.Stars(node, e.stars, 16, 2);
            st.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112, 0), new Vector2(54, 16));
            var sc = UIKit.Text(node, $"{e.avg:0.0}" + (e.perfect > 0 ? $"  <color={UIKit.Hex(Palette.Accent)}>P</color>" : ""), 16, Palette.Accent, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            sc.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        }
    }

    // ====================================================================== LIVE TRACKER + TOASTS

    /// <summary>Per-shift watcher created by <see cref="Records.Install"/>. Lives in the scene, dies with it.</summary>
    public class RecordsTracker : MonoBehaviour
    {
        [NonSerialized] public ShiftSim sim;
        [NonSerialized] public Transform canvas;

        public float MaxBellWait { get; private set; }
        public int bellsRung;
        public float trolleyAt = -1f;
        public readonly List<string> unlockedTonight = new List<string>();

        // NEWS 5+: when it was first seen and when the doctor was first called
        readonly Dictionary<Patient, float> highNewsAt = new Dictionary<Patient, float>();
        readonly Dictionary<Patient, float> calledAt = new Dictionary<Patient, float>();
        readonly Dictionary<Patient, float> ringingSince = new Dictionary<Patient, float>();
        readonly Queue<BadgeDef> toasts = new Queue<BadgeDef>();
        bool showing;
        float nextLiveCheck;

        void Update()
        {
            if (sim == null) return;
            float now = sim.minute;

            foreach (var p in sim.patients)
            {
                // call bells: longest wait, ringing ones included
                if (p.callBell && p.Active)
                {
                    if (!ringingSince.ContainsKey(p)) { ringingSince[p] = p.callBellSince; bellsRung++; }
                    MaxBellWait = Mathf.Max(MaxBellWait, now - p.callBellSince);
                }
                else ringingSince.Remove(p);

                // NEWS 5+ seen on the chart (from 23:00 on; DNACPR patients are not escalated for treatment)
                if (p.hasObs && p.lastObsMin >= 0f && p.observedNews >= 5 && !p.dnacpr && !highNewsAt.ContainsKey(p))
                    highNewsAt[p] = p.lastObsMin;
                if (p.doctorRequested && !calledAt.ContainsKey(p)) calledAt[p] = now;
            }
            if (trolleyAt < 0f && sim.flags.Contains("trolleyChecked")) trolleyAt = now;

            if (Time.unscaledTime >= nextLiveCheck)
            {
                nextLiveCheck = Time.unscaledTime + 1f;
                Records.CheckLive(sim, this);
            }
        }

        /// <summary>At least one NEWS 5+ seen, and the doctor was called within 30 minutes of each (or before it).</summary>
        public bool EarlyCallerOk(ShiftSim s)
        {
            if (highNewsAt.Count == 0) return false;
            foreach (var f in s.flags) if (f.StartsWith("delayed", StringComparison.Ordinal)) return false;
            foreach (var kv in highNewsAt)
            {
                if (!calledAt.TryGetValue(kv.Key, out float c)) return false;
                if (c - kv.Value > Records.EarlyCallLimit) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ toast

        public void Toast(BadgeDef a)
        {
            if (a == null) return;
            if (!unlockedTonight.Contains(a.id)) unlockedTonight.Add(a.id);
            toasts.Enqueue(a);
            if (!showing) StartCoroutine(ShowToasts());
        }

        IEnumerator ShowToasts()
        {
            showing = true;
            while (toasts.Count > 0)
            {
                var a = toasts.Dequeue();
                if (canvas) yield return ShowOne(a);
            }
            showing = false;
        }

        IEnumerator ShowOne(BadgeDef a)
        {
            sim?.Play("choose");
            var card = UIKit.Card(canvas, "Achievement toast", Palette.A(Palette.Panel, 0.96f), Palette.A(a.tint, 0.7f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(520, 104));   // bottom centre: clear of the report title and the clock
            foreach (var img in outer.GetComponentsInChildren<Image>()) img.raycastTarget = false;
            var g = outer.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            g.interactable = false;
            g.alpha = 0f;

            var chip = CampaignUI.BadgeChip(card.transform, a, true, 52, false);
            chip.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 26), new Vector2(52, 52));
            var k = UIKit.Text(card.transform, L.T("ACHIEVEMENT UNLOCKED"), 12, a.tint, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            k.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(92, -30), new Vector2(-16, -12));
            var n = UIKit.Text(card.transform, L.T(a.name), 22, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            n.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(92, -58), new Vector2(-16, -28));
            var d = UIKit.Text(card.transform, L.T(a.desc), 13, Palette.TextDim, TextAlignmentOptions.TopLeft);
            d.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(92, 8), new Vector2(-16, -60));

            StartCoroutine(UIKit.Fade(g, 0, 1, 0.35f));
            StartCoroutine(UIKit.Slide(outer, new Vector2(0, -92), new Vector2(0, -132), 0.45f));
            float t = 0f;
            while (t < 4.2f)
            {
                if (!outer) yield break;
                outer.SetAsLastSibling();   // stay above a report or menu that opens meanwhile
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!outer) yield break;
            yield return UIKit.Fade(g, 1, 0, 0.5f);
            if (outer) Destroy(outer.gameObject);
        }
    }
}
