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
        public const int StartHour = 23;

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
        public int incidentsReported, nearMisses;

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
            AddStaff(new Staff { name = "You", roleLabel = "Charge nurse", role = Role.Charge, scrub = Palette.ScrubCharge, skin = Palette.Skin[0], fatigue = 0.15f, morale = 0.75f, skill = 1.15f, stationSlot = 0 });
            AddStaff(new Staff { name = "Sam", roleLabel = "Senior nurse", role = Role.Nurse, scrub = Palette.ScrubNurse, skin = Palette.Skin[2], fatigue = 0.42f, morale = 0.65f, skill = 1.1f, stationSlot = 1 });
            AddStaff(new Staff { name = "Lina", roleLabel = "Nurse, 4 months qualified", role = Role.Nurse, scrub = Palette.ScrubNurse, skin = Palette.Skin[3], femaleHair = true, fatigue = 0.12f, morale = 0.6f, skill = 0.85f, stationSlot = 2 });
            AddStaff(new Staff { name = "Joost", roleLabel = "Healthcare assistant", role = Role.HCA, scrub = Palette.ScrubHca, skin = Palette.Skin[4], fatigue = 0.25f, morale = 0.7f, skill = 1f, stationSlot = 3 });

            AddPatient(new Patient
            {
                shortName = "Okafor", name = "Grace Okafor", age = 67, female = true, condition = Condition.Sepsis,
                diagnosis = "Urinary tract infection",
                summary = "Admitted this afternoon with a UTI. Oral antibiotics started.",
                handoverNote = "Daughter phoned: 'Mum is not herself tonight.' Last obs 19:00 were borderline.",
                planText = "IV antibiotics and fluid bolus (sepsis six)",
                treatText = "Sepsis bundle given: IV antibiotics, fluids, lactate",
                severity = 0.30f, trend = 0.11f,
                best = new Vitals { rr = 17, spo2 = 97, sbp = 128, hr = 86, temp = 37.9f },
                worst = new Vitals { rr = 33, spo2 = 89, sbp = 74, hr = 140, temp = 39.7f },
            });
            AddPatient(new Patient
            {
                shortName = "Bakker", name = "Pieter Bakker", age = 74, condition = Condition.GIBleed,
                diagnosis = "Upper GI bleed, on anticoagulants",
                summary = "Came in with black stools. Endoscopy planned tomorrow.",
                handoverNote = "Enoxaparin is ON HOLD because of the bleed. The chart still shows the 22:00 dose.",
                planText = "Blood transfusion and urgent endoscopy referral",
                treatText = "Two units of blood running, gastro team informed",
                severity = 0.15f, trend = 0.03f,
                best = new Vitals { rr = 16, spo2 = 97, sbp = 132, hr = 78, temp = 36.6f },
                worst = new Vitals { rr = 29, spo2 = 92, sbp = 70, hr = 142, temp = 35.9f },
            });
            AddPatient(new Patient
            {
                shortName = "Vos", name = "Mina Vos", age = 86, female = true, condition = Condition.HipDelirium,
                diagnosis = "Hip fracture, day 2 after surgery",
                summary = "New hip after a fall at home. Lives alone, very independent.",
                handoverNote = "Gets confused after dark (delirium). High falls risk. Pain makes it worse.",
                planText = "Regular pain relief and delirium care plan",
                treatText = "Pain relief given, glasses and hearing aid in, lights low",
                severity = 0.15f, trend = 0.02f, comfort = 55f,
                best = new Vitals { rr = 16, spo2 = 96, sbp = 142, hr = 84, temp = 37.1f },
                worst = new Vitals { rr = 26, spo2 = 91, sbp = 98, hr = 124, temp = 38.4f },
            });
            AddPatient(new Patient
            {
                shortName = "Harris", name = "Frank Harris", age = 71, condition = Condition.COPD, scale2 = true,
                diagnosis = "COPD flare-up",
                summary = "Long-term lung disease, chest infection. Nebulisers 4-hourly.",
                handoverNote = "CO2 retainer! Target saturation 88-92%. Too much oxygen will make him drowsy.",
                planText = "Controlled oxygen (venturi 28%), nebulisers, steroids",
                treatText = "Venturi oxygen at 28%, nebuliser given, sitting upright",
                severity = 0.35f, trend = 0.04f,
                best = new Vitals { rr = 21, spo2 = 90, sbp = 138, hr = 96, temp = 37.3f },
                worst = new Vitals { rr = 35, spo2 = 81, sbp = 104, hr = 130, temp = 37.9f },
            });
            AddPatient(new Patient
            {
                shortName = "El Amrani", name = "Fatima El Amrani", age = 79, female = true, condition = Condition.HeartFailure,
                diagnosis = "Heart failure, fluid on the lungs",
                summary = "Swollen legs, short of breath when lying flat.",
                handoverNote = "Missed her evening water tablet (furosemide) - was off the ward for a scan.",
                planText = "IV furosemide, sit upright, fluid balance",
                treatText = "IV furosemide given, propped upright, catheter for fluid balance",
                severity = 0.25f, trend = 0.065f,
                best = new Vitals { rr = 18, spo2 = 95, sbp = 146, hr = 88, temp = 36.8f },
                worst = new Vitals { rr = 32, spo2 = 86, sbp = 96, hr = 132, temp = 37.0f },
            });
            AddPatient(new Patient
            {
                shortName = "de Vries", name = "Henk de Vries", age = 82, condition = Condition.Palliative, dnacpr = true,
                diagnosis = "Lung cancer, end of life care",
                summary = "Comfort care only. DNACPR in place.",
                handoverNote = "Likely to die tonight or tomorrow. Daughter Anna is driving from Groningen.",
                planText = "Anticipatory medicines for pain, breathlessness and agitation",
                treatText = "Syringe driver started, mouth care, repositioned",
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
                p.nextBellAt = 20f + Rand() * 70f;
            }
            Log("23:00  You take charge of Ward 4B: 6 patients, 3 colleagues, 1 doctor for the whole hospital.", Palette.Calm);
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
            p.comfortText = p.condition == Condition.Palliative ? "Mouth care, repositioning, hand holding" : "Answer call bell, reposition, reassure";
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
                case TaskKind.Observe: return "Taking obs";
                case TaskKind.Comfort: return "Comfort care";
                case TaskKind.Escalate: return "Calling doctor";
                case TaskKind.Treat: return "Giving treatment";
                case TaskKind.Sitter: return "Sitting with";
                default: return "Busy";
            }
        }

        public string CanAssign(Staff s, Patient p, TaskKind k)
        {
            if (s == null) return "Pick a team member first";
            if (!s.present) return $"{s.name} is not on the ward";
            if (s.Busy) return $"{s.name} is busy ({s.task.label})";
            if (!s.CanDo(k)) return $"{s.name} is a {s.roleLabel.ToLower()} and can't do that";
            if (!p.Active) return "This patient is no longer on the ward";
            if (k == TaskKind.Treat && !p.planPrescribed) return "No treatment prescribed yet - escalate to the doctor first";
            if (k == TaskKind.Treat && p.treated) return "Treatment already given";
            if (k == TaskKind.Escalate && p.doctorRequested && !p.planPrescribed) return "The doctor is already on the way";
            if (k == TaskKind.Escalate && p.planPrescribed) return "The doctor has already reviewed this patient";
            if (staff.Any(o => o.task != null && o.task.patient == p && o.task.kind == k)) return "Someone is already doing that";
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
            Charge.task.end = minute + PersonalMinutes(k) * (1f + Charge.fatigue * 0.3f);
            return true;
        }

        public bool Assign(Staff s, Patient p, TaskKind k)
        {
            var why = CanAssign(s, p, k);
            if (why != null) { Say(why, Palette.TextDim); Play("deny"); return false; }
            float dur = s.DurationFor(BaseMinutes(k));
            s.task = new StaffTask { kind = k, patient = p, start = minute, end = minute + dur, label = $"{Verb(k)} - {p.shortName}" };
            if (k == TaskKind.Sitter) p.sitter = true;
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
                        Say($"{s.name}: obs for {p.name} - NEWS {p.observedNews}", Palette.ForNews(p.observedNews));
                        Play(p.observedNews >= 5 ? "alert" : "ping");
                        if (p.callBell) { p.callBell = false; p.comfort = Mathf.Min(100, p.comfort + 10); }
                        break;
                    case TaskKind.Comfort:
                        p.comfort = Mathf.Min(100f, p.comfort + 35f);
                        p.callBell = false;
                        p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.3f);
                        Say($"{s.name} settled {p.name}", Palette.Good);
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
                        Say($"{s.name} finished sitting with {p.name}", Palette.Good);
                        break;
                }
                Changed(p);
            }
            if (t.kind == TaskKind.Sitter && p != null) p.sitter = false;
            TaskFinished?.Invoke(s);
            Changed(s);
        }

        public void RequestDoctor(Patient p, Staff caller, bool rapid = false)
        {
            if (p.doctorRequested && !rapid) return;
            p.doctorRequested = true;
            if (rapid || (p.hasObs && p.observedNews >= 7 && !p.dnacpr))
            {
                p.rapidResponse = true;
                p.doctorArrivesAt = minute + 6f;
                Say($"Rapid response team is running to {p.name}", Palette.Critical);
                Log($"{Now}  Rapid response team called for {p.name} (NEWS {p.observedNews}).", Palette.High);
            }
            else
            {
                p.doctorArrivesAt = minute + 25f + doctorQueue * 18f;
                doctorQueue++;
                Say($"Dr. Kemal will review {p.name} around {Clock(p.doctorArrivesAt)}", Palette.Cyan);
                Log($"{Now}  Escalated {p.name} to Dr. Kemal{(p.hasObs ? $" (NEWS {p.observedNews})" : "")}.", Palette.Cyan);
            }
            Changed(p);
        }

        void DoctorArrives(Patient p)
        {
            p.planPrescribed = true;
            p.doctorArrivesAt = float.MaxValue;
            if (!p.rapidResponse) doctorQueue = Mathf.Max(0, doctorQueue - 1);
            if (p.rapidResponse)
            {
                // The rapid response team starts treatment on the spot
                GiveTreatment(p, null);
                RecordObs(p, minute);
                Say($"Rapid response team stabilised {p.name}", Palette.Good);
            }
            else
            {
                Say($"Dr. Kemal reviewed {p.name}: {p.planText}", Palette.Cyan);
                Play("ping");
            }
            Changed(p);
        }

        void GiveTreatment(Patient p, Staff s)
        {
            if (p.treated) return;
            p.treated = true;
            if (s != null && s.fatigue > 0.72f && Rand() < 0.3f)
            {
                nearMisses++;
                Log($"{Now}  {s.name} nearly gave {p.name} the wrong dose. Exhaustion. Caught at the bedside.", Palette.Warn);
                Say($"Near miss: {s.name} is exhausted and nearly gave the wrong dose", Palette.Warn);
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
            Log($"{Now}  {p.name}: {p.treatText}.", Palette.Good);
            if (s != null) Say($"{s.name}: {p.treatText}", Palette.Good);
        }

        // ------------------------------------------------------------------ tick

        public void Tick(float realDt)
        {
            if (paused || ended || modalOpen) return;
            float dm = realDt * speed;
            minute += dm;

            foreach (var p in patients)
            {
                if (!p.Active || p.inArrest) continue;
                float tr = p.trend + p.extraTrend;
                // neglect makes everything worse
                if (p.comfort < 25f && p.condition != Condition.Palliative) tr += 0.01f;
                p.severity = Mathf.Clamp(p.severity + tr * dm / 60f, 0f, 1f);

                float decay = p.condition == Condition.Palliative ? 9f : 5f;
                if (p.callBell) decay += 14f;
                if (p.treated && p.condition == Condition.Palliative) decay = 4f;
                if (p.sitter) decay = -20f;
                p.comfort = Mathf.Clamp(p.comfort - decay * dm / 60f, 0f, 100f);

                if (!p.callBell && minute >= p.nextBellAt && p.condition != Condition.Palliative)
                {
                    p.callBell = true;
                    p.callBellSince = minute;
                    p.nextBellAt = minute + 50f + Rand() * 80f;
                    Say($"Call bell - {p.name}", Palette.Accent);
                    Play("bell");
                    Changed(p);
                }
                if (p.callBell && minute - p.callBellSince > 45f && !flags.Contains("bellIgnored" + p.id))
                {
                    flags.Add("bellIgnored" + p.id);
                    Log($"{Now}  {p.name}'s call bell rang for 45 minutes before anyone came.", Palette.Warn);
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
                        Log($"{Now}  {p.name} climbed out of bed and fell. Her new hip dislocated.", Palette.Critical);
                        Say($"{p.name} has fallen!", Palette.Critical);
                        Play("alarm");
                        Changed(p);
                    }
                }

                if (p.doctorRequested && minute >= p.doctorArrivesAt && (!p.planPrescribed || (p.rapidResponse && !p.treated))) DoctorArrives(p);

                if (p.severity >= 0.97f && !p.inArrest)
                {
                    p.inArrest = true;
                    p.severity = 0.97f;
                    Play("alarm");
                    Changed(p);
                }
            }

            foreach (var s in staff)
            {
                if (s.arriveAt >= 0 && !s.present && minute >= s.arriveAt && s.leaveAt != -2f)
                {
                    s.present = true;
                    s.arriveAt = -1f;
                    Say($"{s.name} ({s.roleLabel}) has arrived on the ward", Palette.Cyan);
                    Changed(s);
                }
                if (!s.present) continue;
                s.fatigue = Mathf.Clamp01(s.fatigue + (s.Busy ? 0.075f : 0.03f) * dm / 60f);
                if (s.task != null && minute >= s.task.end) Complete(s);
                if (s.leaveAt >= 0 && minute >= s.leaveAt && s.task == null)
                {
                    s.present = false;
                    s.leaveAt = -2f;
                    Say($"{s.name} has left the ward", Palette.TextDim);
                    Changed(s);
                }
            }

            if (minute >= ShiftLength) { minute = ShiftLength; ended = true; }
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
