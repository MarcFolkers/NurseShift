using UnityEngine;

namespace NurseShift
{
    public enum Difficulty { Calm, Normal, Winter }

    /// <summary>Chosen difficulty (title screen), saved in PlayerPrefs, with the multipliers the systems read.</summary>
    public static class GameDifficulty
    {
        const string Key = "NurseShift.Difficulty";
        static bool loaded;
        static Difficulty level = Difficulty.Normal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; level = Difficulty.Normal; }

        public static Difficulty Level
        {
            get { if (!loaded) { level = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 0, 2); loaded = true; } return level; }
            set { level = value; loaded = true; PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }

        public static string Label(Difficulty d) => d == Difficulty.Calm ? L.T("Calm night") : d == Difficulty.Winter ? L.T("Winter pressure") : L.T("Normal");

        /// <summary>Scales how fast hidden deterioration runs (1 = normal).</summary>
        public static float Deterioration => Level == Difficulty.Calm ? 0.75f : Level == Difficulty.Winter ? 1.2f : 1f;
        /// <summary>Scales how often call bells ring (higher = more often).</summary>
        public static float BellRate => Level == Difficulty.Calm ? 0.75f : Level == Difficulty.Winter ? 1.25f : 1f;
        /// <summary>Minimum game minutes between two paced events (family, admissions, incidents, minigames).</summary>
        public static float EventGap => Level == Difficulty.Calm ? 60f : Level == Difficulty.Winter ? 30f : 42f;
        /// <summary>Chance that an optional random event happens at all when its slot comes up.</summary>
        public static float EventChance => Level == Difficulty.Calm ? 0.5f : Level == Difficulty.Winter ? 0.9f : 0.7f;
    }

    /// <summary>
    /// The pacing guard that keeps the night from becoming overwhelming. Every optional event (family call,
    /// new admission, incident, medication round prompt...) asks TryStart first and calls Finish when it is over.
    /// Only one paced event runs at a time, there is a minimum gap between them, and nothing new starts while
    /// the ward is already in trouble (arrest, rapid response, alarms, two or more bells, a dialog open).
    /// </summary>
    public static class Pacer
    {
        static float lastStart = -999f;
        static string active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { lastStart = -999f; active = null; }

        /// <summary>Call when a scene (shift) starts.</summary>
        public static void Reset() { lastStart = -999f; active = null; }

        public static string Active => active;

        /// <summary>Also counts the scripted dilemmas, so a paced event never lands right on top of one.</summary>
        public static void NoteDilemma(float minute) { lastStart = Mathf.Max(lastStart, minute - GameDifficulty.EventGap * 0.5f); }

        public static bool WardInTrouble(ShiftSim sim)
        {
            if (sim == null) return true;
            if (sim.modalOpen) return true;
            int bells = 0;
            foreach (var p in sim.patients)
            {
                if (!p.Active) continue;
                if (p.sitPending) return true;
                // a patient who is dying as expected (palliative, DNACPR) is cared for, not an emergency:
                // the team can still take breaks around them
                bool expected = p.dnacpr || p.condition == Condition.Palliative;
                if (p.inArrest && !expected) return true;
                if (p.onTelemetry && p.teleLevel == 2 && !p.teleAcked && !expected) return true;
                if (p.callBell) bells++;
            }
            return bells >= 2;
        }

        /// <summary>True (and marks the event as running) if a new paced event may start now.</summary>
        public static bool TryStart(ShiftSim sim, string id, float extraGap = 0f)
        {
            if (active != null || sim == null || sim.ended) return false;
            if (sim.minute < 20f || sim.minute > ShiftSim.ShiftLength - 25f) return false;
            if (sim.minute - lastStart < GameDifficulty.EventGap + extraGap) return false;
            if (WardInTrouble(sim)) return false;
            active = id;
            lastStart = sim.minute;
            return true;
        }

        public static void Finish(string id) { if (active == id) active = null; }
    }
}
