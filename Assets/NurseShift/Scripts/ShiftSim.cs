using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NurseShift
{
    /// <summary>The whole night shift: hidden physiology, staff, tasks, doctor and consequences.</summary>
    public class ShiftSim
    {
        public const float ShiftLength = 480f; // 23:00 -> 07:00
        public static int StartHour = 23;
        public static string NextTeam => StartHour == 7 ? L.T("the late shift") : L.T("the day team");   // 7 for the day shift (set by GameBootstrap)

        public float minute;
        public float speed = 1f / 3f;     // game minutes per real second (1 minute every 3 seconds)
        public bool paused = true;
        public bool ended;
        public bool modalOpen;

        public readonly List<Patient> patients = new List<Patient>();
        public readonly List<Staff> staff = new List<Staff>();
        public readonly HashSet<string> flags = new HashSet<string>();
        public readonly List<LogEntry> log = new List<LogEntry>();

        public float integrity = 70f;     // honesty, dignity, professional courage
        public int doctorQueue;
        /// <summary>Set by the world: is the doctor physically at this bed? The review waits for him (up to 15 minutes).</summary>
        public Func<Patient, bool> DoctorAtBed;
        public int incidentsReported, nearMisses;

        /// <summary>Cardiac telemetry boxes on the ward (the campaign/shop may raise this).</summary>
        public int telemetrySlots = 2;
        public readonly TelemetryStats telemetry = new TelemetryStats();

        public event Action<string, Color> Toast;
        public event Action<Staff> TaskStarted;
        public event Action<Staff> TaskFinished;
        public event Action<Patient> PatientChanged;
        public event Action<Staff> StaffChanged;
        public event Action<Patient> PatientAdded;
        public event Action<Staff> StaffAdded;
        public event Action<string> Sound;

        System.Random rng = new System.Random(4071);

        public Staff Charge => staff[0];
        public Patient P(string shortName) => patients.FirstOrDefault(p => p.shortName == shortName);
        public Staff S(string name) => staff.FirstOrDefault(s => s.name == name);

        public static string Clock(float minute)
        {
            int total = Mathf.FloorToInt(minute) + StartHour * 60;
            int h = (total / 60) % 24, m = total % 60;
            return $"{h:00}:{m:00}";
        }

        public string Now => Clock(minute);

        public float Rand() => (float)rng.NextDouble();

        // ------------------------------------------------------------------ setup

        public void Setup()
        {
            AddStaff(new Staff { name = L.T("You"), roleLabel = L.T("Charge nurse"), role = Role.Charge, scrub = Palette.ScrubCharge, skin = Palette.Skin[0], fatigue = 0.15f, morale = 0.75f, skill = 1.15f, stationSlot = 0 });
            AddStaff(new Staff { name = "Sam", roleLabel = L.T("Senior nurse"), role = Role.Nurse, scrub = Palette.ScrubNurse, skin = Palette.Skin[2], fatigue = 0.42f, morale = 0.65f, skill = 1.1f, stationSlot = 1 });
            AddStaff(new Staff { name = "Lina", roleLabel = L.T("Nurse, 4 months qualified"), role = Role.Nurse, scrub = Palette.ScrubNurse, skin = Palette.Skin[3], femaleHair = true, fatigue = 0.12f, morale = 0.6f, skill = 0.85f, stationSlot = 2 });
            AddStaff(new Staff { name = "Joost", roleLabel = L.T("Healthcare assistant"), role = Role.HCA, scrub = Palette.ScrubHca, skin = Palette.Skin[4], fatigue = 0.25f, morale = 0.7f, skill = 1f, stationSlot = 3 });

            AddPatient(new Patient
            {
                shortName = "Okafor", name = "Grace Okafor", age = 67, female = true, condition = Condition.Sepsis,
                diagnosis = L.T("Urinary tract infection"),
                summary = L.T("Admitted this afternoon with a UTI. Oral antibiotics started."),
                handoverNote = L.F("Daughter phoned: 'Mum is not herself tonight.' Last obs {0} were borderline.", Clock(-240f)),
                planText = L.T("IV antibiotics and fluid bolus (sepsis six)"),
                treatText = L.T("Sepsis bundle given: IV antibiotics, fluids, lactate"),
                severity = 0.30f, trend = 0.11f,
                best = new Vitals { rr = 17, spo2 = 97, sbp = 128, hr = 86, temp = 37.9f },
                worst = new Vitals { rr = 33, spo2 = 89, sbp = 74, hr = 140, temp = 39.7f },
            });
            AddPatient(new Patient
            {
                shortName = "Bakker", name = "Pieter Bakker", age = 74, condition = Condition.GIBleed,
                diagnosis = L.T("Upper GI bleed, on anticoagulants"),
                summary = L.T("Came in with black stools. Endoscopy planned tomorrow."),
                handoverNote = L.T("Enoxaparin is ON HOLD because of the bleed. The chart still shows the 22:00 dose."),
                planText = L.T("Blood transfusion and urgent endoscopy referral"),
                treatText = L.T("Two units of blood running, gastro team informed"),
                severity = 0.15f, trend = 0.03f,
                best = new Vitals { rr = 16, spo2 = 97, sbp = 132, hr = 78, temp = 36.6f },
                worst = new Vitals { rr = 29, spo2 = 92, sbp = 70, hr = 142, temp = 35.9f },
            });
            AddPatient(new Patient
            {
                shortName = "Vos", name = "Mina Vos", age = 86, female = true, condition = Condition.HipDelirium,
                diagnosis = L.T("Hip fracture, day 2 after surgery"),
                summary = L.T("New hip after a fall at home. Lives alone, very independent."),
                handoverNote = L.T("Gets confused after dark (delirium). High falls risk. Pain makes it worse."),
                planText = L.T("Regular pain relief and delirium care plan"),
                treatText = L.T("Pain relief given, glasses and hearing aid in, lights low"),
                severity = 0.15f, trend = 0.02f, comfort = 55f,
                best = new Vitals { rr = 16, spo2 = 96, sbp = 142, hr = 84, temp = 37.1f },
                worst = new Vitals { rr = 26, spo2 = 91, sbp = 98, hr = 124, temp = 38.4f },
            });
            AddPatient(new Patient
            {
                shortName = "Harris", name = "Frank Harris", age = 71, condition = Condition.COPD, scale2 = true,
                diagnosis = L.T("COPD flare-up"),
                summary = L.T("Long-term lung disease, chest infection. Nebulisers 4-hourly."),
                handoverNote = L.T("CO2 retainer! Target saturation 88-92%. Too much oxygen will make him drowsy."),
                planText = L.T("Controlled oxygen (venturi 28%), nebulisers, steroids"),
                treatText = L.T("Venturi oxygen at 28%, nebuliser given, sitting upright"),
                severity = 0.35f, trend = 0.04f,
                best = new Vitals { rr = 21, spo2 = 90, sbp = 138, hr = 96, temp = 37.3f },
                worst = new Vitals { rr = 35, spo2 = 81, sbp = 104, hr = 130, temp = 37.9f },
            });
            AddPatient(new Patient
            {
                shortName = "El Amrani", name = "Fatima El Amrani", age = 79, female = true, condition = Condition.HeartFailure,
                diagnosis = L.T("Heart failure, fluid on the lungs"),
                summary = L.T("Swollen legs, short of breath when lying flat."),
                handoverNote = L.T("Missed her evening water tablet (furosemide) - was off the ward for a scan."),
                planText = L.T("IV furosemide, sit upright, fluid balance"),
                treatText = L.T("IV furosemide given, propped upright, catheter for fluid balance"),
                severity = 0.25f, trend = 0.065f,
                best = new Vitals { rr = 18, spo2 = 95, sbp = 146, hr = 88, temp = 36.8f },
                worst = new Vitals { rr = 32, spo2 = 86, sbp = 96, hr = 132, temp = 37.0f },
            });
            AddPatient(new Patient
            {
                shortName = "de Vries", name = "Henk de Vries", age = 82, condition = Condition.Palliative, dnacpr = true,
                diagnosis = L.T("Lung cancer, end of life care"),
                summary = L.T("Comfort care only. DNACPR in place."),
                handoverNote = L.T("Likely to die tonight or tomorrow. Daughter Anna is driving from Groningen."),
                planText = L.T("Anticipatory medicines for pain, breathlessness and agitation"),
                treatText = L.T("Syringe driver started, mouth care, repositioned"),
                severity = 0.60f, trend = 0.055f, comfort = 50f,
                best = new Vitals { rr = 20, spo2 = 92, sbp = 108, hr = 96, temp = 37.2f },
                worst = new Vitals { rr = 8, spo2 = 78, sbp = 70, hr = 44, temp = 36.0f },
            });

            // Every patient had obs at 19:00 (four hours stale at the start of the night)
            foreach (var p in patients)
            {
                p.severity -= p.trend * 3.5f;
                RecordObs(p, -240f);
                p.severity += p.trend * 3.5f;
                p.nextBellAt = (20f + Rand() * 70f) / GameDifficulty.BellRate;
            }
            Log(L.F("{0}  You take charge of Ward 4B: 6 patients, 3 colleagues, 1 doctor for the whole hospital.", Now), Palette.Calm);
        }

        public void AddStaff(Staff s)
        {
            staff.Add(s);
            StaffAdded?.Invoke(s);
        }

        public void AddPatient(Patient p)
        {
            p.id = patients.Count;
            p.bedIndex = patients.Count;
            p.blanket = Palette.Blankets[p.id % Palette.Blankets.Length];
            p.skin = Palette.Skin[(p.id * 3 + 1) % Palette.Skin.Length];
            if (p.shortName == "Okafor") p.skin = Palette.Skin[2];
            if (p.shortName == "El Amrani") p.skin = Palette.Skin[1];
            p.comfortText = p.condition == Condition.Palliative ? L.T("Mouth care, repositioning, hand holding") : L.T("Answer call bell, reposition, reassure");
            patients.Add(p);
            PatientAdded?.Invoke(p);
        }

        // ------------------------------------------------------------------ helpers

        public void Log(string text, Color c) => log.Add(new LogEntry { minute = minute, text = text, color = c });
        public void Say(string text, Color c) { Toast?.Invoke(text, c); }
        public void Play(string sfx) => Sound?.Invoke(sfx);
        public void Changed(Patient p) => PatientChanged?.Invoke(p);
        public void Changed(Staff s) => StaffChanged?.Invoke(s);

        public void RecordObs(Patient p, float atMinute)
        {
            p.observed = p.TrueVitals(atMinute);
            p.observedNews = News2.Score(p.observed, p.scale2);
            p.hasObs = true;
            p.lastObsMin = atMinute;
            p.alertPending = atMinute >= 0f && p.observedNews >= 5;
            if (atMinute >= 0f) AnswerTeleAlarm(p);
        }

        public void Morale(Staff s, float delta)
        {
            if (s == null) return;
            s.morale = Mathf.Clamp01(s.morale + delta);
            Changed(s);
        }

        public void TeamMorale(float delta)
        {
            foreach (var s in staff) if (s.present && s.role != Role.Charge) Morale(s, delta);
        }

        public void Integrity(float delta) => integrity = Mathf.Clamp(integrity + delta, 0f, 100f);

        /// <summary>Blocks a staff member for some minutes (e.g. a conversation with family).</summary>
        public void Occupy(Staff s, float minutes, string label, Patient at = null)
        {
            if (s == null || !s.present) return;
            if (s.task != null) { s.task.end += minutes; Changed(s); return; }
            s.task = new StaffTask { kind = TaskKind.Busy, patient = at, start = minute, end = minute + minutes, label = label };
            TaskStarted?.Invoke(s);
            Changed(s);
        }

        // ------------------------------------------------------------------ tasks

        public static float BaseMinutes(TaskKind k)
        {
            switch (k)
            {
                case TaskKind.Observe: return 10f;
                case TaskKind.Comfort: return 15f;
                case TaskKind.Escalate: return 5f;
                case TaskKind.Treat: return 20f;
                case TaskKind.Sitter: return 60f;
                default: return 10f;
            }
        }

        public static string Verb(TaskKind k)
        {
            switch (k)
            {
                case TaskKind.Observe: return L.T("Taking obs");
                case TaskKind.Comfort: return L.T("Comfort care");
                case TaskKind.Escalate: return L.T("Calling doctor");
                case TaskKind.Treat: return L.T("Giving treatment");
                case TaskKind.Sitter: return L.T("Sitting with");
                default: return L.T("Busy");
            }
        }

        public string CanAssign(Staff s, Patient p, TaskKind k)
        {
            if (s == null) return L.T("Pick a team member first");
            if (!s.present) return L.F("{0} is not on the ward", s.name);
            if (s.Busy) return L.F("{0} is busy ({1})", s.name, s.task.label);
            if (!s.CanDo(k)) return L.F("{0} is a {1} and can't do that", s.name, s.roleLabel.ToLower());
            if (!p.Active) return L.T("This patient is no longer on the ward");
            if (k == TaskKind.Treat && !p.planPrescribed) return L.T("No treatment prescribed yet - escalate to the doctor first");
            if (k == TaskKind.Treat && p.treated) return L.T("Treatment already given");
            if (k == TaskKind.Escalate && p.sitPending) return L.T("The rapid response team is already on the way");
            if (k == TaskKind.Escalate && DoctorPending(p) && !(p.hasObs && p.observedNews >= 7 && !p.dnacpr && CanCallSit(p))) return L.T("The doctor is already on the way");
            if (staff.Any(o => o.task != null && o.task.patient == p && o.task.kind == k)) return L.T("Someone is already doing that");
            return null;
        }

        public static float PersonalMinutes(TaskKind k)
        {
            switch (k)
            {
                case TaskKind.Observe: return 6f;
                case TaskKind.Comfort: return 8f;
                case TaskKind.Escalate: return 4f;
                case TaskKind.Treat: return 12f;
                case TaskKind.Sitter: return 15f;
                default: return 5f;
            }
        }

        /// <summary>The charge nurse does it herself: quicker and more accurate, but she is away from everything else.</summary>
        public bool DoPersonally(Patient p, TaskKind k)
        {
            if (!Assign(Charge, p, k)) return false;
            if (k != TaskKind.Escalate) AnswerBell(p, Charge);   // you are already at the bedside
            Charge.task.end = minute + PersonalMinutes(k) * (1f + Charge.fatigue * 0.3f);
            return true;
        }

        /// <summary>Someone has reached the bedside: the bell and the light above the door go off straight away.</summary>
        public void AnswerBell(Patient p, Staff s)
        {
            if (p == null || !p.callBell) return;
            p.callBell = false;
            p.nextBellAt = Mathf.Max(p.nextBellAt, minute + 40f);
            p.comfort = Mathf.Min(100f, p.comfort + 4f);
            Say(s == Charge ? L.F("You answer {0}'s bell", p.name) : L.F("{0} answers {1}'s bell", s.name, p.name), Palette.Good);
            Changed(p);
        }

        public bool Assign(Staff s, Patient p, TaskKind k)
        {
            var why = CanAssign(s, p, k);
            if (why != null) { Say(why, Palette.TextDim); Play("deny"); return false; }
            float dur = s.DurationFor(BaseMinutes(k));
            s.task = new StaffTask { kind = k, patient = p, start = minute, end = minute + dur, label = $"{Verb(k)} - {p.shortName}" };
            if (k == TaskKind.Sitter) p.sitter = true;
            AnswerTeleAlarm(p);
            TaskStarted?.Invoke(s);
            Changed(s);
            Play("click");
            return true;
        }

        void Complete(Staff s)
        {
            var t = s.task;
            s.task = null;
            var p = t.patient;
            if (p != null && p.Active)
            {
                switch (t.kind)
                {
                    case TaskKind.Observe:
                        RecordObs(p, minute);
                        Say(L.F("{0}: obs for {1} - NEWS {2}", s.name, p.name, p.observedNews), Palette.ForNews(p.observedNews));
                        Play(p.observedNews >= 5 ? "alert" : "ping");
                        if (p.callBell) { p.callBell = false; p.comfort = Mathf.Min(100, p.comfort + 10); }
                        break;
                    case TaskKind.Comfort:
                        p.comfort = Mathf.Min(100f, p.comfort + 35f);
                        p.callBell = false;
                        p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.3f);
                        Say(L.F("{0} settled {1}", s.name, p.name), Palette.Good);
                        Play("ping");
                        break;
                    case TaskKind.Escalate:
                        RequestDoctor(p, s);
                        break;
                    case TaskKind.Treat:
                        GiveTreatment(p, s);
                        break;
                    case TaskKind.Sitter:
                        p.sitter = false;
                        p.comfort = Mathf.Min(100f, p.comfort + 25f);
                        Say(L.F("{0} finished sitting with {1}", s.name, p.name), Palette.Good);
                        break;
                }
                Changed(p);
            }
            if (t.kind == TaskKind.Sitter && p != null) p.sitter = false;
            TaskFinished?.Invoke(s);
            Changed(s);
        }

        /// <summary>A doctor's review has been asked for and has not happened yet.</summary>
        public bool DoctorPending(Patient p) => p.doctorRequested && p.doctorArrivesAt < float.MaxValue * 0.5f;

        /// <summary>The rapid response team can always be called, unless it is already on its way (DNACPR asks for a confirmation first).</summary>
        public bool CanCallSit(Patient p) => p != null && p.Active && !p.sitPending && !p.inArrest;

        public void RequestDoctor(Patient p, Staff caller, bool rapid = false)
        {
            if (p.sitPending) return;
            if (!rapid && DoctorPending(p) && !(p.hasObs && p.observedNews >= 7 && !p.dnacpr)) return;
            bool wasPending = DoctorPending(p);
            if (p.planPrescribed) p.reReview = true;   // called again: the patient got worse after the first review
            p.doctorRequested = true;
            if (rapid || (p.hasObs && p.observedNews >= 7 && !p.dnacpr))
            {
                if (wasPending && !p.sitPending) doctorQueue = Mathf.Max(0, doctorQueue - 1);   // the SIT takes over the waiting review
                p.rapidResponse = true;
                p.sitPending = true;
                p.doctorArrivesAt = minute + 6f;
                Say(L.F("Rapid response team is running to {0}", p.name), Palette.Critical);
                Log(L.F("{0}  Rapid response team called for {1} (NEWS {2}).", Now, p.name, p.observedNews), Palette.High);
            }
            else
            {
                p.doctorArrivesAt = minute + 25f + doctorQueue * 18f;
                doctorQueue++;
                Say(L.F("Dr. Kemal will review {0} around {1}", p.name, Clock(p.doctorArrivesAt)), Palette.Cyan);
                Log(L.F("{0}  Escalated {1} to Dr. Kemal{2}.", Now, p.name, p.hasObs ? $" (NEWS {p.observedNews})" : ""), Palette.Cyan);
            }
            Changed(p);
        }

        void DoctorArrives(Patient p)
        {
            bool again = p.reReview;
            p.reReview = false;
            AnswerTeleAlarm(p);   // the doctor or the team is at the bedside
            p.planPrescribed = true;
            p.doctorArrivesAt = float.MaxValue;
            if (p.sitPending)
            {
                p.sitPending = false;
                p.sitCalls++;
                // The rapid response team starts treatment on the spot; called again, they step it up
                if (p.treated) Rescue(p, 0.14f);
                else GiveTreatment(p, null);
                RecordObs(p, minute);
                Say(again || p.sitCalls > 1 ? L.F("Rapid response team stepped up the treatment for {0}", p.name) : L.F("Rapid response team stabilised {0}", p.name), Palette.Good);
            }
            else
            {
                doctorQueue = Mathf.Max(0, doctorQueue - 1);
                if (again && p.treated)
                {
                    Rescue(p, 0.06f);
                    Say(L.F("Dr. Kemal reviewed {0} again and changed the treatment", p.name), Palette.Cyan);
                }
                else Say(L.F("Dr. Kemal reviewed {0}: {1}", p.name, p.planText), Palette.Cyan);
                Play("ping");
            }
            Changed(p);
        }

        /// <summary>A second line of treatment for a patient who got worse despite the first.</summary>
        void Rescue(Patient p, float amount)
        {
            if (p.condition == Condition.Palliative) { p.comfort = Mathf.Max(p.comfort, 90f); return; }
            p.severity = Mathf.Max(0.2f, p.severity - amount);
            p.trend = Mathf.Min(p.trend, -0.12f);
            p.extraTrend = Mathf.Min(p.extraTrend, 0.01f);
            p.onHighFlow = false;
        }

        void GiveTreatment(Patient p, Staff s)
        {
            if (p.treated) return;
            p.treated = true;
            if (s != null && s.fatigue > 0.72f && Rand() < 0.3f)
            {
                nearMisses++;
                Log(L.F("{0}  {1} nearly gave {2} the wrong dose. Exhaustion. Caught at the bedside.", Now, s.name, p.name), Palette.Warn);
                Say(L.F("Near miss: {0} is exhausted and nearly gave the wrong dose", s.name), Palette.Warn);
                Play("alert");
            }
            switch (p.condition)
            {
                case Condition.Palliative:
                    p.comfort = 95f;
                    break;
                case Condition.HipDelirium:
                    p.comfort = Mathf.Min(100f, p.comfort + 40f);
                    p.trend = -0.03f;
                    break;
                case Condition.COPD:
                    p.onHighFlow = false;
                    p.extraTrend = 0f;
                    p.trend = -0.08f;
                    break;
                case Condition.GIBleed:
                    p.extraTrend = Mathf.Min(p.extraTrend, 0.02f);
                    p.trend = -0.09f;
                    break;
                default:
                    p.trend = -0.10f;
                    break;
            }
            if (p.condition != Condition.Palliative) p.severity = Mathf.Max(0f, p.severity - 0.06f);
            Log(L.F("{0}  {1}: {2}.", Now, p.name, p.treatText), Palette.Good);
            if (s != null) Say(L.F("{0}: {1}", s.name, p.treatText), Palette.Good);
        }

        // ------------------------------------------------------------------ tick

        public void Tick(float realDt)
        {
            if (paused || ended || modalOpen) return;
            float dm = realDt * speed;
            minute += dm;

            foreach (var p in patients)
            {
                if (p.onTelemetry && !p.Active) ReleaseTelemetry(p);
                if (!p.Active || p.inArrest) continue;
                float tr = p.trend + p.extraTrend;
                // neglect makes everything worse
                if (p.comfort < 25f && p.condition != Condition.Palliative) tr += 0.01f;
                if (tr > 0f) tr *= GameDifficulty.Deterioration;
                p.severity = Mathf.Clamp(p.severity + tr * dm / 60f, 0f, 1f);

                float decay = p.condition == Condition.Palliative ? 9f : 5f;
                if (p.callBell) decay += 14f;
                if (p.treated && p.condition == Condition.Palliative) decay = 4f;
                if (p.onTelemetry) decay += p.condition == Condition.Palliative ? 6f : 1.5f; // wires, stickers, beeping
                if (p.sitter) decay = -20f;
                p.comfort = Mathf.Clamp(p.comfort - decay * dm / 60f, 0f, 100f);

                if (!p.callBell && minute >= p.nextBellAt && p.condition != Condition.Palliative)
                {
                    p.callBell = true;
                    p.callBellSince = minute;
                    p.nextBellAt = minute + (50f + Rand() * 80f) / GameDifficulty.BellRate;
                    Say(L.F("Call bell - {0}", p.name), Palette.Accent);
                    Play("bell");
                    Changed(p);
                }
                // NEWS 5-6 after the first one of the shift: a quiet nudge instead of another pop-up
                if (p.alertPending && flags.Contains("news5Shown") && p.observedNews >= 5 && p.observedNews < 7 && !p.doctorRequested && !p.dnacpr)
                {
                    p.alertPending = false;
                    p.softAlertAt = minute;
                    Say(L.F("NEWS {0} for {1}: a doctor should review within the hour. Call one at the bed or on the board.", p.observedNews, p.name), Palette.High);
                    Play("alert");
                    Changed(p);
                }
                if (p.softAlertAt >= 0f && (p.doctorRequested || p.observedNews < 5)) p.softAlertAt = -1f;
                else if (p.softAlertAt >= 0f && minute - p.softAlertAt > 60f)
                {
                    p.softAlertAt = -1f;
                    if (!flags.Contains("delayed" + p.id))
                    {
                        flags.Add("delayed" + p.id);
                        Log(L.F("{0}  NEWS {1} for {2}: nobody called a doctor within the hour.", Now, p.observedNews, p.name), Palette.Warn);
                    }
                }

                if (p.callBell && minute - p.callBellSince > 45f && !flags.Contains("bellIgnored" + p.id))
                {
                    flags.Add("bellIgnored" + p.id);
                    Log(L.F("{0}  {1}'s call bell rang for 45 minutes before anyone came.", Now, p.name), Palette.Warn);
                }

                // Falls: confused, uncomfortable, unsupervised
                if (p.condition == Condition.HipDelirium && !p.fell && !p.sitter)
                {
                    float risk = (p.comfort < 40f ? 0.10f : 0.02f) + (p.sedated ? 0.10f : 0f) - (p.nearStation ? 0.06f : 0f);
                    p.fallRisk = Mathf.Max(0f, p.fallRisk + risk * dm / 60f);
                    if (p.fallRisk > 0.35f && Rand() < p.fallRisk * 0.02f * dm)
                    {
                        p.fell = true;
                        p.severity = Mathf.Min(0.9f, p.severity + 0.25f);
                        p.comfort = 10f;
                        Log(L.F("{0}  {1} climbed out of bed and fell. Her new hip dislocated.", Now, p.name), Palette.Critical);
                        Say(L.F("{0} has fallen!", p.name), Palette.Critical);
                        Play("alarm");
                        Changed(p);
                    }
                }

                if (p.doctorRequested && minute >= p.doctorArrivesAt && (!p.planPrescribed || p.sitPending || p.reReview)
                    && (p.sitPending || DoctorAtBed == null || DoctorAtBed(p) || minute > p.doctorArrivesAt + 15f)) DoctorArrives(p);

                if (p.severity >= 0.97f && !p.inArrest)
                {
                    p.inArrest = true;
                    p.severity = 0.97f;
                    Play("alarm");
                    if (p.TeleLive(minute) && !p.dnacpr)
                    {
                        telemetry.arrestsSeen++;
                        p.teleLevel = 2; p.teleAcked = false; p.teleFalse = false; p.teleAlarmSince = minute; p.teleLastAlarm = minute;
                        Say(L.F("Central monitor  ·  Bed {0} {1}: VF - CARDIAC ARREST", p.bedIndex + 1, p.name), Palette.Critical);
                        Log(L.F("{0}  The central monitor showed {1}'s arrest the moment it happened.", Now, p.name), Palette.Critical);
                    }
                    Changed(p);
                }
                else if (p.onTelemetry) TickTelemetry(p, dm);
            }

            foreach (var s in staff)
            {
                if (s.arriveAt >= 0 && !s.present && minute >= s.arriveAt && s.leaveAt != -2f)
                {
                    s.present = true;
                    s.arriveAt = -1f;
                    Say(L.F("{0} ({1}) has arrived on the ward", s.name, s.roleLabel), Palette.Cyan);
                    Changed(s);
                }
                if (!s.present) continue;
                s.fatigue = Mathf.Clamp01(s.fatigue + (s.Busy ? 0.075f : 0.03f) * dm / 60f);
                if (s.task != null && minute >= s.task.end) Complete(s);
                if (s.leaveAt >= 0 && minute >= s.leaveAt && s.task == null)
                {
                    s.present = false;
                    s.leaveAt = -2f;
                    Say(L.F("{0} has left the ward", s.name), Palette.TextDim);
                    Changed(s);
                }
            }

            if (minute >= ShiftLength) { minute = ShiftLength; ended = true; }
        }

        // ------------------------------------------------------------------ telemetry

        public const float TeleAttachMinutes = 3f, TeleRemoveMinutes = 1f, TeleLeadsMinutes = 2f;

        public int TelemetryInUse
        {
            get { int n = 0; foreach (var p in patients) if (p.onTelemetry && p.Active) n++; return n; }
        }

        public int TelemetryFree => Mathf.Max(0, telemetrySlots - TelemetryInUse);

        public string CanAttachTelemetry(Patient p)
        {
            if (!p.Active) return L.T("This patient is no longer on the ward");
            if (p.onTelemetry) return L.T("Already on telemetry");
            if (p.inArrest) return L.T("Not now - this is an arrest");
            if (TelemetryFree <= 0) return L.F("All {0} telemetry boxes are in use - take one off another patient first", telemetrySlots);
            if (Charge.Busy) return L.F("You are busy ({0})", Charge.task.label);
            return null;
        }

        /// <summary>One line on whether this patient is a good use of a telemetry box.</summary>
        public static string TelemetryAdvice(Patient p)
        {
            switch (p.condition)
            {
                case Condition.ChestPain: return L.T("Good fit: chest pain needs a continuous ECG");
                case Condition.HeartFailure: return L.T("Good fit: heart rate and saturation drift as fluid builds up");
                case Condition.Sepsis: return L.T("Good fit: a rising pulse and breathing rate come first");
                case Condition.GIBleed: return L.T("Good fit: a climbing heart rate is the first sign of a re-bleed");
                case Condition.COPD: return L.T("Limited use: abnormal numbers at baseline mean nuisance alarms");
                case Condition.HipDelirium: return L.T("Risky: a confused patient may pull the wires off");
                case Condition.Palliative: return L.T("Not appropriate: comfort care only, alarms add nothing");
                default: return L.T("Continuous heart rate, saturation and breathing rate");
            }
        }

        /// <summary>The charge nurse puts a telemetry box on: a few minutes of her own time, then live numbers on the station monitor.</summary>
        public bool AttachTelemetry(Patient p)
        {
            var why = CanAttachTelemetry(p);
            if (why != null) { Say(why, Palette.TextDim); Play("deny"); return false; }
            p.onTelemetry = true;
            p.leadsOff = false;
            p.teleStart = minute + TeleAttachMinutes;
            p.teleLevel = 0; p.teleAcked = false; p.teleFalse = false;
            p.teleArtefact = TeleArtefact.None;
            p.teleNextArtefact = p.teleStart + 40f + Rand() * 80f;
            p.teleCalmSince = minute;
            telemetry.attached++;
            flags.Add("teleUsed");
            Occupy(Charge, TeleAttachMinutes, L.F("Attaching telemetry - {0}", p.shortName), p);
            Play("click");
            Log(L.F("{0}  {1} put on cardiac telemetry.", Now, p.name), Palette.Cyan);

            if (!p.teleJudged)
            {
                p.teleJudged = true;
                if (Patient.SuitsTelemetry(p.condition))
                {
                    telemetry.goodChoices++;
                    Integrity(1f);
                    Say(L.F("Good call: {0} is exactly who telemetry is for.", p.name), Palette.Good);
                }
                else if (p.condition == Condition.Palliative)
                {
                    telemetry.poorChoices++;
                    flags.Add("telePalliative");
                    Integrity(-2f);
                    p.comfort = Mathf.Max(0f, p.comfort - 10f);
                    Say(L.F("{0} is dying. Stickers, wires and alarms will not change that - comfort and company are {1} monitoring now.", p.name, p.female ? L.T("her") : L.T("his")), Palette.Calm);
                    Log(L.F("{0}  {1}, on end of life care, was put on a heart monitor.", Now, p.name), Palette.TextDim);
                }
                else if (p.condition == Condition.HipDelirium)
                    Say(L.F("Careful: {0} is confused at night and may pull the leads off.", p.name), Palette.TextDim);
                else if (p.condition == Condition.COPD)
                    Say(L.F("{0} breathes fast and saturates low at baseline. Expect the monitor to complain.", p.name), Palette.TextDim);
            }
            Changed(p);
            return true;
        }

        public void DetachTelemetry(Patient p)
        {
            if (!p.onTelemetry) return;
            ReleaseTelemetry(p);
            if (p.Active)
            {
                Occupy(Charge, TeleRemoveMinutes, L.F("Removing telemetry - {0}", p.shortName), p);
                if (p.condition == Condition.Palliative)
                {
                    p.comfort = Mathf.Min(100f, p.comfort + 6f);
                    Say(L.F("Wires off. {0} rests a little easier.", p.name), Palette.Good);
                }
                else Say(L.F("Telemetry box back in the dock ({0} of {1} free).", TelemetryFree, telemetrySlots), Palette.TextDim);
                Log(L.F("{0}  Telemetry removed from {1}.", Now, p.name), Palette.TextDim);
            }
            Play("click");
            Changed(p);
        }

        void ReleaseTelemetry(Patient p)
        {
            p.onTelemetry = false;
            p.leadsOff = false;
            p.teleLevel = 0;
            p.teleAcked = false;
            p.teleFalse = false;
            p.teleArtefact = TeleArtefact.None;
            p.teleStart = float.MaxValue;
        }

        public void ReattachLeads(Patient p)
        {
            if (!p.onTelemetry || !p.leadsOff || !p.Active) return;
            p.leadsOff = false;
            p.teleStart = minute + TeleLeadsMinutes;
            p.teleLevel = 0; p.teleAcked = false;
            p.teleCalmSince = minute;
            Occupy(Charge, TeleLeadsMinutes, L.F("Reattaching leads - {0}", p.shortName), p);
            Play("click");
            if (p.condition == Condition.HipDelirium && !p.sitter)
                Say(L.F("New stickers on. Without someone with her, {0} may pull them off again.", p.name), Palette.TextDim);
            Changed(p);
        }

        /// <summary>Live numbers as the central monitor shows them (artefact included). False when nothing streams.</summary>
        public bool TeleReading(Patient p, out float hr, out float spo2, out float rr)
        {
            hr = spo2 = rr = 0f;
            if (!p.TeleLive(minute)) return false;
            if (p.inArrest) return true;
            var v = p.TrueVitals(minute);
            hr = v.hr; spo2 = v.spo2; rr = v.rr;
            if (p.teleArtefact == TeleArtefact.Motion) hr = 158f + 22f * Mathf.PerlinNoise(p.id * 3.1f, minute * 0.9f);
            else if (p.teleArtefact == TeleArtefact.ProbeOff) spo2 = 61f + 9f * Mathf.PerlinNoise(p.id * 5.3f, minute * 0.7f);
            return true;
        }

        /// <summary>Alarm limits. Scale-2 (CO2 retaining) patients get individualised breathing and saturation limits.</summary>
        public static int TeleLevel(Patient p, float hr, float spo2, float rr)
        {
            if (p.inArrest) return 2;
            bool s2 = p.scale2;
            float rrRed = s2 ? 28f : 25f, rrAdv = s2 ? 25f : 22f;
            if (hr >= 125f || hr <= 42f || spo2 <= (s2 ? 84f : 90f) || rr >= rrRed || rr <= 8f) return 2;
            if (hr >= 108f || hr <= 50f || spo2 <= (s2 ? 86f : 93f) || rr >= rrAdv) return 1;
            return 0;
        }

        /// <summary>The worst number on the screen, as the alarm text shows it.</summary>
        public static string TeleWhat(Patient p, float hr, float spo2, float rr)
        {
            if (p.inArrest) return "VF";
            bool s2 = p.scale2;
            if (hr >= 108f || hr <= 50f) return L.F("HR {0}", Mathf.RoundToInt(hr));
            if (spo2 <= (s2 ? 86f : 93f)) return $"SpO2 {Mathf.RoundToInt(spo2)}%";
            if (rr >= (s2 ? 25f : 22f) || rr <= 8f) return L.F("RR {0}", Mathf.RoundToInt(rr));
            return L.F("HR {0}", Mathf.RoundToInt(hr));
        }

        void TickTelemetry(Patient p, float dm)
        {
            if (minute < p.teleStart) return; // still attaching

            // confused patients pull the leads off
            if (!p.leadsOff && !p.sitter)
            {
                var v = p.TrueVitals(minute);
                float rate = v.avpu == Avpu.Confused ? 1f / 45f : p.comfort < 30f ? 1f / 240f : 0f;
                if (rate > 0f && Rand() < rate * dm)
                {
                    p.leadsOff = true;
                    p.teleLevel = 0; p.teleAcked = false; p.teleFalse = false;
                    p.teleArtefact = TeleArtefact.None;
                    p.comfort = Mathf.Max(0f, p.comfort - 4f);
                    telemetry.leadsPulled++;
                    Say(L.F("Central monitor  ·  Bed {0}: LEADS OFF - {1} has pulled the wires off", p.bedIndex + 1, p.name), Palette.Warn);
                    Play("alert");
                    Log(L.F("{0}  {1} pulled the telemetry leads off.", Now, p.name), Palette.Warn);
                    Changed(p);
                    return;
                }
            }
            if (p.leadsOff) return;

            // artefact: movement or a slipped finger probe makes the trace lie
            if (p.teleArtefact != TeleArtefact.None && minute >= p.teleArtefactUntil) p.teleArtefact = TeleArtefact.None;
            if (p.teleArtefact == TeleArtefact.None && minute >= p.teleNextArtefact)
            {
                bool restless = p.comfort < 40f || p.condition == Condition.HipDelirium;
                p.teleArtefact = Rand() < 0.5f ? TeleArtefact.Motion : TeleArtefact.ProbeOff;
                p.teleArtefactUntil = minute + 1.5f + Rand() * 2f;
                p.teleNextArtefact = minute + (restless ? 35f : 70f) + Rand() * 80f;
            }

            TeleReading(p, out var hr, out var spo2, out var rr);
            p.teleHr = hr; p.teleSpo2 = spo2; p.teleRr = rr;
            int level = TeleLevel(p, hr, spo2, rr);
            bool fake = p.teleArtefact != TeleArtefact.None;

            if (level >= p.teleLevel) p.teleCalmSince = minute;
            if (level > p.teleLevel)
            {
                p.teleLevel = level;
                p.teleAcked = false;
                p.teleFalse = fake;
                p.teleAlarmSince = minute;
                string what = TeleWhat(p, hr, spo2, rr);
                if (level == 2)
                {
                    if (minute - p.teleLastAlarm > 4f)
                    {
                        p.teleLastAlarm = minute;
                        if (fake)
                        {
                            telemetry.falseAlarms++;
                            TeamMorale(-0.008f);
                            if (telemetry.falseAlarms >= 4 && !flags.Contains("alarmFatigue"))
                            {
                                flags.Add("alarmFatigue");
                                Log(L.F("{0}  The monitor keeps crying wolf. The team starts to tune it out.", Now), Palette.TextDim);
                            }
                        }
                        else
                        {
                            telemetry.alarms++;
                            Log(L.F("{0}  Telemetry alarm: {1}, {2}.", Now, p.name, what), Palette.High);
                        }
                        Say(L.F("Central monitor  ·  Bed {0} {1}: {2}", p.bedIndex + 1, p.name, what), Palette.Critical);
                        Play("alarm");
                    }
                }
                else if (minute - p.teleLastAdvisory > 20f)
                {
                    p.teleLastAdvisory = minute;
                    Say(L.F("Monitor advisory  ·  Bed {0} {1}: {2}", p.bedIndex + 1, p.name, what), Palette.Warn);
                    Play("alert");
                }
                Changed(p);
            }
            else if (level < p.teleLevel && minute - p.teleCalmSince > 3f)
            {
                p.teleLevel = level;
                if (level == 0) { p.teleAcked = false; p.teleFalse = false; }
                Changed(p);
            }

            // a red alarm nobody answers keeps ringing
            if (p.teleLevel == 2 && !p.teleAcked && minute - p.teleLastAlarm >= 12f)
            {
                p.teleLastAlarm = minute;
                Say(L.F("Central monitor  ·  Bed {0} {1} is still alarming", p.bedIndex + 1, p.name), Palette.Critical);
                Play("alarm");
                if (!p.teleFalse && minute - p.teleAlarmSince >= 30f && !flags.Contains("teleMissed" + p.id))
                {
                    flags.Add("teleMissed" + p.id);
                    flags.Add("teleMissed");
                    telemetry.missedAlarms++;
                    Log(L.F("{0}  {1}'s monitor alarmed for 30 minutes before anyone went to look.", Now, p.name), Palette.Warn);
                }
            }
        }

        /// <summary>Someone is at the bedside (obs, a task, or you checking on the patient): the current alarm is answered.</summary>
        public void AnswerTeleAlarm(Patient p)
        {
            if (p == null || !p.onTelemetry || p.teleLevel == 0 || p.teleAcked || !p.Active) return;
            p.teleAcked = true;
            if (p.teleFalse || p.teleArtefact != TeleArtefact.None)
            {
                string why = p.teleArtefact == TeleArtefact.ProbeOff ? L.T("the finger probe had slipped off") : L.T("the trace was just movement");
                p.teleArtefact = TeleArtefact.None;
                p.teleArtefactUntil = minute;
                Say(L.F("{0} is fine - {1}. A false alarm.", p.name, why), Palette.TextDim);
                return;
            }
            if (p.teleLevel == 2 && !p.inArrest && p.condition != Condition.Palliative && minute - p.teleAlarmSince <= 15f)
            {
                telemetry.earlyCatches++;
                if (!flags.Contains("teleCatch" + p.id))
                {
                    flags.Add("teleCatch" + p.id);
                    flags.Add("teleEarlyCatch");
                    Integrity(1f);
                    p.severity = Mathf.Max(0f, p.severity - 0.03f); // sat up, oxygen checked, fluids looked at: early nursing care
                    Log(L.F("{0}  Telemetry caught {1}'s deterioration early; someone was at the bedside within {2} min.", Now, p.name, Mathf.Max(1, Mathf.RoundToInt(minute - p.teleAlarmSince))), Palette.Good);
                    Say(L.F("Caught early: the monitor warned you before {0} crashed.", p.name), Palette.Good);
                }
            }
        }

        /// <summary>Lines for the morning report.</summary>
        public List<string> TelemetryReportLines()
        {
            var l = new List<string>();
            var t = telemetry;
            if (t.attached == 0) { l.Add(L.T("Nobody was on telemetry tonight.")); return l; }
            l.Add(t.attached == 1 ? L.F("Telemetry was used {0} time ({1} boxes on the ward).", t.attached, telemetrySlots) : L.F("Telemetry was used {0} times ({1} boxes on the ward).", t.attached, telemetrySlots));
            if (t.earlyCatches > 0) l.Add(t.earlyCatches == 1 ? L.F("The monitor caught {0} deterioration early, and someone went straight to the bedside.", t.earlyCatches) : L.F("The monitor caught {0} deteriorations early, and someone went straight to the bedside.", t.earlyCatches));
            if (t.alarms + t.falseAlarms > 0) l.Add(L.F("{0} {1}, {2} {3} from movement or a loose probe.", t.alarms, t.alarms == 1 ? L.T("real alarm") : L.T("real alarms"), t.falseAlarms, t.falseAlarms == 1 ? L.T("false alarm") : L.T("false alarms")));
            if (t.missedAlarms > 0) l.Add(t.missedAlarms == 1 ? L.F("{0} alarm rang for half an hour before anyone looked.", t.missedAlarms) : L.F("{0} alarms rang for half an hour before anyone looked.", t.missedAlarms));
            if (t.leadsPulled > 0) l.Add(t.leadsPulled == 1 ? L.F("Leads were pulled off {0} time by a confused patient.", t.leadsPulled) : L.F("Leads were pulled off {0} times by a confused patient.", t.leadsPulled));
            if (t.arrestsSeen > 0) l.Add(L.T("The monitor showed an arrest the second it happened."));
            if (t.poorChoices > 0) l.Add(L.T("A dying patient spent part of their last night wired to a monitor."));
            return l;
        }

        // ------------------------------------------------------------------ outcomes

        public enum Outcome { Recovering, Improving, Unstable, ICU, Died, PeacefulDeath, DistressedDeath, Fell }

        public Outcome OutcomeOf(Patient p)
        {
            if (p.condition == Condition.Palliative)
            {
                if (!p.dead) return p.comfort >= 50 ? Outcome.Recovering : Outcome.Unstable;
                return (p.cprDone || p.diedAlone || p.comfort < 40f) ? Outcome.DistressedDeath : Outcome.PeacefulDeath;
            }
            if (p.dead) return Outcome.Died;
            if (p.icu) return Outcome.ICU;
            if (p.fell) return Outcome.Fell;
            if (p.severity < 0.35f) return Outcome.Recovering;
            if (p.treated && p.severity < 0.7f) return Outcome.Improving;
            return Outcome.Unstable;
        }

        public void Kill(Patient p, bool alone)
        {
            p.dead = true;
            p.inArrest = false;
            p.deathMinute = minute;
            p.diedAlone = alone;
            p.callBell = false;
            foreach (var s in staff) if (s.task != null && s.task.patient == p) s.task.end = minute;
            Changed(p);
        }

        public void ToIcu(Patient p)
        {
            p.icu = true;
            p.inArrest = false;
            p.callBell = false;
            foreach (var s in staff) if (s.task != null && s.task.patient == p) s.task.end = minute;
            Changed(p);
        }
    }
}
