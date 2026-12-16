using System;
using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    public enum GameLanguage { English, Dutch }

    /// <summary>
    /// Tiny localization layer. All game text is written in English in code and wrapped in L.T("...") or
    /// L.F("... {0} ...", args). In Dutch mode the English string is looked up in a dictionary that the
    /// NL_*.cs files fill through partial methods; anything missing falls back to English (and is logged
    /// once in the editor). The language is stored in PlayerPrefs and the scene reloads when it changes,
    /// so never translate inside static field initialisers: translate where the text is built or shown.
    /// </summary>
    public static partial class L
    {
        const string PrefKey = "NurseShift.Language";
        static bool? nl;
        static Dictionary<string, string> dict;
        static HashSet<string> missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { nl = null; missing = null; }

        /// <summary>True when the game is being played in Dutch.</summary>
        public static bool NL
        {
            get { if (nl == null) nl = PlayerPrefs.GetInt(PrefKey, 0) == 1; return nl.Value; }
        }

        public static GameLanguage Language
        {
            get => NL ? GameLanguage.Dutch : GameLanguage.English;
            set { nl = value == GameLanguage.Dutch; PlayerPrefs.SetInt(PrefKey, nl.Value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Translate a fixed English string.</summary>
        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en) || !NL) return en;
            var d = Dict();
            if (d.TryGetValue(en, out var t)) return t;
            // Try without surrounding whitespace so "  label" and "label" share one entry.
            var trimmed = en.Trim();
            if (trimmed.Length != en.Length && d.TryGetValue(trimmed, out t)) return en.Replace(trimmed, t);
            NoteMissing(en);
            return en;
        }

        /// <summary>Translate an English format string ("{0} needs you") and fill in the arguments.</summary>
        public static string F(string enFormat, params object[] args)
        {
            var fmt = T(enFormat);
            try { return string.Format(fmt, args); }
            catch (FormatException)
            {
                Debug.LogWarning("[L] Bad format for: " + enFormat + " -> " + fmt);
                return string.Format(enFormat, args);
            }
        }

        /// <summary>Pick between an English and a Dutch string inline, for short one-offs.</summary>
        public static string Pick(string en, string nlText) => NL ? nlText : en;

        /// <summary>Translate an enum value via its English name (e.g. a condition or role).</summary>
        public static string E(Enum value) => T(value.ToString());

        static Dictionary<string, string> Dict()
        {
            if (dict != null) return dict;
            dict = new Dictionary<string, string>(4096, StringComparer.Ordinal);
            AddCore(dict);
            AddUI(dict);
            AddWorld(dict);
            AddStory(dict);
            AddEvents(dict);
            AddCareer(dict);
            AddExtras(dict);
            AddRound6(dict);
            return dict;
        }

        static void NoteMissing(string en)
        {
#if UNITY_EDITOR
            if (missing == null) missing = new HashSet<string>();
            if (missing.Add(en)) Debug.Log("[L] Missing Dutch text: \"" + en + "\"");
#endif
        }

        // Each NL_*.cs file implements one of these. Unimplemented ones compile away.
        static partial void AddCore(Dictionary<string, string> d);    // Model, ShiftSim, Ward, Pacer, GameBootstrap, Palette, Art, AudioFx
        static partial void AddUI(Dictionary<string, string> d);      // UI/* screens, HUD, board, settings, walk UI
        static partial void AddWorld(Dictionary<string, string> d);   // World/* interactions, telemetry, NPCs, jobs, props
        static partial void AddStory(Dictionary<string, string> d);   // Dilemmas, LearnCards, HandoverGame
        static partial void AddEvents(Dictionary<string, string> d);  // WardEvents, MedRound, TeamBreaks, Atmosphere
        static partial void AddCareer(Dictionary<string, string> d);  // Campaign, CampaignUI, Records
        static partial void AddExtras(Dictionary<string, string> d);  // anything else
        static partial void AddRound6(Dictionary<string, string> d);  // response team, NEWS nudges, learning book
    }
}
