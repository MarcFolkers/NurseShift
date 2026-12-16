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
    /// The medication round minigame. Twice a shift (02:00 and 06:00 on a night shift) medicines are due:
    /// the player is prompted through the Pacer, or starts it from the drug cupboard. For 3-5 patients the
    /// overlay shows the wristband, the drug chart line and a tray of 3 items. Give the right one, or stop
    /// and flag the problem (allergy clash, tenfold dose, drug on hold, wrong patient's chart).
    /// Time stands still while it is open; afterwards the charge nurse is busy for a few game minutes.
    /// Keyboard: 1-9 pick, F flag, Enter/Space continue, Esc back / hand the rest to a colleague.
    /// Runs before GameBootstrap so its keys are not also used to pause or to open the board.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class MedRound : MonoBehaviour
    {
        public static MedRound Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.root != null;

        public const string PacerId = "medround";
        /// <summary>Game minutes after shift start at which a round is due (02:00 and 06:00 on a night shift).</summary>
        public static readonly float[] DueMinutes = { 180f, 420f };
        const float Window = 50f;      // minutes after the due time before a colleague does it instead
        const float EarlyStart = 45f;  // the round can be started from the cupboard this early

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        public enum Problem { None, Allergy, Dose, OnHold, WrongPatient }
        enum Phase { Choose, Reason, Feedback, Summary }
        enum Verdict { Right, Partial, Missed }

        class Med
        {
            public string drug, dose, route;
            public Med(string drug, string dose, string route) { this.drug = drug; this.dose = dose; this.route = route; }
            public string Line => L.T(drug) + " " + DoseText(dose);
            public string Drug => L.T(drug);
            public string Route => L.T(route);
            public bool Same(Med o) => o != null && o.drug == drug && o.dose == dose && o.route == route;
        }

        class Step
        {
            public Patient p;
            public Problem problem;
            public string wristName, wristDob, wristNo, allergy;
            public string chartName, chartDob, chartNo, note;
            public Med chart, sensible;
            public List<Med> tray = new List<Med>();
            public string why;
            public bool resolved;
            public Verdict verdict;
            public string head;
        }

        // ------------------------------------------------------------------ state

        ShiftSim sim;
        GameBootstrap g;
        Transform canvas;
        RectTransform root, stage, bottom;
        TextMeshProUGUI titleText;
        RectTransform pips;
        readonly List<Step> steps = new List<Step>();
        readonly List<Button> trayButtons = new List<Button>();
        readonly List<Action> keys = new List<Action>();
        Action enter, esc;
        int index, slot = -1, promptSlot = -1;
        Phase phase;
        float readyAt, pollTimer;
        bool promptShown, promptHandled, ownsModal, enoxHoldShown;
        PlayerController frozen;
        readonly bool[] done = new bool[2];
        readonly float[] snoozeUntil = new float[2];
        readonly Dictionary<Patient, string> allergies = new Dictionary<Patient, string>();
        readonly System.Random rng = new System.Random();

        /// <summary>Totals for the morning report.</summary>
        public int roundsDone, checkedCount, rightFirstTime, caught, missed;

        static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        public static MedRound Install(GameBootstrap g, ShiftSim sim, Transform canvas)
        {
            var m = canvas.gameObject.AddComponent<MedRound>();
            m.g = g;
            m.sim = sim;
            m.canvas = canvas;
            Instance = m;
            return m;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnDisable()
        {
            if (frozen) { frozen.enabled = true; frozen = null; }
        }

        ActionMenu Menu => canvas ? canvas.GetComponent<ActionMenu>() : null;

        static string Hex(Color c) => UIKit.Hex(c);

        /// <summary>Dose text for display (decimal comma and Dutch units in Dutch mode).</summary>
        static string DoseText(string d)
        {
            if (d == null || !L.NL) return d;
            return d.Replace('.', ',').Replace("micrograms", "microgram").Replace("tablets", "tabletten").Replace("units", "IE");
        }

        // ================================================================== scheduling

        /// <summary>The round that can be done now (started early from the cupboard, or due), or -1.</summary>
        int DueSlot()
        {
            if (sim == null) return -1;
            for (int i = 0; i < DueMinutes.Length; i++)
                if (!done[i] && sim.minute >= DueMinutes[i] - EarlyStart && sim.minute <= DueMinutes[i] + Window) return i;
            return -1;
        }

        int ActiveCount() => sim.patients.Count(p => p.Active && !p.inArrest);

        Staff Colleague()
        {
            return sim.staff.Where(s => s != sim.Charge && s.present && (s.role == Role.Nurse || s.role == Role.Agency))
                .OrderByDescending(s => s.Available).FirstOrDefault();
        }

        void Update()
        {
            if (sim == null) return;
            if (IsOpen)
            {
                sim.modalOpen = true;
                HandleKeys();
                return;
            }
            if (promptShown)
            {
                var menu = Menu;
                if (menu == null || !menu.Open)
                {
                    promptShown = false;
                    if (!promptHandled) Snooze();   // closed with Esc: ask again a little later
                }
                return;
            }

            pollTimer -= Time.unscaledDeltaTime;
            if (pollTimer > 0f) return;
            pollTimer = 0.5f;
            if (g == null || !g.Started || sim.ended) return;

            for (int i = 0; i < DueMinutes.Length; i++)
                if (!done[i] && sim.minute > DueMinutes[i] + Window) Expire(i);

            int s = DueSlot();
            if (s < 0 || sim.minute < DueMinutes[s] || sim.minute < snoozeUntil[s]) return;
            if (g.UiOpen || sim.Charge.Busy || ActiveCount() == 0) return;
            // a scheduled duty, not a random event: it may come a little sooner after the last paced event
            if (!Pacer.TryStart(sim, PacerId, -GameDifficulty.EventGap * 0.5f)) return;
            Prompt(s);
        }

        void Prompt(int s)
        {
            var menu = Menu;
            if (menu == null) { Pacer.Finish(PacerId); return; }
            promptSlot = s;
            string when = ShiftSim.Clock(DueMinutes[s]);
            var nurse = Colleague();
            int n = RoundSize(ActiveCount());
            var items = new List<ActionMenu.Item>
            {
                new ActionMenu.Item
                {
                    label = L.T("Do the round yourself"),
                    hint = L.F("{0} patients  ·  about {1} min  ·  wristband, chart, tray", n, Mathf.RoundToInt(MinutesFor(n))),
                    act = () => { promptHandled = true; Open(s); }
                }
            };
            if (nurse != null)
                items.Add(new ActionMenu.Item
                {
                    label = L.F("Ask {0} to do it", nurse.name),
                    hint = nurse.Available ? L.F("{0} is free  ·  15 min of their time", nurse.name) : L.F("{0} is busy ({1})", nurse.name, nurse.task.label),
                    enabled = nurse.Available,
                    act = () => { promptHandled = true; Delegate(s, nurse); }
                });
            items.Add(new ActionMenu.Item { label = L.T("In 15 minutes"), hint = L.T("Or start it from the drug cupboard in the medication room"), act = () => { promptHandled = true; Snooze(); } });

            promptShown = true;
            promptHandled = false;
            sim.Say(L.F("{0} medicines are due", when), Palette.Accent);   // also stops a wait at the station
            menu.Show(canvas, L.F("Medication round  ·  {0}", when), L.T("Medicines are due"),
                L.T("The drug trolley is ready. Every dose is a check: right patient, right drug, right dose, right route, right time."),
                items, Palette.High);
        }

        void Snooze()
        {
            int s = promptSlot >= 0 ? promptSlot : DueSlot();
            if (s >= 0) snoozeUntil[s] = sim.minute + 15f;
            Pacer.Finish(PacerId);
        }

        void Delegate(int s, Staff nurse)
        {
            done[s] = true;
            sim.Occupy(nurse, 15f, L.T("Medication round"));
            sim.Say(L.F("{0} takes the {1} medication round", nurse.name, ShiftSim.Clock(DueMinutes[s])), Palette.Cyan);
            sim.Log(L.F("{0}  {1} did the {2} medication round.", sim.Now, nurse.name, ShiftSim.Clock(DueMinutes[s])), Palette.Calm);
            Pacer.Finish(PacerId);
        }

        void Expire(int i)
        {
            done[i] = true;
            string when = ShiftSim.Clock(DueMinutes[i]);
            var nurse = Colleague();
            if (nurse != null)
            {
                sim.Occupy(nurse, 15f, L.T("Medication round"));
                sim.Log(L.F("{0}  {1} did the {2} medication round for you.", sim.Now, nurse.name, when), Palette.Calm);
                sim.Say(L.F("{0} did the {1} medication round", nurse.name, when), Palette.TextDim);
            }
            else sim.Log(L.F("{0}  The {1} medicines went out late.", sim.Now, when), Palette.Warn);
            if (Pacer.Active == PacerId && !promptShown) Pacer.Finish(PacerId);
        }

        // ================================================================== drug cupboard

        string CupboardBlock()
        {
            if (IsOpen) return L.T("You are already doing the round");
            if (sim.ended) return L.T("The shift is over");
            int s = DueSlot();
            if (s < 0)
            {
                for (int i = 0; i < DueMinutes.Length; i++)
                    if (!done[i] && sim.minute < DueMinutes[i]) return L.F("Next round due at {0}", ShiftSim.Clock(DueMinutes[i]));
                return L.T("This shift's medication rounds are done");
            }
            if (sim.Charge.Busy) return L.F("You are busy ({0})", sim.Charge.task.label);
            if (ActiveCount() == 0) return L.T("No patients need medicines");
            return null;
        }

        /// <summary>Menu item for the drug cupboard (null before Install).</summary>
        public static ActionMenu.Item CupboardItem(ShiftSim sim)
        {
            var m = Instance;
            if (m == null || m.sim == null) return null;
            string why = m.CupboardBlock();
            int s = m.DueSlot();
            return new ActionMenu.Item
            {
                label = s >= 0 ? L.F("Medication round ({0} medicines)", ShiftSim.Clock(DueMinutes[s])) : L.T("Medication round"),
                hint = why ?? L.F("{0} patients  ·  check wristband, chart and tray", RoundSize(m.ActiveCount())),
                enabled = why == null,
                act = () => m.Begin()
            };
        }

        /// <summary>Starts the round now (e.g. from the drug cupboard). False if it cannot start.</summary>
        public bool Begin()
        {
            string why = CupboardBlock();
            if (why != null) { sim.Say(why, Palette.TextDim); sim.Play("deny"); return false; }
            Open(DueSlot());
            return IsOpen;
        }

        static int RoundSize(int active) => active >= 7 ? 5 : Mathf.Min(4, active);
        static float MinutesFor(int n) => Mathf.Max(4f, 2f + n * 2.5f);

        // ================================================================== content

        static int NameHash(string s)
        {
            int h = 17;
            if (s != null) foreach (char c in s) h = (h * 31 + c) & 0x7fffffff;
            return h;
        }

        static string Dob(Patient p, int shift)
        {
            int h = NameHash(p.name);
            int day = 1 + (h + shift * 5) % 28;
            int month = (h / 28 + shift * 4) % 12;
            int year = DateTime.Now.Year - Mathf.Max(18, p.age) - (month > DateTime.Now.Month - 1 ? 1 : 0) - shift;
            return day.ToString("00") + " " + L.T(Months[month]) + " " + year;
        }

        static string HospNo(Patient p, int salt)
        {
            int h = NameHash(p.name + salt);
            return "NS " + (100000 + h % 900000);
        }

        static string SimilarName(Patient p)
        {
            string sur = string.IsNullOrEmpty(p.shortName) ? p.name : p.shortName;
            char[] c = sur.ToCharArray();
            for (int i = 1; i < c.Length; i++)
            {
                char lo = char.ToLowerInvariant(c[i]);
                int v = "aeiou".IndexOf(lo);
                if (v < 0) continue;
                char swap = "eaeao"[v];
                c[i] = char.IsUpper(c[i]) ? char.ToUpperInvariant(swap) : swap;
                break;
            }
            string alt = new string(c);
            if (alt == sur) alt = sur + "e";
            return p.name.Contains(sur) ? p.name.Replace(sur, alt) : p.name + " " + alt;
        }

        static bool AllergyCapable(Condition c) => c == Condition.Sepsis || c == Condition.HipDelirium || c == Condition.ChestPain;

        static string AllergenFor(Condition c)
        {
            switch (c)
            {
                case Condition.Sepsis: return "Penicillin";
                case Condition.HipDelirium: return "Codeine";
                case Condition.ChestPain: return "Aspirin";
                default: return null;
            }
        }

        /// <summary>The usual medicine at this time, two look-alike distractors and the tenfold dose.</summary>
        static void MedsFor(Condition c, bool allergic, out Med normal, out Med[] distract, out string tenfold)
        {
            switch (c)
            {
                case Condition.Sepsis:
                    if (allergic)
                    {
                        normal = new Med("Clarithromycin", "500 mg", "IV infusion");
                        distract = new[] { new Med("Clarithromycin", "500 mg", "oral tablet"), new Med("Co-amoxiclav", "1.2 g", "IV injection") };
                        tenfold = "5 g";
                    }
                    else
                    {
                        normal = new Med("Co-amoxiclav", "1.2 g", "IV injection");
                        distract = new[] { new Med("Co-amoxiclav", "625 mg", "oral tablet"), new Med("Ceftriaxone", "2 g", "IV injection") };
                        tenfold = "12 g";
                    }
                    return;
                case Condition.GIBleed:
                    normal = new Med("Omeprazole", "40 mg", "IV injection");
                    distract = new[] { new Med("Omeprazole", "20 mg", "oral capsule"), new Med("Ondansetron", "4 mg", "IV injection") };
                    tenfold = "400 mg";
                    return;
                case Condition.HipDelirium:
                    normal = new Med("Paracetamol", "1 g", "oral tablets");
                    distract = new[] { new Med("Paracetamol", "500 mg", "oral tablet"), new Med("Zopiclone", "7.5 mg", "oral tablet") };
                    tenfold = "10 g";
                    return;
                case Condition.COPD:
                    normal = new Med("Salbutamol", "5 mg", "nebuliser, air-driven");
                    distract = new[] { new Med("Salbutamol", "5 mg", "nebuliser, oxygen 8 L/min"), new Med("Salbutamol", "100 micrograms", "inhaler") };
                    tenfold = "50 mg";
                    return;
                case Condition.HeartFailure:
                    normal = new Med("Furosemide", "40 mg", "IV injection");
                    distract = new[] { new Med("Furosemide", "40 mg", "oral tablet"), new Med("Spironolactone", "25 mg", "oral tablet") };
                    tenfold = "400 mg";
                    return;
                case Condition.Palliative:
                    normal = new Med("Morphine", "2.5 mg", "subcutaneous");
                    distract = new[] { new Med("Morphine", "10 mg", "subcutaneous"), new Med("Midazolam", "2.5 mg", "subcutaneous") };
                    tenfold = "25 mg";
                    return;
                case Condition.ChestPain:
                    if (allergic)
                    {
                        normal = new Med("Clopidogrel", "75 mg", "oral tablet");
                        distract = new[] { new Med("Clopidogrel", "300 mg", "oral tablets"), new Med("Aspirin", "75 mg", "oral tablet") };
                        tenfold = "750 mg";
                    }
                    else
                    {
                        normal = new Med("Aspirin", "75 mg", "oral tablet");
                        distract = new[] { new Med("Aspirin", "300 mg", "dispersible tablet"), new Med("GTN spray", "400 micrograms", "under the tongue") };
                        tenfold = "750 mg";
                    }
                    return;
                default:
                    normal = new Med("Paracetamol", "1 g", "oral tablets");
                    distract = new[] { new Med("Paracetamol", "500 mg", "oral tablet"), new Med("Ibuprofen", "400 mg", "oral tablet") };
                    tenfold = "10 g";
                    return;
            }
        }

        /// <summary>An allergy clash: the charted drug, why it clashes, and two other tray items.</summary>
        static void ClashFor(Condition c, out Med clash, out string reason, out Med[] others)
        {
            switch (c)
            {
                case Condition.Sepsis:
                    clash = new Med("Co-amoxiclav", "1.2 g", "IV injection");
                    reason = L.T("Co-amoxiclav contains amoxicillin, a penicillin");
                    others = new[] { new Med("Clarithromycin", "500 mg", "IV infusion"), new Med("Paracetamol", "1 g", "IV infusion") };
                    return;
                case Condition.HipDelirium:
                    clash = new Med("Co-codamol 30/500", "2 tablets", "oral");
                    reason = L.T("Co-codamol is codeine plus paracetamol");
                    others = new[] { new Med("Paracetamol", "1 g", "oral tablets"), new Med("Ibuprofen", "400 mg", "oral tablet") };
                    return;
                default:
                    clash = new Med("Aspirin", "75 mg", "oral tablet");
                    reason = L.T("it is the very drug on the wristband");
                    others = new[] { new Med("Clopidogrel", "75 mg", "oral tablet"), new Med("Atenolol", "50 mg", "oral tablet") };
                    return;
            }
        }

        static bool Clashes(string allergy, Med m)
        {
            if (allergy == null || m == null) return false;
            if (allergy == "Penicillin") return m.drug.StartsWith("Co-amox") || m.drug.Contains("amoxicillin");
            if (allergy == "Codeine") return m.drug.StartsWith("Co-codamol") || m.drug.Contains("Codeine");
            if (allergy == "Aspirin") return m.drug.StartsWith("Aspirin");
            return false;
        }

        void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        void BuildSteps()
        {
            steps.Clear();
            var pool = sim.patients.Where(p => p.Active && !p.inArrest).ToList();
            if (pool.Count == 0) return;
            Shuffle(pool);
            var gi = pool.FirstOrDefault(p => p.condition == Condition.GIBleed);
            if (gi != null && !enoxHoldShown) { pool.Remove(gi); pool.Insert(0, gi); }
            var chosen = pool.Take(RoundSize(pool.Count)).OrderBy(p => p.bedIndex).ToList();

            var problems = new Problem[chosen.Count];
            int errors = chosen.Count <= 2 ? 1 : 2;
            int giIndex = gi != null ? chosen.IndexOf(gi) : -1;
            if (giIndex >= 0 && !enoxHoldShown) { problems[giIndex] = Problem.OnHold; enoxHoldShown = true; errors--; }

            var order = Enumerable.Range(0, chosen.Count).ToList();
            Shuffle(order);
            var used = new HashSet<Problem>();
            foreach (int i in order)
            {
                if (errors <= 0) break;
                if (problems[i] != Problem.None) continue;
                var p = chosen[i];
                var options = new List<Problem> { Problem.Dose, Problem.WrongPatient };
                if (AllergyCapable(p.condition)) { options.Add(Problem.Allergy); options.Add(Problem.Allergy); }
                var fresh = options.Where(o => !used.Contains(o)).ToList();
                var pick = (fresh.Count > 0 ? fresh : options)[rng.Next((fresh.Count > 0 ? fresh : options).Count)];
                problems[i] = pick;
                used.Add(pick);
                errors--;
            }

            for (int i = 0; i < chosen.Count; i++) steps.Add(MakeStep(chosen[i], problems[i]));
        }

        Step MakeStep(Patient p, Problem problem)
        {
            if (problem == Problem.Allergy && !allergies.ContainsKey(p)) allergies[p] = AllergenFor(p.condition);
            var st = new Step { p = p, problem = problem };
            st.wristName = p.name;
            st.wristDob = Dob(p, 0);
            st.wristNo = HospNo(p, 0);
            allergies.TryGetValue(p, out st.allergy);
            st.chartName = st.wristName; st.chartDob = st.wristDob; st.chartNo = st.wristNo;
            MedsFor(p.condition, st.allergy != null, out var normal, out var distract, out var tenfold);

            switch (problem)
            {
                case Problem.Allergy:
                    ClashFor(p.condition, out var clash, out var reason, out var others);
                    st.chart = clash;
                    st.tray.Add(clash); st.tray.AddRange(others);
                    st.why = L.F("The wristband says <b>{0} allergy</b>, and {1}. Hold it, tell the doctor and get an alternative prescribed.", L.T(st.allergy).ToLower(), reason);
                    break;
                case Problem.Dose:
                    st.chart = new Med(normal.drug, tenfold, normal.route);
                    st.sensible = normal;
                    st.tray.Add(normal); st.tray.AddRange(distract);
                    st.why = L.F("{0} <b>{1}</b> is ten times the usual {2}: a slipped decimal point. Don't give it and don't fix it in your head - the doctor rewrites the chart.", normal.Drug, DoseText(tenfold), DoseText(normal.dose));
                    break;
                case Problem.OnHold:
                    st.chart = new Med("Enoxaparin", L.NL ? "2850 IE" : "40 mg", "subcutaneous");   // NL: nadroparine (Fraxiparine) prophylactic dose
                    st.tray.Add(st.chart);
                    st.tray.Add(new Med("Omeprazole", "40 mg", "IV injection"));
                    st.tray.Add(new Med("Heparin", "5000 units", "subcutaneous"));
                    st.why = L.F("{0} is bleeding. Enoxaparin thins the blood: it was put <b>on hold</b> and the chart had not caught up. Hold it and get the chart corrected.", p.name);
                    if (p.notesKnown && !string.IsNullOrEmpty(p.handoverNote)) st.note = L.F("Your handover notes: {0}", p.handoverNote);
                    break;
                case Problem.WrongPatient:
                    st.chart = normal;
                    st.chartName = SimilarName(p);
                    st.chartDob = Dob(p, 3);
                    st.chartNo = HospNo(p, 1);
                    st.tray.Add(normal); st.tray.AddRange(distract);
                    st.why = L.F("The chart is for <b>{0}</b>, born {1}. The wristband says {2}, born {3}. Somebody else's chart: check name, date of birth and number every time.", st.chartName, st.chartDob, p.name, st.wristDob);
                    break;
                default:
                    st.chart = normal;
                    st.tray.Add(normal); st.tray.AddRange(distract);
                    st.why = p.female
                        ? L.F("Right patient, right drug, right dose, right route, right time. She gets her {0} on time.", normal.Drug.ToLower())
                        : L.F("Right patient, right drug, right dose, right route, right time. He gets his {0} on time.", normal.Drug.ToLower());
                    break;
            }
            Shuffle(st.tray);
            return st;
        }

        // ================================================================== open / close

        void Open(int s)
        {
            if (IsOpen || s < 0 || sim == null) { Pacer.Finish(PacerId); return; }
            slot = s;
            BuildSteps();
            if (steps.Count == 0) { Pacer.Finish(PacerId); return; }
            index = 0;

            root = UIKit.Node("Medication round", canvas).Fill();
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.82f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.High, 0.5f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1540, 900));
            var t = card.transform;

            var band = UIKit.Panel(t, "Band", Palette.A(Palette.High, 0.16f));
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -48), Vector2.zero);
            var k = UIKit.Text(band.transform, L.F("MEDICATION ROUND  ·  {0} MEDICINES", ShiftSim.Clock(DueMinutes[slot])), 16, Palette.High, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            k.rectTransform.Fill(); k.rectTransform.offsetMin = new Vector2(36, 0);
            var hint = UIKit.Text(band.transform, L.T("1-3  give     F  flag a problem     ESC  hand the rest over     time stands still"), 15, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            hint.rectTransform.Fill(); hint.rectTransform.offsetMax = new Vector2(-26, 0);

            titleText = UIKit.Text(t, "", 32, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            titleText.rectTransform.Place(new Vector2(0, 1), new Vector2(0.7f, 1), new Vector2(40, -112), new Vector2(0, -62));
            pips = UIKit.Node("Pips", t).Place(new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(-40, -70));

            stage = UIKit.Node("Stage", t).Place(Vector2.zero, Vector2.one, new Vector2(36, 26), new Vector2(-36, -128));

            ownsModal = true;
            sim.modalOpen = true;
            if (g != null && g.Player != null && g.Player.enabled) { frozen = g.Player; frozen.enabled = false; }
            sim.Play("open");
            StartCoroutine(UIKit.Fade(group, 0, 1, 0.2f));
            StartCoroutine(UIKit.Pop(outer, 0.3f, 0f, 0.96f));
            ShowStep();
        }

        void Close()
        {
            if (!root) return;
            Destroy(root.gameObject);
            root = null;
            stage = bottom = null;
            ActionMenu.closedFrame = Time.frameCount;   // the same Esc/Enter must not also pause or act elsewhere
            if (ownsModal)
            {
                ownsModal = false;
                var dm = FindAnyObjectByType<DilemmaModal>();
                if ((dm == null || !dm.Open) && !TelemetryOverlay.IsOpen) sim.modalOpen = false;
            }
            if (frozen) { frozen.enabled = true; frozen = null; }

            int resolved = steps.Count(s => s.resolved);
            int right = steps.Count(s => s.resolved && s.verdict == Verdict.Right);
            int caughtNow = steps.Count(s => s.resolved && s.verdict == Verdict.Right && s.problem != Problem.None);
            int missedNow = steps.Count(s => s.resolved && s.verdict == Verdict.Missed);
            string when = slot >= 0 ? ShiftSim.Clock(DueMinutes[slot]) : sim.Now;
            if (slot >= 0) done[slot] = true;
            roundsDone++;

            if (resolved < steps.Count)
            {
                var nurse = Colleague();
                if (nurse != null) sim.Occupy(nurse, 3f + (steps.Count - resolved) * 3f, L.T("Finishing the medication round"));
                sim.Log(L.F("{0}  You handed the rest of the {1} medication round to {2}.", sim.Now, when, nurse != null ? nurse.name : L.T("a colleague")), Palette.Calm);
            }
            if (resolved > 0)
            {
                string extra = caughtNow == 1 ? L.F(", {0} prescribing error caught", caughtNow) : caughtNow > 1 ? L.F(", {0} prescribing errors caught", caughtNow) : "";
                if (missedNow == 1) extra += L.F(", {0} near miss", missedNow);
                else if (missedNow > 1) extra += L.F(", {0} near misses", missedNow);
                sim.Log(L.F("{0}  {1} medication round: {2} of {3} patients right first time{4}.", sim.Now, when, right, resolved, extra), missedNow > 0 ? Palette.Warn : Palette.Good);
                if (resolved == steps.Count && right == steps.Count && steps.Count >= 3)
                {
                    sim.Integrity(2f);
                    sim.Say(L.T("A clean round: every check done, every error stopped."), Palette.Good);
                }
                sim.Occupy(sim.Charge, MinutesFor(resolved), L.T("Medication round"));
            }
            Pacer.Finish(PacerId);
            sim.Play("click");
        }

        // ================================================================== steps

        void Clear(RectTransform rt)
        {
            if (!rt) return;
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        void ResetKeys()
        {
            keys.Clear();
            enter = null;
            esc = null;
            readyAt = Time.unscaledTime + 0.25f;
        }

        static TextMeshProUGUI Label(Transform parent, string s, float size, Color c, float yTop, float yBottom, float padL = 0f, float padR = 0f,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal)
        {
            var t = UIKit.Text(parent, s, size, c, align, style);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(padL, yBottom), new Vector2(-padR, yTop));
            return t;
        }

        static RectTransform Column(Transform parent, float x0, float x1, float yTop, float yBottom)
            => UIKit.Node("Column", parent).Place(new Vector2(x0, 1), new Vector2(x1, 1), new Vector2(0, yBottom), new Vector2(0, yTop));

        static TextMeshProUGUI Kicker(Transform parent, string s, Color c)
        {
            var k = Label(parent, s, 15, c, 0, -24, 0, 0, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            return k;
        }

        void UpdatePips()
        {
            Clear(pips);
            float x = 0f;
            for (int i = steps.Count - 1; i >= 0; i--)
            {
                var s = steps[i];
                Color c = !s.resolved ? (i == index ? Palette.Text : Palette.PanelLine)
                    : s.verdict == Verdict.Right ? Palette.Good : s.verdict == Verdict.Partial ? Palette.Warn : Palette.High;
                var pip = UIKit.Panel(pips, "Pip", c, UIKit.Circle);
                pip.rectTransform.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-x, 0), new Vector2(18, 18));
                x += 28f;
            }
        }

        void ShowStep()
        {
            Clear(stage);
            trayButtons.Clear();
            var st = steps[index];
            var p = st.p;
            titleText.text = L.F("Patient {0} of {1}  <color={2}>·  Bed {3}  ·  {4} medicines</color>", index + 1, steps.Count, Hex(Palette.TextDim), p.bedIndex + 1, ShiftSim.Clock(DueMinutes[slot]));
            UpdatePips();

            // ---- wristband
            var wcol = Column(stage, 0f, 0.3f, 0, -380);
            Kicker(wcol, L.T("WRISTBAND"), Palette.TextDim);
            var band = UIKit.Panel(wcol, "Wristband", Palette.Linen);
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -276), new Vector2(0, -36));
            bool allergic = st.allergy != null;
            var strip = UIKit.Panel(band.transform, "Strip", allergic ? Palette.Critical : Palette.Calm, UIKit.RoundedSmall);
            strip.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(10, 12), new Vector2(26, -12));
            Color ink = Palette.Panel;
            Label(band.transform, st.wristName, 30, ink, -18, -60, 44, 16, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            Label(band.transform, L.F("Born  <b>{0}</b>\nHospital no.  <b>{1}</b>", st.wristDob, st.wristNo), 21, Palette.A(ink, 0.85f), -70, -140, 44, 16);
            var allergyBox = UIKit.Panel(band.transform, "Allergy", allergic ? Palette.Critical : Palette.A(Palette.Calm, 0.35f), UIKit.RoundedSmall);
            allergyBox.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(44, 16), new Vector2(-16, 70));
            var at = UIKit.Text(allergyBox.transform, allergic ? L.F("ALLERGY:  {0}", L.T(st.allergy).ToUpper()) : L.T("No known drug allergies"), 20, allergic ? Palette.Text : ink, TextAlignmentOptions.Center, FontStyles.Bold);
            at.rectTransform.Fill(4f);
            Label(wcol, L.T("Read it on the patient, not on the chart."), 16, Palette.TextDim, -290, -340);

            // ---- drug chart
            var ccol = Column(stage, 0.33f, 0.64f, 0, -380);
            Kicker(ccol, L.T("DRUG CHART"), Palette.TextDim);
            var chart = UIKit.Panel(ccol, "Chart", Palette.PanelRaised);
            chart.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -380), new Vector2(0, -36));
            var ct = chart.transform;
            Label(ct, L.F("<b>{0}</b>\nBorn {1}  ·  {2}", st.chartName, st.chartDob, st.chartNo), 19, Palette.A(Palette.Text, 0.85f), -16, -70, 24, 20);
            string chartAllergy = st.problem == Problem.Allergy ? L.T("not recorded") : (st.allergy != null ? L.T(st.allergy) : L.T("none known"));
            Label(ct, L.F("<color={0}>{1}  ·  allergies: {2}</color>", Hex(Palette.TextDim), p.diagnosis, chartAllergy), 16, Palette.TextDim, -76, -120, 24, 20);
            var line = UIKit.Panel(ct, "Line", Palette.A(Palette.High, 0.10f), UIKit.RoundedSmall);
            line.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -264), new Vector2(-14, -126));
            Label(line.transform, st.chart.Drug, 32, Palette.Text, -12, -54, 16, 12, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            Label(line.transform,
                L.F("<color={0}>Dose</color>  <b>{1}</b>     <color={0}>Route</color>  <b>{2}</b>\n<color={0}>Time</color>  <b>{3}</b>     <color={0}>Signed</color>  Dr. Kemal",
                    Hex(Palette.TextDim), DoseText(st.chart.dose), st.chart.Route, ShiftSim.Clock(DueMinutes[slot])),
                19, Palette.Text, -60, -134, 16, 12);
            if (!string.IsNullOrEmpty(st.note))
                Label(ct, st.note, 16, Palette.Accent, -274, -336, 24, 20);

            // ---- tray
            var tcol = Column(stage, 0.67f, 1f, 0, -380);
            Kicker(tcol, L.T("TRAY  ·  WHAT WILL YOU GIVE?"), Palette.TextDim);
            for (int i = 0; i < st.tray.Count; i++)
            {
                int ii = i;
                var m = st.tray[i];
                var b = CampaignUI.KeyBtn(tcol, i + 1, $"{m.Line}\n<size=75%><color={Hex(Palette.TextDim)}>{m.Route}</color></size>", false, () => PickTray(ii), 0, 0, 22);
                ((RectTransform)b.transform).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -36 - (i + 1) * 98f + 12f), new Vector2(0, -36 - i * 98f));
                trayButtons.Add(b);
                StartCoroutine(UIKit.Pop(b.transform, 0.28f, 0.04f + i * 0.04f, 0.94f));
            }

            bottom = UIKit.Node("Bottom", stage).Place(Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -400));
            ShowChoose();
        }

        void ShowChoose()
        {
            phase = Phase.Choose;
            Clear(bottom);
            ResetKeys();
            foreach (var b in trayButtons) if (b) b.interactable = true;
            var st = steps[index];
            for (int i = 0; i < st.tray.Count; i++) { int ii = i; keys.Add(() => PickTray(ii)); }
            keys.Add(StartFlag);

            var tip = UIKit.Text(bottom, L.F("<b>The five rights</b>   patient  ·  drug  ·  dose  ·  route  ·  time\n" +
                "<color={0}>Compare the wristband with the chart, then the chart with the tray. If anything does not fit, stop.</color>", Hex(Palette.TextDim)),
                20, Palette.Text, TextAlignmentOptions.TopLeft);
            tip.lineSpacing = 8;
            tip.rectTransform.Place(new Vector2(0, 1), new Vector2(0.62f, 1), new Vector2(0, -110), new Vector2(0, -10));

            var flag = CampaignUI.KeyBtn(bottom, st.tray.Count + 1, L.T("Something is wrong: stop and flag  (F)"), false, StartFlag, 0, 0, 21);
            ((RectTransform)flag.transform).Place(new Vector2(0.67f, 1), new Vector2(1, 1), new Vector2(0, -96), new Vector2(0, -10));
            flag.GetComponent<Image>().color = Palette.A(Palette.Critical, 0.35f);

            var esc2 = UIKit.Text(bottom, L.T("Esc: hand the rest of the round to a colleague"), 16, Palette.TextDim, TextAlignmentOptions.BottomLeft);
            esc2.rectTransform.Place(Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 30));
            esc = Close;
        }

        void StartFlag()
        {
            if (phase != Phase.Choose) return;
            phase = Phase.Reason;
            Clear(bottom);
            ResetKeys();
            foreach (var b in trayButtons) if (b) b.interactable = false;

            var q = UIKit.Text(bottom, L.T("What is wrong?"), 26, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            q.rectTransform.Place(new Vector2(0, 1), new Vector2(0.3f, 1), new Vector2(0, -60), new Vector2(0, -10));
            var back = UIKit.Text(bottom, L.T("Esc: back to the tray"), 16, Palette.TextDim, TextAlignmentOptions.TopLeft);
            back.rectTransform.Place(new Vector2(0, 1), new Vector2(0.3f, 1), new Vector2(0, -100), new Vector2(0, -64));

            var reasons = new (Problem pr, string label)[]
            {
                (Problem.Allergy, L.T("Allergy clash")),
                (Problem.Dose, L.T("The dose is wrong")),
                (Problem.OnHold, L.T("This drug should be on hold")),
                (Problem.WrongPatient, L.T("Wrong patient's chart")),
            };
            for (int i = 0; i < reasons.Length; i++)
            {
                var r = reasons[i];
                int c = i % 2, row = i / 2;
                var b = CampaignUI.KeyBtn(bottom, i + 1, r.label, false, () => PickReason(r.pr), 0, 0, 21);
                float x0 = 0.32f + c * 0.34f, x1 = x0 + 0.33f;
                ((RectTransform)b.transform).Place(new Vector2(x0, 1), new Vector2(x1, 1), new Vector2(0, -88 - row * 92f), new Vector2(0, -10 - row * 92f));
                StartCoroutine(UIKit.Pop(b.transform, 0.25f, 0.02f + i * 0.03f, 0.94f));
                keys.Add(() => PickReason(r.pr));
            }
            esc = ShowChoose;
            sim.Play("click");
        }

        // ================================================================== answers

        void PickTray(int i)
        {
            if (phase != Phase.Choose || IsBlocked()) return;
            var st = steps[index];
            var m = st.tray[i];
            if (st.problem == Problem.None)
            {
                if (m.Same(st.chart)) Resolve(st, Verdict.Right, L.T("Given safely"), st.why);
                else
                {
                    string d = L.F("You picked {0} ({1}); the chart says {2} ({3}).", m.Line, m.Route, st.chart.Line, st.chart.Route);
                    if (Clashes(st.allergy, m)) d += L.F(" And {0} clashes with the {1} allergy on the wristband.", m.Drug, L.T(st.allergy).ToLower());
                    Resolve(st, Verdict.Missed, L.T("Wrong item from the tray"), d + L.T(" Read the chart against the box, every time."));
                }
            }
            else if (st.problem == Problem.Dose && st.sensible != null && m.Same(st.sensible))
                Resolve(st, Verdict.Partial, L.T("Right instinct, wrong fix"),
                    L.F("You gave the usual dose instead of what was written. {0}", st.why));
            else
                Resolve(st, Verdict.Missed, L.T("This one should not have been given"), st.why);
        }

        void PickReason(Problem r)
        {
            if (phase != Phase.Reason || IsBlocked()) return;
            var st = steps[index];
            if (st.problem == Problem.None)
                Resolve(st, Verdict.Partial, L.T("Nothing wrong here"),
                    L.T("Right patient, drug, dose, route and time. Stopping to ask costs a minute and never hurts anyone - but this one was fine to give."));
            else if (r == st.problem)
                Resolve(st, Verdict.Right, L.T("Caught it"), st.why);
            else
                Resolve(st, Verdict.Partial, L.T("Right to stop"), L.F("Stopping was the right call, but look again: {0}", st.why));
        }

        bool IsBlocked() => Time.unscaledTime < readyAt;

        void Resolve(Step st, Verdict v, string head, string detail)
        {
            st.resolved = true;
            st.verdict = v;
            st.head = head;
            var p = st.p;
            checkedCount++;
            switch (v)
            {
                case Verdict.Right:
                    rightFirstTime++;
                    if (st.problem != Problem.None)
                    {
                        caught++;
                        sim.Integrity(2f);
                        p.comfort = Mathf.Min(100f, p.comfort + 2f);
                        if (st.problem == Problem.OnHold) sim.flags.Add("medRoundEnoxHeld");
                        sim.Say(L.F("Caught: {0} for {1}", ProblemName(st.problem), p.name), Palette.Good);
                        sim.Play("ping");
                    }
                    else
                    {
                        sim.Integrity(0.5f);
                        p.comfort = Mathf.Min(100f, p.comfort + 4f);
                        sim.Play("click");
                    }
                    break;
                case Verdict.Partial:
                    if (st.problem != Problem.None) sim.Integrity(0.5f);
                    sim.Play("click");
                    break;
                case Verdict.Missed:
                    missed++;
                    sim.nearMisses++;
                    sim.Integrity(-1.5f);
                    var buddy = Colleague();
                    string who = buddy != null ? buddy.name : L.T("the second checker");
                    sim.Log(L.F("{0}  Medication round: {1} for {2} - caught by {3} at the second check.", sim.Now, ProblemName(st.problem), p.name, who), Palette.Warn);
                    sim.Say(L.F("Near miss: {0} stopped it at the second check", who), Palette.Warn);
                    sim.Play("alert");
                    break;
            }
            ShowFeedback(st, v, head, detail);
        }

        static string ProblemName(Problem p)
        {
            switch (p)
            {
                case Problem.Allergy: return L.T("an allergy clash");
                case Problem.Dose: return L.T("a tenfold dose");
                case Problem.OnHold: return L.T("a drug that was on hold");
                case Problem.WrongPatient: return L.T("the wrong patient's chart");
                default: return L.T("the wrong item");
            }
        }

        void ShowFeedback(Step st, Verdict v, string head, string detail)
        {
            phase = Phase.Feedback;
            Clear(bottom);
            ResetKeys();
            readyAt = Time.unscaledTime + 0.35f;
            UpdatePips();

            // show what was right on the tray
            for (int i = 0; i < trayButtons.Count && i < st.tray.Count; i++)
            {
                var b = trayButtons[i];
                if (!b) continue;
                b.interactable = false;
                bool good = st.problem == Problem.None && st.tray[i].Same(st.chart);
                var img = b.GetComponent<Image>();
                if (img) img.color = good ? Palette.A(Palette.Good, 0.45f) : Palette.A(Palette.PanelRaised, 0.6f);
            }

            Color c = v == Verdict.Right ? Palette.Good : v == Verdict.Partial ? Palette.Warn : Palette.High;
            var panel = UIKit.Panel(bottom, "Verdict", Palette.A(c, 0.12f));
            panel.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -6));
            var stripe = UIKit.Panel(panel.transform, "Stripe", c, UIKit.RoundedSmall);
            stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(10, 14), new Vector2(18, -14));
            Label(panel.transform, head, 30, c, -18, -60, 40, 320, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            var d = Label(panel.transform, detail, 21, Palette.A(Palette.Text, 0.9f), -66, -260, 40, 320);
            d.lineSpacing = 6;

            bool last = index >= steps.Count - 1;
            var next = CampaignUI.KeyBtn(panel.transform, 0, last ? L.T("Finish the round  (Enter)") : L.T("Next patient  (Enter)"), true, Next, 0, 0, 21);
            ((RectTransform)next.transform).At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(280, 72));
            StartCoroutine(UIKit.Pop(panel.transform, 0.25f, 0f, 0.97f));
            enter = Next;
            esc = Next;
        }

        void Next()
        {
            if (phase != Phase.Feedback || IsBlocked()) return;
            index++;
            if (index >= steps.Count) ShowSummary();
            else ShowStep();
        }

        void ShowSummary()
        {
            phase = Phase.Summary;
            Clear(stage);
            ResetKeys();
            readyAt = Time.unscaledTime + 0.4f;
            trayButtons.Clear();
            bottom = null;
            UpdatePips();

            int right = steps.Count(s => s.verdict == Verdict.Right);
            int errs = steps.Count(s => s.problem != Problem.None);
            int caughtNow = steps.Count(s => s.verdict == Verdict.Right && s.problem != Problem.None);
            titleText.text = L.T("Round complete");
            Color c = right == steps.Count ? Palette.Good : right >= steps.Count - 1 ? Palette.Warn : Palette.High;

            var big = Label(stage, L.F("<color={0}>{1} of {2}</color> right first time", Hex(c), right, steps.Count), 48, Palette.Text, -10, -80, 0, 0, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            big.textWrappingMode = TextWrappingModes.NoWrap;
            Label(stage, errs == 1 ? L.F("{0} of {1} prescribing error stopped before it reached a patient.", caughtNow, errs)
                : errs > 1 ? L.F("{0} of {1} prescribing errors stopped before they reached a patient.", caughtNow, errs)
                : L.T("No errors on the charts tonight."),
                22, Palette.TextDim, -86, -124);

            float y = -150f;
            foreach (var s in steps)
            {
                Color vc = s.verdict == Verdict.Right ? Palette.Good : s.verdict == Verdict.Partial ? Palette.Warn : Palette.High;
                var row = UIKit.Panel(stage, "Row", Palette.A(Palette.PanelRaised, 0.8f));
                row.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 64), new Vector2(0, y));
                var dot = UIKit.Panel(row.transform, "Dot", vc, UIKit.Circle);
                dot.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(18, 18));
                var tx = UIKit.Text(row.transform,
                    L.F("<b>Bed {0}  {1}</b>   <color={2}>{3}  ·  {4}</color>", s.p.bedIndex + 1, s.p.name, Hex(Palette.TextDim), s.chart.Line, s.problem == Problem.None ? L.T("fine to give") : ProblemName(s.problem)),
                    20, Palette.Text, TextAlignmentOptions.MidlineLeft);
                tx.textWrappingMode = TextWrappingModes.NoWrap;
                tx.overflowMode = TextOverflowModes.Ellipsis;
                tx.rectTransform.Place(Vector2.zero, new Vector2(0.72f, 1), new Vector2(54, 0), Vector2.zero);
                var vt = UIKit.Text(row.transform, s.head ?? "", 19, vc, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
                vt.rectTransform.Place(new Vector2(0.72f, 0), Vector2.one, Vector2.zero, new Vector2(-20, 0));
                y -= 74f;
            }

            Label(stage, L.T("The second check by a colleague is a safety net, not the plan. Every stop you make protects someone who is asleep."),
                18, Palette.TextDim, y - 10, y - 60);

            var doneBtn = CampaignUI.KeyBtn(stage, 0, L.F("Back to the ward  (Enter)  ·  {0} min", Mathf.RoundToInt(MinutesFor(steps.Count))), true, Close, 0, 0, 21);
            ((RectTransform)doneBtn.transform).At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(420, 76));
            enter = Close;
            esc = Close;
            sim.Play(right == steps.Count ? "choose" : "ping");
        }

        // ================================================================== keys

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) ActionMenu.closedFrame = Time.frameCount;   // never also the pause menu
            if (Time.unscaledTime < readyAt) return;
            for (int k = 0; k < keys.Count && k < 9; k++)
            {
                if (keys[k] == null) continue;
                if (kb[Key.Digit1 + k].wasPressedThisFrame || kb[Key.Numpad1 + k].wasPressedThisFrame) { keys[k](); return; }
            }
            if (phase == Phase.Choose && kb.fKey.wasPressedThisFrame) { StartFlag(); return; }
            if (enter != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { enter(); return; }
            if (esc != null && kb.escapeKey.wasPressedThisFrame) esc();
        }

        // ================================================================== report

        /// <summary>Lines for the morning report (empty if no round was done personally).</summary>
        public static List<string> ReportLines()
        {
            var l = new List<string>();
            var m = Instance;
            if (m == null || m.checkedCount == 0) return l;
            l.Add(L.F("Medication rounds: {0} of {1} doses checked right first time.", m.rightFirstTime, m.checkedCount));
            if (m.caught == 1) l.Add(L.F("You stopped {0} prescribing error before it reached a patient.", m.caught));
            else if (m.caught > 1) l.Add(L.F("You stopped {0} prescribing errors before they reached a patient.", m.caught));
            if (m.missed == 1) l.Add(L.F("{0} medication near miss was only caught at the second check.", m.missed));
            else if (m.missed > 1) l.Add(L.F("{0} medication near misses were only caught at the second check.", m.missed));
            return l;
        }
    }
}
