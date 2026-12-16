using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NurseShift
{
    /// <summary>Learning mode for nursing students: short "Why it matters" notes after dilemmas and key clinical events.</summary>
    public static class LearnMode
    {
        const string Key = "NurseShift.LearnMode";
        static bool loaded, on;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; on = false; }

        public static bool On
        {
            get { if (!loaded) { on = PlayerPrefs.GetInt(Key, 0) == 1; loaded = true; } return on; }
            set { on = value; loaded = true; PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Title-screen pill "Learning mode: on/off". Suggested pos (1036, -412), right of the difficulty pill.</summary>
        public static GameObject BuildTitleToggle(RectTransform parent, Vector2 pos, Action<bool> changed = null)
        {
            return TitlePill.Make(parent, "Learning mode", pos, new Vector2(220, 60), L.T("LEARNING MODE  ·  change"),
                () => On ? L.T("On") + "  <size=70%><color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("teaching notes") + "</color></size>" : L.T("Off"),
                () => On ? Palette.Cyan : Palette.Stale,
                () => { On = !On; changed?.Invoke(On); });
        }
    }

    /// <summary>One teaching note: a title, two or three sentences, and where the guidance comes from.</summary>
    public struct LearnNote
    {
        public string title, body, source;
        public LearnNote(string title, string body, string source) { this.title = title; this.body = body; this.source = source; }
    }

    /// <summary>
    /// "Why it matters" cards. Keys are dilemma ids (Dilemmas.cs; per-patient ids such as "news5-3" are folded to "news5")
    /// and event kinds ("news5", "news7", "callbell45", "fall", "arrest", "dying", "sepsis", "delirium", "cd", "alarmfatigue", "breaks").
    /// Show does nothing unless LearnMode.On. Each key is shown at most once per shift, one card at a time,
    /// with at most one waiting behind it (a newer note replaces the waiting one).
    /// </summary>
    public static class LearnCards
    {
        static readonly Dictionary<string, LearnNote> Notes = new Dictionary<string, LearnNote>
        {
            // ------------------------------------------------------------ dilemmas (Dilemmas.cs)
            ["handover"] = new LearnNote("Safe handover",
                "Communication failures at handover are a recurring theme in patient safety incidents. A structured bedside handover (SBAR or ISBAR) lets you see each patient, check fresh observations and catch what the notes leave out, such as a medicine on hold.",
                "Structured handover: SBAR / ISBAR"),
            ["samLeaves"] = new LearnNote("Safe staffing",
                "NICE safe staffing guidance (SG1) lists 'red flag' events, including a shortfall of more than 8 hours or 25% of registered nurse time on a shift. When staffing drops, escalate to the duty manager, record it and re-plan the allocation by patient acuity.",
                "NICE SG1: Safe staffing for adult inpatient wards"),
            ["anna"] = new LearnNote("DNACPR conversations",
                "A DNACPR decision is about one treatment, CPR; it never means stopping care. Patients and, where appropriate, families should be told and involved, but relatives cannot demand CPR that will not work. Never promise a treatment that will not be given: an honest, kind explanation builds trust.",
                "Resuscitation Council UK / BMA / RCN guidance on CPR decisions; ReSPECT"),
            ["bedManager"] = new LearnNote("Capacity under pressure",
                "Taking an extra patient without extra staff moves risk rather than removing it. Before agreeing, check acuity and staffing, ask for the support you need and document the escalation. NICE red flags, such as missed observations or delayed pain relief, tell you when a ward has become unsafe.",
                "NICE SG1: Safe staffing for adult inpatient wards"),
            ["medError"] = new LearnNote("Medication errors and candour",
                "Report a medication error promptly and tell the prescriber, so the patient can be assessed and harm limited: an anticoagulant given during a bleed needs urgent review. The professional duty of candour means being open when something goes wrong; a just culture learns from errors, while hiding them breaches the NMC Code.",
                "NMC/GMC duty of candour; NHS Just Culture Guide"),
            ["vos"] = new LearnNote("Delirium and falls",
                "Delirium is common after a hip fracture. Screen with the 4AT, treat causes such as pain, infection, constipation and dehydration, and use non-drug measures first: reorientation, glasses and hearing aids, a familiar face. Sedatives and bed rails can increase falls and harm in confused patients.",
                "NICE CG103 Delirium; 4AT"),
            ["oxygen"] = new LearnNote("Oxygen in COPD",
                "For patients at risk of hypercapnic respiratory failure, such as many with COPD, the usual target is 88-92%; high-flow oxygen can raise CO2 and make them drowsy. NEWS2 Scale 2 is used for these patients once a clinician has set that target. If an order looks unsafe, question it and escalate.",
                "BTS Emergency Oxygen Guideline (2017); RCP NEWS2"),
            ["linaLeads"] = new LearnNote("Preceptorship",
                "Newly registered nurses develop best with structured support: real responsibility, planned check-ins and a named person to ask. Leaving them alone, or never letting them lead, both slow their growth, and good support protects patients too.",
                "NMC Principles for preceptorship (2022)"),
            ["ruth"] = new LearnNote("Inducting temporary staff",
                "Agency and bank staff need a short local induction: fire exits, the crash trolley and defibrillator, escalation numbers, system access and who their patients are. A few minutes of orientation prevents dangerous delays in an emergency.",
                "Local induction checklists for temporary staff"),
            ["ruud"] = new LearnNote("Delirium: involve the family",
                "Families often notice delirium first and can calm it best. The TIME bundle (Triggers, Investigate and intervene, Management plan, Engage and explain) ends with explaining to relatives what delirium is and how they can help. Welcoming carers to stay, as John's Campaign promotes, reduces distress.",
                "TIME bundle (Scottish Delirium Association); John's Campaign"),
            ["relative"] = new LearnNote("Recognising dying",
                "When someone is likely to be in the last days of life, share this honestly and sensitively with the people important to them, and ask what they want, including whether they wish to be present. Clear words now can prevent a family missing a death they wanted to be there for.",
                "NICE NG31: Care of dying adults in the last days of life"),
            ["edBorrow"] = new LearnNote("Redeploying staff",
                "At the highest escalation level (OPEL 4) moving staff can be right, but it should be a risk-assessed decision based on patient acuity on both wards. If you cannot release staff safely, say so, record your staffing and escalate: that is professional judgement, not obstruction.",
                "NHS England OPEL framework; NICE SG1"),
            ["locum"] = new LearnNote("SBAR",
                "SBAR means Situation, Background, Assessment, Recommendation. It gives a doctor who does not know your patients the key facts fast and ends with a clear request, which speeds up decisions and makes concerns harder to miss.",
                "SBAR (NHS Institute for Innovation and Improvement)"),
            ["inspector"] = new LearnNote("Honest records",
                "Records must be accurate and written at the time, or clearly marked as late entries. Filling in observations that were never taken is falsification and breaches the NMC Code. Inspectors look for a safety culture: showing your gaps and your plan is safer than hiding them.",
                "NMC Code (section 10: keep clear and accurate records); CQC"),
            ["inspector2"] = new LearnNote("Psychological safety",
                "Teams where people feel safe to speak up raise more concerns and catch more errors. NHS trusts in England have Freedom to Speak Up Guardians, but it is leaders who listen without getting defensive that make speaking up normal.",
                "National Guardian's Office: Freedom to Speak Up"),
            ["powerCut"] = new LearnNote("Power failure",
                "In a power cut, battery-powered monitors and pumps buy time, but patients on oxygen, infusions or monitoring are most at risk. A quick hands-on round (pulse, breathing, colour, conscious level) and a check of oxygen and essential equipment finds who needs you first.",
                "Ward emergency and business continuity plans"),
            ["linaFuture"] = new LearnNote("Reflection",
                "Reflection turns hard shifts into learning: what happened, how it felt, what you would do next time. NMC revalidation asks every nurse for written reflective accounts, and sharing your own early mistakes is one of the strongest ways to support a junior colleague.",
                "NMC revalidation: reflective accounts"),
            ["tears"] = new LearnNote("Fatigue is a safety issue",
                "Fatigue on night shifts slows attention and reaction time and makes errors more likely. UK law gives a rest break of at least 20 minutes when working more than six hours, and the RCN urges nurses to 'rest, rehydrate, refuel'. Protecting breaks protects patients.",
                "Working Time Regulations 1998; RCN Rest, rehydrate, refuel"),
            ["report"] = new LearnNote("Handover and candour",
                "The written handover is what the next team will act on, so incidents, near misses and worries belong in it. If something went wrong, being open late is far better than never: the duty of candour applies as soon as you know.",
                "NMC/GMC duty of candour"),

            // ------------------------------------------------------------ clinical events
            ["news5"] = new LearnNote("NEWS2: a score of 5 or 6",
                "An aggregate NEWS2 of 5 or more is the key threshold for an urgent response: inform the medical team straight away, get an urgent assessment by a clinician skilled in acute illness and check observations at least hourly. A single parameter scoring 3 also needs urgent review. Ask yourself: could this be sepsis?",
                "Royal College of Physicians: NEWS2 (2017)"),
            ["news7"] = new LearnNote("NEWS2: a score of 7 or more",
                "NEWS2 of 7 or more is an emergency. Inform the medical team immediately (at least registrar level), call for an emergency assessment by a team with critical care skills, usually the rapid response or outreach team, and monitor continuously.",
                "Royal College of Physicians: NEWS2 (2017)"),
            ["callbell45"] = new LearnNote("Call bells and rounding",
                "A bell that rings unanswered means unmet needs: pain, the toilet, thirst or fear. NICE treats a delay of more than 30 minutes in pain relief, and missed checks on fundamental care, as staffing red flags. Regular comfort rounds (pain, position, personal needs, call bell in reach) reduce bells and falls.",
                "NICE SG1: Safe staffing red flags"),
            ["fall"] = new LearnNote("After a fall",
                "After an inpatient fall, check for injury before moving the patient. If a hip or spinal injury is possible, use flat lifting equipment rather than lifting by hand, then get a prompt medical review, increase observations and update the falls care plan.",
                "RCP National Audit of Inpatient Falls; NICE falls guidance"),
            ["arrest"] = new LearnNote("In-hospital cardiac arrest",
                "Many in-hospital arrests follow hours of deterioration that showed in the observations, which is why recognising and escalating early (the chain of prevention) matters. When it happens: call 2222 in the UK, start CPR at 30 compressions to 2 breaths, and attach a defibrillator as soon as possible.",
                "Resuscitation Council UK guidelines (2021)"),
            ["dying"] = new LearnNote("Care in the last hours",
                "When death is expected and a DNACPR decision is in place, CPR would be futile and undignified. Focus on comfort: anticipatory medicines for pain, breathlessness, agitation and secretions, mouth care, and someone present. Being with a dying person and their family is core nursing work.",
                "NICE NG31: Care of dying adults in the last days of life"),
            ["sepsis"] = new LearnNote("Think sepsis",
                "A patient with an infection whose observations are getting worse could have sepsis. NICE uses NEWS2 to grade the risk: a score of 7 or more needs senior review and antibiotics within one hour. The Sepsis Six: oxygen if needed, blood cultures, IV antibiotics, lactate, IV fluids, and monitor urine output.",
                "NICE NG51 Sepsis; UK Sepsis Trust: Sepsis Six"),
            ["delirium"] = new LearnNote("New confusion",
                "New confusion is a red flag: NEWS2 scores it 3 on its own (the 'C' in ACVPU). Screen with the 4AT and look for causes: infection, pain, low oxygen, dehydration, constipation, urinary retention or medicines.",
                "RCP NEWS2; 4AT; NICE CG103"),
            ["cd"] = new LearnNote("Controlled drugs",
                "Controlled drugs are kept locked and recorded in a register, with two signatures for checks and administration. Regular stock counts catch discrepancies early, and any discrepancy must be reported and investigated.",
                "NICE NG46 Controlled drugs; Misuse of Drugs Regulations 2001"),
            ["alarmfatigue"] = new LearnNote("Alarm fatigue",
                "When monitors alarm falsely again and again, staff learn to tune them out, and a real alarm gets missed. Good electrode and probe placement, individual alarm limits and monitoring only the patients who benefit all cut false alarms.",
                "Patient safety guidance on clinical alarms"),
            ["breaks"] = new LearnNote("Plan the breaks",
                "Alertness dips in the early hours, when mistakes become more likely. Plan breaks at the start of the shift, one person at a time, and cover their patients so they can actually rest away from the ward.",
                "Working Time Regulations 1998; RCN Rest, rehydrate, refuel"),
        };

        /// <summary>Folds per-patient dilemma ids ("news5-3", "arrest-0", "dying-5", "news7-2") onto their note key.</summary>
        public static string Normalize(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            int dash = key.IndexOf('-');
            if (dash > 0)
            {
                string head = key.Substring(0, dash);
                if (head == "news5" || head == "news7" || head == "arrest" || head == "dying") return head;
            }
            return key;
        }

        public static bool Has(string key) => key != null && Notes.ContainsKey(Normalize(key));

        public static bool TryGet(string key, out LearnNote note)
        {
            note = default;
            return key != null && Notes.TryGetValue(Normalize(key), out note);
        }

        // ------------------------------------------------------------------ what you learned (this shift + all time)

        const string BookKey = "NurseShift.LearnedNotes";
        static readonly List<string> session = new List<string>();
        static HashSet<string> book;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { session.Clear(); book = null; }

        /// <summary>Notes that came up this shift, in order (learning mode on or off).</summary>
        public static IReadOnlyList<string> Session => session;

        /// <summary>All note keys, in the order of the table.</summary>
        public static IEnumerable<string> AllKeys => Notes.Keys;

        public static int Total => Notes.Count;

        static HashSet<string> Book()
        {
            if (book != null) return book;
            book = new HashSet<string>();
            foreach (var k in PlayerPrefs.GetString(BookKey, "").Split(','))
                if (!string.IsNullOrEmpty(k) && Notes.ContainsKey(k)) book.Add(k);
            return book;
        }

        /// <summary>True once this note has come up in any shift.</summary>
        public static bool Learned(string key) => Book().Contains(key);
        public static int LearnedCount => Book().Count;

        /// <summary>Remembers that this note came up, for the report and the learning book.</summary>
        public static void Record(string key)
        {
            key = Normalize(key);
            if (key == null || !Notes.ContainsKey(key)) return;
            if (!session.Contains(key)) session.Add(key);
            if (Book().Add(key))
            {
                PlayerPrefs.SetString(BookKey, string.Join(",", book));
                PlayerPrefs.Save();
            }
        }

        /// <summary>Shows the "Why it matters" card for this dilemma id or event kind (learning mode only, once per key per shift).</summary>
        public static void Show(Transform canvas, string key)
        {
            if (canvas == null) return;
            key = Normalize(key);
            if (!Notes.ContainsKey(key)) return;
            Record(key);
            if (!LearnMode.On) return;
            var host = canvas.GetComponent<LearnCardHost>();
            if (!host) host = canvas.gameObject.AddComponent<LearnCardHost>();
            host.Enqueue(key);
        }

        /// <summary>Polls the ward for events that have no dilemma of their own (falls, ignored bells, sepsis, new confusion...).</summary>
        public static void Watch(ShiftSim sim, Transform canvas)
        {
            if (sim == null || canvas == null) return;
            session.Clear();   // a new shift starts
            var host = canvas.GetComponent<LearnCardHost>();
            if (!host) host = canvas.gameObject.AddComponent<LearnCardHost>();
            host.sim = sim;
        }
    }

    /// <summary>The card itself, bottom-right of the screen. Lives on the canvas, so its memory of shown keys dies with the scene.</summary>
    public class LearnCardHost : MonoBehaviour
    {
        [NonSerialized] public ShiftSim sim;
        readonly HashSet<string> seen = new HashSet<string>();
        string current, pending;
        RectTransform outer;
        CanvasGroup group;
        float remaining, readyAt, alpha;
        bool closing;

        const float Width = 540f;

        public void Enqueue(string key)
        {
            if (seen.Contains(key)) return;
            seen.Add(key);
            if (current == null) { Open(key); return; }
            if (pending != null) seen.Remove(pending);   // queue holds one: the newer note wins, the older may come back later
            pending = key;
        }

        void Open(string key)
        {
            if (!LearnCards.TryGet(key, out var note)) { current = null; return; }
            current = key;
            closing = false;

            var face = UIKit.Card(transform, "Learn card", Palette.A(Palette.Panel, 0.95f), Palette.A(Palette.Cyan, 0.55f));
            outer = (RectTransform)face.transform.parent.parent;
            group = outer.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            alpha = 0f;

            float inner = Width - 28f - 48f;
            // The note table is static (English); translate here, where it is shown.
            string body = L.T(note.body);
            string source = L.T(note.source);
            string foot = "<color=" + UIKit.Hex(Palette.TextDim) + ">" + source + "</color>";
            var bodyT = UIKit.Text(face.transform, body, 17, Palette.A(Palette.Text, 0.92f));
            bodyT.lineSpacing = 4;
            float bodyH = bodyT.GetPreferredValues(body, inner, 0).y + 4f;
            var footT = UIKit.Text(face.transform, foot, 13, Palette.TextDim);
            float footH = footT.GetPreferredValues(source, inner, 0).y + 2f;
            float H = 28f + 22f + 34f + bodyH + 10f + footH + 24f + 28f;

            outer.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 18), new Vector2(Width, H));
            var t = face.transform;

            var kick = UIKit.Text(t, L.T("WHY IT MATTERS"), 13, Palette.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -36), new Vector2(-24, -14));
            var close = UIKit.Text(t, L.T("Enter / click  close"), 12, Palette.TextDim, TextAlignmentOptions.TopRight);
            close.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -36), new Vector2(-24, -15));
            var title = UIKit.Text(t, L.T(note.title), 22, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -72), new Vector2(-24, -40));
            bodyT.transform.SetAsLastSibling();
            bodyT.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -76 - bodyH), new Vector2(-24, -76));
            footT.transform.SetAsLastSibling();
            footT.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -86 - bodyH - footH), new Vector2(-24, -86 - bodyH));

            var accent = UIKit.Panel(t, "Accent", Palette.A(Palette.Cyan, 0.85f), UIKit.RoundedSmall);
            accent.raycastTarget = false;
            accent.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(8, 14), new Vector2(12, -14));

            var click = face.gameObject.AddComponent<Clickable>();
            click.onClick = Close;

            remaining = Mathf.Clamp(9f + body.Length / 20f, 12f, 24f);
            readyAt = Time.unscaledTime + 0.6f;   // the Enter that closed a dilemma must not close this card too
            StartCoroutine(UIKit.Slide(outer, new Vector2(-18, -20), new Vector2(-18, 18), 0.35f));
        }

        static bool OtherUiOpen()
        {
            var g = GameBootstrap.Instance;
            return g != null && g.UiOpen;
        }

        void Close()
        {
            if (current == null || closing) return;
            closing = true;
            remaining = 0f;
        }

        void Finish()
        {
            if (outer) Destroy(outer.gameObject);
            outer = null; group = null; current = null; closing = false;
            if (pending != null) { var k = pending; pending = null; Open(k); }
        }

        void Update()
        {
            if (sim != null) Poll();
            if (current == null || outer == null) return;

            bool hidden = OtherUiOpen();
            if (!hidden && !closing)
            {
                remaining -= Time.unscaledDeltaTime;
                var kb = Keyboard.current;
                if (kb != null && Time.unscaledTime >= readyAt && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Close();
                if (remaining <= 0f) closing = true;
            }
            else if (hidden && !closing) readyAt = Mathf.Max(readyAt, Time.unscaledTime + 0.4f);

            float target = closing || hidden ? 0f : 1f;
            alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * (closing ? 3f : 4f));
            if (group)
            {
                group.alpha = alpha;
                group.blocksRaycasts = !hidden && !closing;
                group.interactable = !hidden && !closing;
            }
            if (closing && alpha <= 0f) Finish();
        }

        // ------------------------------------------------------------------ events without a dilemma

        float nextPoll;

        void Poll()
        {
            if (Time.unscaledTime < nextPoll || sim.paused) return;
            nextPoll = Time.unscaledTime + 0.5f;
            var canvas = transform;
            foreach (var p in sim.patients)
            {
                if (p.fell && !seen.Contains("fall")) LearnCards.Show(canvas, "fall");
                if (sim.flags.Contains("bellIgnored" + p.id) && !seen.Contains("callbell45")) LearnCards.Show(canvas, "callbell45");
                if (!p.Active || !p.hasObs || p.lastObsMin < 0f) continue;
                if (p.condition == Condition.Sepsis && p.observedNews >= 5 && !seen.Contains("sepsis")) LearnCards.Show(canvas, "sepsis");
                if (p.observed.avpu == Avpu.Confused && !seen.Contains("delirium")) LearnCards.Show(canvas, "delirium");
            }
            if (sim.flags.Contains("job:cd") && !seen.Contains("cd")) LearnCards.Show(canvas, "cd");
            if (sim.flags.Contains("alarmFatigue") && !seen.Contains("alarmfatigue")) LearnCards.Show(canvas, "alarmfatigue");
        }
    }
}
