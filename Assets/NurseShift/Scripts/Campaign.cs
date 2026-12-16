using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NurseShift
{
    // ====================================================================== SAVE DATA

    /// <summary>Everything the career keeps between nights (PlayerPrefs "NurseShift.Campaign", JsonUtility).</summary>
    [Serializable]
    public class CampaignSave
    {
        public int version = 1;
        public bool started;                 // a career is in progress or finished
        public int night = 1;                // next night to play, 8 = week finished
        public int budget;
        public int earnedTotal;
        public int[] stars = new int[7];     // this career, best per night
        public int[] earned = new int[7];    // budget earned per night (replays only pay the difference)
        public int[] linaDelta = new int[7];
        public int[] trustDelta = new int[7];
        public int[] ruudDelta = new int[7];
        public List<string> story = new List<string>();     // "n:flag" entries, replaced on a replay
        public List<string> owned = new List<string>();     // upgrade ids, one entry per level
        public string ending = "";

        // kept across careers
        public List<string> badges = new List<string>();
        public int[] bestStars = new int[7];
        public int careersFinished;
    }

    public class NightResult
    {
        public int night;                    // 0 = free shift
        public float safety, team, integ, avg;
        public int stars;
        public string rank;
        public int earned, budget;
        public readonly List<string> earnLines = new List<string>();
        public readonly List<string> newBadges = new List<string>();
        public bool inspection, inspectionPassed;
        public bool weekFinished;
    }

    public class StoryMessage
    {
        public string kind;     // EMAIL, TEXT, HANDOVER, NOTE
        public string from, subject, body;
        public Color tint;
    }

    public class UpgradeDef
    {
        public string id, name, desc;
        public int price, maxLevel = 1;
        public bool consumable;
        public string glyph;
        public Color tint;
    }

    public class BadgeDef
    {
        public string id, name, desc, glyph;
        public Color tint;
    }

    public class NightDef
    {
        public int n;
        public string day, title, tagline;
        public string[] tonight;   // modifiers shown on the intro card
        public int difficulty;     // 1..5 for the dots
    }

    // ====================================================================== CAMPAIGN

    /// <summary>
    /// The seven-night career: story, difficulty per night, ward budget, upgrades, badges and the save.
    /// GameBootstrap calls <see cref="ApplyTo"/> right after sim.Setup(); everything else is driven by the UI.
    /// </summary>
    public static class Campaign
    {
        public const string Key = "NurseShift.Campaign";
        public const int Nights = 7;
        public const int StartLina = 3, StartTrust = 5;

        static CampaignSave save;
        static int queuedNight;
        static bool recorded;

        /// <summary>The career night being played in this scene, 0 = free shift.</summary>
        public static int CurrentNight { get; private set; }
        public static bool InCareerNight => CurrentNight > 0;
        public static bool CareerQueued => queuedNight > 0;
        public static NightResult LastResult { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            save = null;              // re-read from PlayerPrefs; the saved progress itself is untouched
            queuedNight = 0;
            CurrentNight = 0;
            recorded = false;
            LastResult = null;
        }

        // ------------------------------------------------------------------ save

        public static CampaignSave Save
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
                try { save = JsonUtility.FromJson<CampaignSave>(json); }
                catch (Exception) { save = null; }
            }
            if (save == null) save = new CampaignSave();
            Fix(ref save.stars); Fix(ref save.earned); Fix(ref save.linaDelta); Fix(ref save.trustDelta); Fix(ref save.ruudDelta); Fix(ref save.bestStars);
            if (save.story == null) save.story = new List<string>();
            if (save.owned == null) save.owned = new List<string>();
            if (save.badges == null) save.badges = new List<string>();
            if (save.ending == null) save.ending = "";
            save.night = Mathf.Clamp(save.night, 1, Nights + 1);
        }

        static void Fix(ref int[] a)
        {
            if (a != null && a.Length == Nights) return;
            var b = new int[Nights];
            if (a != null) for (int i = 0; i < Mathf.Min(a.Length, Nights); i++) b[i] = a[i];
            a = b;
        }

        public static void Persist()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Save));
            PlayerPrefs.Save();
        }

        public static bool HasCareer => Save.started && Save.night <= Nights;
        public static bool WeekFinished => Save.started && Save.night > Nights;
        public static int NextNight => Mathf.Clamp(Save.night, 1, Nights);

        public static int Lina { get { int v = StartLina; foreach (var d in Save.linaDelta) v += d; return Mathf.Clamp(v, 0, 10); } }
        public static int Trust { get { int v = StartTrust; foreach (var d in Save.trustDelta) v += d; return Mathf.Clamp(v, 0, 10); } }
        public static int Ruud { get { int v = 0; foreach (var d in Save.ruudDelta) v += d; return Mathf.Clamp(v, -3, 3); } }

        public static int TotalStars { get { int t = 0; foreach (var s in Save.stars) t += s; return t; } }

        public static bool Story(string flag)
        {
            foreach (var s in Save.story)
            {
                int i = s.IndexOf(':');
                if (i >= 0 && s.Length - i - 1 == flag.Length && s.EndsWith(flag, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ flow

        /// <summary>Wipes the career (badges and best stars stay) and starts night 1.</summary>
        public static void NewCareer()
        {
            var s = Save;
            s.started = true;
            s.night = 1;
            s.budget = 0;
            s.earnedTotal = 0;
            s.stars = new int[Nights];
            s.earned = new int[Nights];
            s.linaDelta = new int[Nights];
            s.trustDelta = new int[Nights];
            s.ruudDelta = new int[Nights];
            s.story.Clear();
            s.owned.Clear();
            s.ending = "";
            Persist();
            PlayNight(1);
        }

        /// <summary>Queues a career night and reloads the scene; the new scene opens on the story intro.</summary>
        public static void PlayNight(int n)
        {
            queuedNight = Mathf.Clamp(n, 1, Nights);
            ReloadScene();
        }

        /// <summary>Call from GameBootstrap.Restart(): a restart replays the same career night.</summary>
        public static void RequeueCurrent()
        {
            if (queuedNight == 0 && CurrentNight > 0) queuedNight = CurrentNight;
        }

        /// <summary>Back to the title screen (reload with nothing queued).</summary>
        public static void ToTitle()
        {
            queuedNight = 0;
            ReloadScene();
        }

        static void ReloadScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // ------------------------------------------------------------------ nights

        // NOTE: static tables keep English; translate where shown (L.T(def.title), L.T(u.name), L.T(b.desc)...).
        public static readonly NightDef[] NightDefs =
        {
            new NightDef { n = 1, day = "Monday", title = "First night in charge", difficulty = 2,
                tagline = "Six patients, three colleagues, one doctor for the whole hospital.",
                tonight = new[] { "The classic night: the ward exactly as Priya leaves it", "Sam, Lina and Joost are on with you" } },
            new NightDef { n = 2, day = "Tuesday", title = "One down", difficulty = 3,
                tagline = "Sam has called in sick. The rota hasn't noticed.",
                tonight = new[] { "Sam is off sick: no senior nurse", "Agency nurse Ruth arrives at 01:00", "Two new admissions" } },
            new NightDef { n = 3, day = "Wednesday", title = "The Vos family", difficulty = 3,
                tagline = "Mrs. Vos is getting worse after dark. Her son is on his way.",
                tonight = new[] { "Mrs. Vos is more confused and in more pain", "Her son Ruud will visit tonight", "Four new admissions" } },
            new NightDef { n = 4, day = "Thursday", title = "Winter pressure", difficulty = 5,
                tagline = "Flu season. The hospital is on black alert.",
                tonight = new[] { "Every patient is sicker (+5% severity, deteriorates 20% faster)", "The corridor bay is already full at 23:00", "ED will ask you for staff" } },
            new NightDef { n = 5, day = "Friday", title = "The locum", difficulty = 4,
                tagline = "Dr. Kemal is on leave. The locum has never seen this hospital.",
                tonight = new[] { "Doctor reviews take about 35 minutes longer", "Mr. Harris has been readmitted", "Phone orders from someone who doesn't know your patients" } },
            new NightDef { n = 6, day = "Saturday", title = "Inspection", difficulty = 3,
                tagline = "An inspector will be on the ward tonight. Unannounced, of course.",
                tonight = new[] { "The inspector shadows you and talks to your team", "Pass: +EUR 60 and your manager's trust", "Integrity counts double tonight" } },
            new NightDef { n = 7, day = "Sunday", title = "A quiet night", difficulty = 2,
                tagline = "Everyone is settled. Nothing could possibly happen.",
                tonight = new[] { "Patients deteriorate 40% slower...", "...except one", "The last night of your week" } },
        };

        /// <summary>The night's static definition. Its texts are English keys: show them with L.T(def.title) etc.</summary>
        public static NightDef Def(int n) => NightDefs[Mathf.Clamp(n, 1, Nights) - 1];

        /// <summary>Short day name for a night ("Mon" / "ma").</summary>
        public static string DayShort(int n) => L.T(Def(n).day.Substring(0, 3));

        // ------------------------------------------------------------------ upgrades

        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { id = "bankHca", name = "Bank HCA (one night)", price = 90, consumable = true, glyph = "+1", tint = Palette.ScrubHca,
                desc = "Book an extra healthcare assistant for the next night only. Obs, comfort and sitting with patients." },
            new UpgradeDef { id = "telemetry", name = "Telemetry box", price = 180, maxLevel = 2, glyph = "TM", tint = Palette.Cyan,
                desc = "+1 patient on continuous telemetry (heart rate and SpO2 at the station). Up to 2 extra." },
            new UpgradeDef { id = "obsMachine", name = "Rapid obs machine", price = 150, glyph = "OB", tint = Palette.Good,
                desc = "Your team's observations take 30% less time: 10 -> 7 minutes per set." },
            new UpgradeDef { id = "coffee", name = "Coffee machine", price = 80, glyph = "C", tint = Palette.Wood,
                desc = "A real one, in the staff room. Team morale +8% at the start of every night." },
            new UpgradeDef { id = "fallsMats", name = "Falls sensor mats", price = 130, glyph = "FM", tint = Palette.Warn,
                desc = "Falls risk builds 0.035 per hour slower (a calm patient's risk barely rises)." },
            new UpgradeDef { id = "bedAlarm", name = "Bed-exit alarms", price = 110, glyph = "!", tint = Palette.High,
                desc = "Alarms when a confused patient tries to get up (falls risk -0.12, max once per 30 min)." },
            new UpgradeDef { id = "training", name = "Training day", price = 120, maxLevel = 3, glyph = "T", tint = Palette.Calm,
                desc = "Nurses and HCAs +6% skill per level (Lina +9%). Faster, safer tasks." },
            new UpgradeDef { id = "rota", name = "Better rota", price = 140, glyph = "R", tint = Palette.Accent,
                desc = "No more quick returns. Everyone starts the night 12% less tired." },
        };

        public static UpgradeDef Upgrade(string id)
        {
            foreach (var u in Upgrades) if (u.id == id) return u;
            return null;
        }

        public static int Level(string id)
        {
            int n = 0;
            foreach (var o in Save.owned) if (o == id) n++;
            return n;
        }

        public static bool CanBuy(UpgradeDef u, out string why)
        {
            why = null;
            if (Level(u.id) >= u.maxLevel) { why = u.consumable ? L.T("Booked") : u.maxLevel > 1 ? L.T("Max level") : L.T("Owned"); return false; }
            if (Save.budget < u.price) { why = L.T("Not enough budget"); return false; }
            return true;
        }

        public static bool Buy(UpgradeDef u)
        {
            if (!CanBuy(u, out _)) return false;
            Save.budget -= u.price;
            Save.owned.Add(u.id);
            Persist();
            return true;
        }

        // ------------------------------------------------------------------ badges

        public static readonly BadgeDef[] Badges =
        {
            new BadgeDef { id = "safeHands", name = "Safe hands", glyph = "3*", tint = Palette.Accent, desc = "Earn 3 stars on a night" },
            new BadgeDef { id = "noFalls", name = "No falls", glyph = "NF", tint = Palette.Warn, desc = "Nobody fell all night" },
            new BadgeDef { id = "notAlone", name = "Nobody died alone", glyph = "H", tint = Palette.Calm, desc = "A dying patient had a peaceful death" },
            new BadgeDef { id = "byTheBook", name = "By the book", glyph = "N5", tint = Palette.High, desc = "Escalated every NEWS of 5 or more" },
            new BadgeDef { id = "happyTeam", name = "Kept the team happy", glyph = "TM", tint = Palette.Good, desc = "Team score 4.5 or higher" },
            new BadgeDef { id = "speakUp", name = "Speak up", glyph = "!", tint = Palette.Cyan, desc = "Challenged a dangerous order" },
            new BadgeDef { id = "justCulture", name = "Just culture", glyph = "JC", tint = Palette.Good, desc = "Reported a medication error" },
            new BadgeDef { id = "bells", name = "Every bell answered", glyph = "B", tint = Palette.Accent, desc = "No call bell rang for 45 minutes" },
            new BadgeDef { id = "integrity", name = "Integrity", glyph = "I", tint = Palette.Accent, desc = "Integrity score of 5" },
            new BadgeDef { id = "allBetter", name = "Everyone better", glyph = "+", tint = Palette.Good, desc = "Every patient recovering or improving at 07:00" },
            new BadgeDef { id = "week", name = "The week is done", glyph = "7", tint = Palette.Calm, desc = "Finish all seven nights of a career" },
            new BadgeDef { id = "matron", name = "Matron material", glyph = "M", tint = Palette.Critical, desc = "Finish a career with 18+ stars" },
        };

        public static BadgeDef Badge(string id)
        {
            foreach (var b in Badges) if (b.id == id) return b;
            return null;
        }

        public static bool HasBadge(string id) => Save.badges.Contains(id);

        // ------------------------------------------------------------------ ranks

        public static string NightRank(float avg)
        {
            if (avg >= 4.5f) return L.T("Matron material");
            if (avg >= 3.75f) return L.T("Ward sister");
            if (avg >= 3f) return L.T("Charge nurse");
            if (avg >= 2f) return L.T("Staff nurse");
            return L.T("Student nurse");
        }

        public static string CareerRank(int totalStars)
        {
            if (totalStars >= 19) return L.T("Matron");
            if (totalStars >= 15) return L.T("Ward sister");
            if (totalStars >= 10) return L.T("Charge nurse");
            if (totalStars >= 5) return L.T("Staff nurse");
            return L.T("Student nurse");
        }

        public static int StarsFor(float safety, float team, float integ, bool unexpectedDeath)
        {
            float avg = (safety + team + integ) / 3f;
            int s = avg >= 4f ? 3 : avg >= 3f ? 2 : avg >= 2f ? 1 : 0;
            if (unexpectedDeath) s = Mathf.Min(s, 1);
            return s;
        }

        // ------------------------------------------------------------------ scores (shared with the morning report)

        public static void Scores(ShiftSim sim, out float safety, out float team, out float integ)
        {
            safety = 5f;
            foreach (var p in sim.patients)
            {
                switch (sim.OutcomeOf(p))
                {
                    case ShiftSim.Outcome.Died: safety -= 2f; break;
                    case ShiftSim.Outcome.ICU: safety -= 1f; break;
                    case ShiftSim.Outcome.Fell: safety -= 1f; break;
                    case ShiftSim.Outcome.Unstable: safety -= 0.75f; break;
                    case ShiftSim.Outcome.DistressedDeath: safety -= 1f; break;
                }
            }
            int bells = 0;
            foreach (var f in sim.flags) if (f.StartsWith("bellIgnored")) bells++;
            safety -= bells * 0.25f;
            safety = Mathf.Clamp(Mathf.Round(safety * 2f) / 2f, 0, 5);

            float sum = 0; int n = 0;
            foreach (var s in sim.staff)
            {
                if (s.role == Role.Charge || s.role == Role.Float) continue;
                sum += s.morale * 4f + (1f - s.fatigue) * 1.5f;
                n++;
            }
            float avgTeam = n > 0 ? sum / n : 3f;
            team = Mathf.Clamp(avgTeam - sim.nearMisses * 0.5f - (sim.flags.Contains("pushedStaff") ? 0.5f : 0), 0, 5);
            team = Mathf.Round(team * 2f) / 2f;
            integ = Mathf.Round(sim.integrity / 20f * 2f) / 2f;
        }

        // ------------------------------------------------------------------ apply a night to a fresh sim

        /// <summary>Call right after sim.Setup(). Free shift: does nothing. Career night: patients, staff, upgrades, twists.</summary>
        public static void ApplyTo(ShiftSim sim)
        {
            CurrentNight = queuedNight;
            queuedNight = 0;
            recorded = false;
            LastResult = null;
            if (CurrentNight <= 0) { CurrentNight = 0; return; }
            int n = CurrentNight;

            ApplyRoster(sim, n);

            // ---- staff: Lina grows with the story
            var lina = sim.S("Lina");
            int conf = Lina;
            if (lina != null)
            {
                lina.skill = Mathf.Clamp(0.85f + (conf - StartLina) * 0.03f, 0.7f, 1.1f);
                lina.morale = Mathf.Clamp(0.6f + (conf - StartLina) * 0.04f, 0.3f, 0.92f);
                if (conf >= 7) lina.roleLabel = L.T("Nurse, growing into the job");
            }

            if (n == 2)
            {
                var sam = sim.S("Sam");
                if (sam != null) { sam.present = false; sam.leaveAt = -2f; sam.roleLabel = L.T("Off sick tonight"); }
                sim.AddStaff(new Staff { name = "Ruth", roleLabel = L.T("Agency nurse, from 01:00"), role = Role.Agency, scrub = Palette.ScrubAgency, skin = Palette.Skin[1], femaleHair = true, fatigue = 0.2f, morale = 0.55f, skill = 0.8f, present = false, arriveAt = 120f, stationSlot = 4 });
            }

            // ---- upgrades
            int lvlTraining = Level("training");
            foreach (var s in sim.staff)
            {
                if (lvlTraining > 0 && s.role != Role.Charge) s.skill += lvlTraining * (s.name == "Lina" ? 0.09f : 0.06f);
                if (Level("rota") > 0) s.fatigue = Mathf.Max(0.02f, s.fatigue - 0.12f);
                if (Level("coffee") > 0 && s.role != Role.Charge) s.morale = Mathf.Clamp01(s.morale + 0.08f);
            }
            if (Level("bankHca") > 0)
            {
                sim.AddStaff(new Staff { name = "Precious", roleLabel = L.T("Bank HCA (booked)"), role = Role.HCA, scrub = Palette.ScrubHca, skin = Palette.Skin[2], femaleHair = true, fatigue = 0.1f, morale = 0.75f, skill = 1f + lvlTraining * 0.06f, stationSlot = 5 });
            }
            sim.telemetrySlots += Level("telemetry");
            if (Level("obsMachine") > 0)
            {
                sim.TaskStarted += st =>
                {
                    if (st == null || st.task == null || st.role == Role.Charge || st.task.kind != TaskKind.Observe) return;
                    st.task.end = st.task.start + (st.task.end - st.task.start) * 0.7f;
                };
            }

            // ---- twists
            if (n == 4)
            {
                foreach (var p in sim.patients)
                {
                    p.severity = Mathf.Min(0.9f, p.severity + 0.05f);
                    if (p.trend > 0) p.trend *= 1.2f;
                }
                var nowak = Dilemmas.MakeNowak();
                nowak.handoverNote = L.T("Arrived from ED at 22:30 because there was nowhere else.") + " " + nowak.handoverNote;
                sim.AddPatient(nowak);
                nowak.nextBellAt = 35f;
                sim.flags.Add("tookNowak");
            }
            if (n == 5) sim.doctorQueue = 2;
            if (n == 7)
            {
                foreach (var p in sim.patients) if (p.shortName != "Brouwer" && p.trend > 0) p.trend *= 0.6f;
            }

            // 19:00 obs, re-taken with the night's physiology (same as ShiftSim.Setup)
            foreach (var p in sim.patients)
            {
                float sev = p.severity;
                p.severity = Mathf.Max(0f, p.severity - p.trend * 3.5f);
                sim.RecordObs(p, -240f);
                p.severity = sev;
            }

            // falls mats and bed-exit alarms need a tick
            if (Level("fallsMats") > 0 || Level("bedAlarm") > 0)
            {
                var go = new GameObject("Campaign runtime");
                var rt = go.AddComponent<CampaignRuntime>();
                rt.sim = sim;
                rt.mats = Level("fallsMats") > 0;
                rt.alarms = Level("bedAlarm") > 0;
            }

            sim.log.Clear();
            var d = Def(n);
            sim.Log(L.F("23:00  Night {0} of {1}, {2}: {3}. You take charge of Ward 4B: {4} patients.", n, Nights, L.T(d.day), L.T(d.title), sim.patients.Count), Palette.Calm);
        }

        static Patient ByCond(ShiftSim sim, Condition c)
        {
            foreach (var p in sim.patients) if (p.condition == c) return p;
            return null;
        }

        static void Recast(Patient p, string shortName, string name, int age, bool female, string diagnosis, string summary, string handover, float severity, float trend, int skin)
        {
            if (p == null) return;
            p.shortName = shortName; p.name = name; p.age = age; p.female = female;
            // the roster texts below are English keys, translated here
            p.diagnosis = L.T(diagnosis); p.summary = L.T(summary); p.handoverNote = L.T(handover);
            p.severity = severity; p.trend = trend;
            p.skin = Palette.Skin[Mathf.Clamp(skin, 0, Palette.Skin.Length - 1)];
        }

        static void Continue(Patient p, string summary, string handover, float severity, float trend)
        {
            if (p == null) return;
            p.summary = L.T(summary); p.handoverNote = L.T(handover); p.severity = severity; p.trend = trend;
        }

        static void ApplyRoster(ShiftSim sim, int n)
        {
            var sep = ByCond(sim, Condition.Sepsis);
            var gi = ByCond(sim, Condition.GIBleed);
            var vos = ByCond(sim, Condition.HipDelirium);
            var copd = ByCond(sim, Condition.COPD);
            var hf = ByCond(sim, Condition.HeartFailure);
            var pal = ByCond(sim, Condition.Palliative);

            switch (n)
            {
                case 2:
                    Recast(sep, "Yilmaz", "Ahmed Yilmaz", 72, false, "Pneumonia", "Sent in by his GP this evening. Coughing, a bit muddled.", "His wife says he 'hasn't eaten for two days'. Temperature 38.4 at 20:00.", 0.28f, 0.10f, 1);
                    Recast(hf, "Smit", "Ria Smit", 84, true, "Heart failure, swollen legs", "Admitted on Sunday, 4 kg above her usual weight.", "Water tablets increased today. Fluid limit 1.5 L - she keeps asking for tea.", 0.22f, 0.05f, 0);
                    Continue(gi, "Endoscopy today: a bleeding ulcer was clipped.", "Blood thinners stay on hold. Watch for black stools or a falling blood pressure.", 0.12f, 0.025f);
                    Continue(copd, "Better than Monday. Nebulisers 4-hourly.", "Still a CO2 retainer: target saturation 88-92%.", 0.30f, 0.035f);
                    Continue(vos, "Day 3 after her new hip. Still confused after dark.", "Settles with her glasses on and someone to talk to. High falls risk.", 0.15f, 0.02f);
                    if (Story("henkAlive"))
                    {
                        Continue(pal, "Comfort care only. DNACPR in place.", "Still with us. Anna slept in the chair. His breathing has changed since lunchtime.", 0.74f, 0.06f);
                        if (pal != null) { pal.familyPresent = true; pal.comfort = 60f; }
                    }
                    else Recast(pal, "Bos", "Wim Bos", 77, false, "Bowel cancer, end of life care", "Moved to comfort care today. DNACPR in place.", "His wife Els is on her way. He likes music on, quietly.", 0.58f, 0.055f, 0);
                    break;
                case 3:
                    Recast(sep, "Visser", "Johan Visser", 58, false, "Kidney infection, diabetic", "Admitted with back pain and high sugars.", "Says he feels 'fine, just tired'. Blood sugar 19 at 21:00.", 0.30f, 0.11f, 4);
                    Continue(hf, "Day 3. Ankles less swollen.", "Fluid limit 1.5 L. Weigh her at 06:00.", 0.20f, 0.045f);
                    Recast(gi, "Mulder", "Kees Mulder", 66, false, "Bleeding veins in the gullet (liver disease)", "Vomited blood in ED. Veins banded this afternoon.", "Liver disease. The bleeding can restart without warning.", 0.20f, 0.04f, 3);
                    Recast(copd, "Hendriks", "Nel Hendriks", 69, true, "COPD flare-up", "Lifelong smoker, keeps asking to go outside.", "Also a CO2 retainer! Target 88-92%. She hates the mask.", 0.33f, 0.04f, 0);
                    Recast(pal, "Bos", "Wim Bos", 77, false, "Bowel cancer, end of life care", "Comfort care. DNACPR in place.", "His wife Els goes home at night to feed the dog. He likes music on, quietly.", 0.64f, 0.055f, 0);
                    Continue(vos, "Day 4 after her new hip. Long-stay: waiting for a care plan.", "Worse tonight. Pulled out her drip at 18:00. Her son Ruud is upset and says he is coming in.", 0.24f, 0.035f);
                    if (vos != null) vos.comfort = 42f;
                    break;
                case 4:
                    Recast(sep, "de Jong", "Lotte de Jong", 45, true, "Flu, now sepsis", "Mother of three. Flu for a week, then a chest infection.", "Very anxious. Husband at home with the kids. Asks every hour if she can go home.", 0.32f, 0.12f, 0);
                    Recast(hf, "Peters", "Bram Peters", 81, false, "Heart failure, irregular heartbeat", "Fast irregular pulse and fluid on the lungs.", "Rate control started this afternoon. Weigh him at 06:00.", 0.28f, 0.07f, 4);
                    Continue(gi, "Day 2 after banding.", "Liver disease. The bleeding can restart without warning.", 0.18f, 0.04f);
                    Continue(copd, "Day 2. Still wheezy.", "CO2 retainer! Target 88-92%. Wants a cigarette.", 0.35f, 0.045f);
                    Recast(pal, "van Dijk", "Truus van Dijk", 90, true, "Frailty, end of life care", "Ninety. Stopped eating last week. Comfort care, DNACPR.", "Granddaughter Iris wants to be phoned 'if anything changes'.", 0.60f, 0.06f, 0);
                    Continue(vos, "Day 5. Long-stay: waiting for a care home bed.", Ruud >= 1 ? "Ruud now visits every evening. She is calmer when he's been." : "Still frightened after dark. Her son has not been back.", 0.20f, 0.025f);
                    break;
                case 5:
                    Recast(sep, "Bouzid", "Mohamed Bouzid", 63, false, "Cellulitis, spreading", "Red, hot leg. The redness is past the pen line drawn at 18:00.", "Penicillin allergy (rash). Taxi driver, wants to work on Monday.", 0.30f, 0.10f, 2);
                    Continue(hf, "Day 2. Pulse a bit slower.", "Rate control. Weigh him at 06:00.", 0.25f, 0.06f);
                    Recast(gi, "Willems", "Anouk Willems", 52, true, "Stomach bleed (painkillers)", "Took ibuprofen for her back for weeks. Black stools.", "Haemoglobin 82 this afternoon. One unit of blood given. Hates needles.", 0.18f, 0.04f, 3);
                    Recast(copd, "Harris", "Frank Harris", 71, false, "COPD flare-up (readmitted)", "Back again: went home Wednesday, readmitted this afternoon.", "CO2 retainer! Target 88-92%. The locum doesn't know him.", 0.38f, 0.045f, 0);
                    Continue(pal, "Comfort care, DNACPR.", "Iris came in after college and is staying tonight.", 0.70f, 0.06f);
                    if (pal != null && pal.shortName == "van Dijk") pal.familyPresent = true;
                    Continue(vos, "Day 6. Long-stay.", "Calmer in the evenings. Still a high falls risk.", 0.18f, 0.02f);
                    break;
                case 6:
                    Recast(sep, "Kok", "Eva Kok", 38, true, "Abscess after appendix surgery", "Day 3 after surgery. Spiking temperatures.", "Surgeons want to know at once if she goes above 38.5.", 0.28f, 0.10f, 0);
                    Recast(hf, "Smits", "Gerrit Smits", 76, false, "Heart failure", "Retired baker. Breathless lying flat.", "Up 2 kg since yesterday. Check his 22:00 water tablet was given.", 0.25f, 0.06f, 1);
                    Continue(gi, "Day 2. Two units of blood so far.", "Hates needles. Haemoglobin due at 06:00.", 0.15f, 0.035f);
                    Continue(copd, "Day 2. Settling.", "CO2 retainer! Target 88-92%.", 0.32f, 0.04f);
                    Recast(pal, "Meijer", "Joop Meijer", 85, false, "Heart failure, end of life care", "Chose comfort care with his family yesterday. DNACPR.", "His son Marco is staying in the family room.", 0.60f, 0.055f, 4);
                    Continue(vos, "Day 7. Moving to a care home next week.", "Settled most nights now. Still a falls risk.", 0.15f, 0.02f);
                    break;
                case 7:
                    Recast(sep, "Vermeer", "Daan Vermeer", 81, false, "Urine infection, settling", "Three days of antibiotics. Nearly ready to go home.", "Easy patient. Likes the radio.", 0.16f, 0.03f, 4);
                    Recast(hf, "Brouwer", "Elisabeth Brouwer", 74, true, "Social admission (husband in hospital)", "Can't manage alone at home this week. 'Nothing medical.'", "A bit breathless on the stairs, she says. Ankles swollen. No obs since 14:00.", 0.24f, 0.13f, 0);
                    Continue(gi, "Day 3. Haemoglobin stable.", "Going home tomorrow if bloods are fine.", 0.10f, 0.02f);
                    Continue(copd, "Day 3. Much better.", "CO2 retainer. Target 88-92%. Going home Tuesday.", 0.25f, 0.03f);
                    Continue(pal, "Comfort care, DNACPR.", "Marco is still here. Quiet day.", 0.70f, 0.05f);
                    Continue(vos, "Last night before the care home.", Ruud >= 1 ? "Ruud brought photos of her chickens. She smiled all afternoon." : "Nobody has visited today.", 0.12f, 0.015f);
                    break;
            }
        }

        /// <summary>Name of the dying patient's relative for dilemma text.</summary>
        public static string Relative(Patient p)
        {
            if (p == null) return L.T("the family");
            switch (p.shortName)
            {
                case "de Vries": return "Anna";
                case "Bos": return "Els";
                case "van Dijk": return "Iris";
                case "Meijer": return "Marco";
                default: return L.T("the family");
            }
        }

        public static string He(Patient p) => p != null && p.female ? L.Pick("she", "ze") : L.Pick("he", "hij");
        public static string His(Patient p) => p != null && p.female ? L.Pick("her", "haar") : L.Pick("his", "zijn");
        public static string Him(Patient p) => p != null && p.female ? L.Pick("her", "haar") : L.Pick("him", "hem");

        // ------------------------------------------------------------------ morning: record the night

        /// <summary>Called once by the morning report. Computes stars, budget, badges and story, and saves.</summary>
        public static NightResult RecordNight(ShiftSim sim)
        {
            if (recorded && LastResult != null) return LastResult;
            recorded = true;
            var s = Save;
            var r = new NightResult { night = CurrentNight };
            Scores(sim, out r.safety, out r.team, out r.integ);
            bool unexpectedDeath = false;
            foreach (var p in sim.patients) if (p.dead && p.condition != Condition.Palliative) unexpectedDeath = true;

            int n = CurrentNight;
            float integW = n == 6 ? 2f : 1f;
            r.avg = (r.safety + r.team + r.integ * integW) / (2f + integW);
            r.stars = r.avg >= 4f ? 3 : r.avg >= 3f ? 2 : r.avg >= 2f ? 1 : 0;
            if (unexpectedDeath) r.stars = Mathf.Min(r.stars, 1);
            r.rank = NightRank(r.avg);

            // ---- badges (any mode)
            var earnedBadges = new List<string>();
            if (r.stars >= 3) earnedBadges.Add("safeHands");
            bool fell = false, hasDelirium = false, peaceful = false, allBetter = true, anyEsc = false, missedEsc = false;
            foreach (var p in sim.patients)
            {
                var o = sim.OutcomeOf(p);
                if (p.fell) fell = true;
                if (p.condition == Condition.HipDelirium) hasDelirium = true;
                if (o == ShiftSim.Outcome.PeacefulDeath) peaceful = true;
                if (p.condition != Condition.Palliative && o != ShiftSim.Outcome.Recovering && o != ShiftSim.Outcome.Improving) allBetter = false;
                if (p.doctorRequested) anyEsc = true;
                if (p.Active && !p.dnacpr && p.hasObs && p.observedNews >= 5 && !p.doctorRequested) missedEsc = true;
            }
            foreach (var f in sim.flags) if (f.StartsWith("delayed")) missedEsc = true;
            if (!fell && hasDelirium) earnedBadges.Add("noFalls");
            if (peaceful) earnedBadges.Add("notAlone");
            if (anyEsc && !missedEsc) earnedBadges.Add("byTheBook");
            if (r.team >= 4.5f) earnedBadges.Add("happyTeam");
            if (sim.flags.Contains("challengedDoctor")) earnedBadges.Add("speakUp");
            if (sim.flags.Contains("errorReported")) earnedBadges.Add("justCulture");
            bool bellIgnored = false;
            foreach (var f in sim.flags) if (f.StartsWith("bellIgnored")) bellIgnored = true;
            if (!bellIgnored) earnedBadges.Add("bells");
            if (r.integ >= 5f) earnedBadges.Add("integrity");
            if (allBetter) earnedBadges.Add("allBetter");

            if (n > 0)
            {
                int i = n - 1;
                var f = sim.flags;

                // ---- inspection
                if (n == 6)
                {
                    r.inspection = true;
                    r.inspectionPassed = r.safety >= 3f && r.team >= 2.5f && r.integ >= 3.5f && !f.Contains("story.inspTidy") && !unexpectedDeath;
                    f.Add(r.inspectionPassed ? "story.inspectionGood" : "story.inspectionBad");
                }

                // ---- story stats for this night (replays replace them)
                int lina = 0, trust = 0, ruud = 0;
                if (f.Contains("errorReported")) { lina += 2; trust += 1; }
                if (f.Contains("coverUp") && !f.Contains("cameClean")) { lina -= 3; trust -= 3; }
                if (f.Contains("story.linaThanked")) lina += 1;
                if (f.Contains("story.linaLed")) lina += 2;
                if (f.Contains("story.linaAlone")) lina += 1;
                if (f.Contains("story.linaShielded")) lina -= 1;
                if (f.Contains("story.linaMentor")) lina += 1;
                if (f.Contains("story.inspLina")) lina += 2;
                if (f.Contains("story.linaStays") || f.Contains("story.linaReference")) lina += 1;
                if (f.Contains("pushedStaff")) lina -= 1;
                if (r.stars >= 2) trust += 1;
                if (r.stars == 0) trust -= 1;
                if (unexpectedDeath) trust -= 1;
                if (f.Contains("story.inspectionGood")) trust += 2;
                if (f.Contains("story.inspectionBad")) trust -= 2;
                if (f.Contains("story.helpedED")) trust += 1;
                if (f.Contains("story.locumBriefed")) trust += 1;
                if (f.Contains("story.ruudHeard")) ruud += 2;
                if (f.Contains("story.ruudDoctor")) ruud += 1;
                if (f.Contains("story.ruudSecurity")) ruud -= 2;
                s.linaDelta[i] = lina; s.trustDelta[i] = trust; s.ruudDelta[i] = ruud;

                string prefix = n + ":";
                s.story.RemoveAll(x => x.StartsWith(prefix));
                foreach (var fl in f) if (fl.StartsWith("story.")) s.story.Add(prefix + fl.Substring(6));
                foreach (var key in new[] { "errorReported", "coverUp", "cameClean", "annaHonest", "annaPromise", "samHome", "samStayed", "challengedDoctor", "refusedNowak", "pushedStaff" })
                    if (f.Contains(key)) s.story.Add(prefix + key);
                var henk = sim.P("de Vries");
                if (n == 1 && henk != null && henk.Active) s.story.Add(prefix + "henkAlive");
                if (n == 1 && henk != null && sim.OutcomeOf(henk) == ShiftSim.Outcome.PeacefulDeath) s.story.Add(prefix + "henkPeaceful");
                var vos = sim.P("Vos");
                if (vos != null && vos.fell) s.story.Add(prefix + "vosFell");

                // ---- stars
                s.stars[i] = Mathf.Max(s.stars[i], r.stars);
                s.bestStars[i] = Mathf.Max(s.bestStars[i], r.stars);

                // ---- budget
                int baseEarn = 40, scoreEarn = Mathf.RoundToInt(10f * (r.safety + r.team + r.integ)), starEarn = 20 * r.stars;
                int inspEarn = r.inspectionPassed ? 60 : 0, trustEarn = 5 * Trust;
                r.earnLines.Add(L.F("Night shift allowance<pos=70%>{0}", baseEarn));
                r.earnLines.Add(L.F("Scores ({0:0.#} + {1:0.#} + {2:0.#}) x 10<pos=70%>{3}", r.safety, r.team, r.integ, scoreEarn));
                r.earnLines.Add(L.F(r.stars == 1 ? "{0} star x 20<pos=70%>{1}" : "{0} stars x 20<pos=70%>{1}", r.stars, starEarn));
                if (r.inspection) r.earnLines.Add(L.F(r.inspectionPassed ? "Inspection passed<pos=70%>{0}" : "Inspection failed<pos=70%>{0}", inspEarn));
                r.earnLines.Add(L.F("Manager's trust ({0}/10) x 5<pos=70%>{1}", Trust, trustEarn));
                int total = baseEarn + scoreEarn + starEarn + inspEarn + trustEarn;

                // consumables are used up
                s.owned.RemoveAll(x => { var u = Upgrade(x); return u != null && u.consumable; });

                if (n + 1 > s.night) s.night = n + 1;
                if (n == Nights)
                {
                    earnedBadges.Add("week");
                    if (TotalStars >= 18) earnedBadges.Add("matron");
                    s.ending = BuildEnding();
                    s.careersFinished++;
                    r.weekFinished = true;
                }

                // new badges pay a bonus
                foreach (var b in earnedBadges) if (!s.badges.Contains(b)) { s.badges.Add(b); r.newBadges.Add(b); }
                if (r.newBadges.Count > 0) { r.earnLines.Add(L.F("New badges x 15<pos=70%>{0}", 15 * r.newBadges.Count)); total += 15 * r.newBadges.Count; }

                // a replay only pays what it beats
                int pay = Mathf.Max(0, total - s.earned[i]);
                if (s.earned[i] > 0) r.earnLines.Add(L.F("Already paid for this night<pos=70%>-{0}", total - pay));
                s.earned[i] = Mathf.Max(s.earned[i], total);
                s.budget += pay;
                s.earnedTotal += pay;
                r.earned = pay;
                r.budget = s.budget;
            }
            else
            {
                foreach (var b in earnedBadges) if (!s.badges.Contains(b)) { s.badges.Add(b); r.newBadges.Add(b); }
            }

            Persist();
            LastResult = r;
            return r;
        }

        // ------------------------------------------------------------------ story text

        static string Pick(bool c, string a, string b) => c ? a : b;

        public static List<StoryMessage> IntroMessages(int n)
        {
            var l = new List<StoryMessage>();
            int lina = Lina, trust = Trust;
            int prevStars = n >= 2 ? Save.stars[n - 2] : 0;
            StoryMessage Email(string subject, string body) => new StoryMessage { kind = "EMAIL", from = L.T("Marieke Jansen, ward manager"), subject = subject, body = body, tint = Palette.Accent };
            StoryMessage Text(string from, string body) => new StoryMessage { kind = "TEXT", from = from, subject = "", body = body, tint = Palette.Good };
            StoryMessage Handover(string body) => new StoryMessage { kind = "HANDOVER", from = L.T("Priya, day charge nurse"), subject = L.T("Notes for tonight"), body = body, tint = Palette.Calm };

            switch (n)
            {
                case 1:
                    l.Add(Email(L.T("Your first week in charge"),
                        L.T("Welcome to the night charge role! I know you have been waiting for this.\n\nSeven nights, Monday to Sunday. I won't be on the ward, but I read every handover. Use your team, escalate early, and be honest when things go wrong - I can fix almost anything except a secret.\n\nCome and see me next Monday at nine.")));
                    l.Add(Text("Lina", L.T("omg you're in charge tonight?? I'm on too. Still a bit scared of the drug round tbh. See you at 11")));
                    break;
                case 2:
                    l.Add(Email(L.T("Monday night, and tonight"),
                        Pick(prevStars >= 2, L.T("I read Monday's handover. Good work - the day team said the ward was in safe hands."), L.T("I read Monday's handover. A hard first night. We'll talk about it on Monday; for now, rest and go again.")) +
                        Pick(Story("errorReported"), "\n\n" + L.T("Thank you for reporting Lina's medication error. That's exactly the culture we want."), "") +
                        Pick(Story("coverUp") && !Story("cameClean"), "\n\n" + L.T("Something on the Bakker drug chart doesn't add up. I'm sure there's an explanation."), "") +
                        "\n\n" + L.T("Bad news: Sam has called in sick. The staffing office found an agency nurse, Ruth, but not before 01:00.")));
                    l.Add(Story("henkAlive")
                        ? Handover(L.T("Henk de Vries is still with us. Anna slept in the chair; please look after her too. Two new admissions in beds 1 and 5. Mr. Bakker had his endoscopy."))
                        : Handover((Story("henkPeaceful") ? L.T("Anna sent a card for 'the night nurse'.") : L.T("Mr. de Vries died on your shift.")) + " " + L.T("Mr. Bos is new and dying; his wife Els is on her way. Two more new admissions in beds 1 and 5.")));
                    l.Add(Text("Lina", Pick(lina >= 4, L.T("Sam's off?! Ok. I can do this. Can I take more patients tonight? I want to learn"), L.T("Sam's off?? I don't know if I can do this without him"))));
                    break;
                case 3:
                    l.Add(Handover(L.T("Mrs. Vos had an awful day. She pulled out her drip and hit a physio. Her son Ruud saw a bruise on her arm and he is FURIOUS. He says he's coming in tonight to 'see what you lot do at night'.\n\nFour new admissions. Sorry.")));
                    l.Add(Email(L.T("Mrs. Vos's family"), L.T("Ruud Vos phoned me twice today. Please listen to him - he is frightened, not dangerous. If he wants to make a complaint, he can.") + " " + Pick(trust >= 6, L.T("I trust your judgement."), L.T("Please keep it calm."))));
                    break;
                case 4:
                    l.Add(Email(L.T("BLACK ALERT - all wards"), L.T("The hospital is on black alert: flu, three wards closed, 31 patients waiting in ED.\n\nEvery ward will run hot tonight. ED may ask for staff. Please help where you safely can, and tell me where you can't.") + "\n\n" + Pick(Level("bankHca") > 0, L.T("I saw you booked a bank HCA. Good call."), L.T("No bank staff left anywhere, I'm afraid."))));
                    l.Add(Text("Joost", L.T("Snow on the bike path. I'll be there. Bringing stroopwafels")));
                    break;
                case 5:
                    l.Add(Handover(L.T("Dr. Kemal is on leave. Tonight's doctor is a locum, Dr. Weiss. Nice man, has never worked here, doesn't know where anything is. Reviews will be slow.\n\nFrank Harris is back! Went home Wednesday, readmitted this afternoon. You know his oxygen rules. The locum doesn't.")));
                    l.Add(Text("Lina", Pick(lina >= 6, L.T("Weiss asked ME where the crash trolley was. I knew!! Ok see you tonight boss"), lina <= 2 ? L.T("Not sure I'm coming in tonight. I'll be there. Probably.") : L.T("Locum tonight :/ at least we know Frank"))));
                    break;
                case 6:
                    l.Add(Email(L.T("Unannounced inspection"), L.T("The inspectors are in the hospital this weekend. One of them, Mr. de Wit, will be on 4B tonight.\n\nDon't put on a show. Show them how you actually work. They are looking for honesty, safe care and a team that can speak up.") + "\n\n" + Pick(trust >= 7, L.T("I'm not worried about you."), trust <= 3 ? L.T("We need this to go well. Please.") : L.T("Good luck."))));
                    l.Add(Text("Joost", L.T("Inspector?? Do I need to iron my scrubs")));
                    break;
                case 7:
                    l.Add(Text("Lina", Pick(lina >= 6, L.T("Last night of the week! Quiet one tonight, everyone's settled. Proud of us"), L.T("Last one. Everyone's settled. Can't wait to sleep"))));
                    l.Add(Email(L.T("Monday 09:00"), L.T("Last night of your week. The ward is calm - Priya says 'boring'. Enjoy it.\n\nOne new admission: Mrs. Brouwer, a social admission while her husband is in hospital. 'Nothing medical', according to ED.\n\nSee you Monday at nine. Bring your thoughts on the week.")));
                    break;
            }
            return l;
        }

        /// <summary>
        /// The ending in the current language: each line of the stored English ending is a dictionary key,
        /// so a save made in English reads in Dutch too.
        /// </summary>
        public static string EndingText()
        {
            string en = string.IsNullOrEmpty(Save.ending) ? BuildEnding() : Save.ending;
            if (!L.NL) return en;
            var lines = en.Split('\n');
            for (int i = 0; i < lines.Length; i++) if (lines[i].Length > 0) lines[i] = L.T(lines[i]);
            return string.Join("\n", lines);
        }

        /// <summary>Ending text for the whole week, in English (stored in the save after night 7). Show it with <see cref="EndingText"/>.</summary>
        public static string BuildEnding()
        {
            int stars = TotalStars, trust = Trust, lina = Lina, ruud = Ruud;
            var sb = new System.Text.StringBuilder();
            string title;
            if (stars >= 18 && trust >= 6) title = "The leadership programme";
            else if (stars >= 11 && trust >= 4) title = "Night charge nurse";
            else if (Story("coverUp") && !Story("cameClean")) title = "A conversation with HR";
            else title = "Another week with a mentor";
            sb.Append(title).Append('\n');

            if (title == "The leadership programme")
                sb.Append("Monday, 09:00. Marieke closes the door and smiles. \"The day team asks for you by name. The inspector wrote two pages about your ward. I've put you forward for the leadership programme - matron one day, if you want it.\"");
            else if (title == "Night charge nurse")
                sb.Append("Monday, 09:00. \"It wasn't perfect,\" Marieke says, \"and it never is. But you kept them safe and you kept your team. The night charge post is yours if you want it.\"");
            else if (title == "A conversation with HR")
                sb.Append("Monday, 09:00. There is someone from HR in Marieke's office. The Bakker drug chart is on the table between them.");
            else
                sb.Append("Monday, 09:00. Marieke pours two coffees. \"This is the hardest job on the ward. Another week with Sam beside you, and then we'll try again. Everybody's first week looks like this.\"");

            sb.Append("\n\n");
            if (lina >= 7) sb.Append("Lina applied for the charge nurse course in spring. On her application, under 'who taught you the most', she wrote your name.");
            else if (lina <= 1) sb.Append("Lina handed in her notice two months later. 'It's not the work,' she said. 'It's that I was always scared.'");
            else sb.Append("Lina stayed on 4B. She still checks the drug chart twice, and still asks when she's not sure. Good.");

            sb.Append("\n\n");
            if (ruud >= 1) sb.Append("Mrs. Vos moved to a care home near her old farm. Ruud brought the night team a tin of biscuits and a photo of the chickens.");
            else if (ruud <= -1) sb.Append("Ruud Vos's complaint about the night staff is still open. His mother never really settled.");
            else sb.Append("Mrs. Vos moved to a care home. On her last morning she waved at the night team and called them all 'nurse'.");
            return sb.ToString();
        }
    }

    // ====================================================================== RUNTIME UPGRADES

    /// <summary>Falls sensor mats and bed-exit alarms: small per-frame nudges on public patient state.</summary>
    public class CampaignRuntime : MonoBehaviour
    {
        public ShiftSim sim;
        public bool mats, alarms;
        float lastMinute = -1f;
        readonly Dictionary<Patient, float> nextAlarm = new Dictionary<Patient, float>();

        void Update()
        {
            if (sim == null || sim.ended) return;
            if (lastMinute < 0f) { lastMinute = sim.minute; return; }
            float dm = sim.minute - lastMinute;
            lastMinute = sim.minute;
            if (dm <= 0f) return;
            foreach (var p in sim.patients)
            {
                if (!p.Active || p.fell || p.condition != Condition.HipDelirium) continue;
                if (mats && !p.sitter) p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.035f * dm / 60f);
                if (alarms && !p.sitter && p.fallRisk > 0.28f)
                {
                    nextAlarm.TryGetValue(p, out float at);
                    if (sim.minute >= at)
                    {
                        nextAlarm[p] = sim.minute + 30f;
                        p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.12f);
                        sim.Say(L.F("Bed-exit alarm: {0} is trying to get up", p.name), Palette.Accent);
                        sim.Play("alert");
                        sim.Log(L.F("{0}  The bed-exit alarm went off for {1}. Someone got there in time.", sim.Now, p.name), Palette.Calm);
                        sim.Changed(p);
                    }
                }
            }
        }
    }
}
