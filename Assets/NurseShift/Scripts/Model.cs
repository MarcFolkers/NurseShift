using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    public enum Avpu { Alert, Confused, Voice, Pain, Unresponsive }

    public enum Condition { Sepsis, GIBleed, HipDelirium, COPD, HeartFailure, Palliative, ChestPain }

    public enum TaskKind { Observe, Comfort, Escalate, Treat, Sitter, Busy }

    public enum Role { Charge, Nurse, HCA, Agency, Float }

    /// <summary>Why a telemetry trace is lying: the patient moved, or the finger probe slipped off.</summary>
    public enum TeleArtefact { None, Motion, ProbeOff }

    /// <summary>Telemetry outcomes for the morning report (ShiftSim.telemetry, ShiftSim.TelemetryReportLines).</summary>
    public class TelemetryStats
    {
        public int attached;        // times a box was put on a patient
        public int goodChoices;     // clinically suited patients monitored
        public int poorChoices;     // e.g. a dying patient put on a monitor
        public int alarms;          // real red alarms
        public int falseAlarms;     // red alarms caused by artefact
        public int earlyCatches;    // real red alarms answered at the bedside within 15 minutes
        public int missedAlarms;    // real red alarms left ringing for 30 minutes
        public int leadsPulled;     // confused patients pulling their wires off
        public int arrestsSeen;     // arrests shown on the monitor the moment they happened
    }

    public struct Vitals
    {
        public float rr, spo2, sbp, hr, temp;
        public Avpu avpu;
        public bool onO2;

        public static Vitals Lerp(Vitals a, Vitals b, float t)
        {
            return new Vitals
            {
                rr = Mathf.Lerp(a.rr, b.rr, t),
                spo2 = Mathf.Lerp(a.spo2, b.spo2, t),
                sbp = Mathf.Lerp(a.sbp, b.sbp, t),
                hr = Mathf.Lerp(a.hr, b.hr, t),
                temp = Mathf.Lerp(a.temp, b.temp, t),
                avpu = Avpu.Alert,
                onO2 = a.onO2
            };
        }
    }

    /// <summary>National Early Warning Score 2 (Royal College of Physicians, 2017).</summary>
    public static class News2
    {
        public static int Rr(float v) { int r = Mathf.RoundToInt(v); return r <= 8 ? 3 : r <= 11 ? 1 : r <= 20 ? 0 : r <= 24 ? 2 : 3; }

        public static int Spo2(float v, bool onO2, bool scale2)
        {
            int s = Mathf.RoundToInt(v);
            if (!scale2) return s <= 91 ? 3 : s <= 93 ? 2 : s <= 95 ? 1 : 0;
            if (s <= 83) return 3;
            if (s <= 85) return 2;
            if (s <= 87) return 1;
            if (s <= 92 || !onO2) return 0;
            if (s <= 94) return 1;
            if (s <= 96) return 2;
            return 3;
        }

        public static int Air(bool onO2) => onO2 ? 2 : 0;
        public static int Sbp(float v) { int s = Mathf.RoundToInt(v); return s <= 90 ? 3 : s <= 100 ? 2 : s <= 110 ? 1 : s <= 219 ? 0 : 3; }
        public static int Hr(float v) { int h = Mathf.RoundToInt(v); return h <= 40 ? 3 : h <= 50 ? 1 : h <= 90 ? 0 : h <= 110 ? 1 : h <= 130 ? 2 : 3; }
        public static int Conscious(Avpu a) => a == Avpu.Alert ? 0 : 3;
        public static int Temp(float t) { float v = Mathf.Round(t * 10f) / 10f; return v <= 35.0f ? 3 : v <= 36.0f ? 1 : v <= 38.0f ? 0 : v <= 39.0f ? 1 : 2; }

        public static int Score(Vitals v, bool scale2)
        {
            return Rr(v.rr) + Spo2(v.spo2, v.onO2, scale2) + Air(v.onO2) + Sbp(v.sbp) + Hr(v.hr) + Conscious(v.avpu) + Temp(v.temp);
        }

        public static string Guidance(int news)
        {
            if (news >= 7) return L.T("EMERGENCY - call the rapid response team");
            if (news >= 5) return L.T("URGENT - doctor review within the hour");
            if (news >= 3) return L.T("Increase observations, inform nurse in charge");
            return L.T("Routine ward care");
        }
    }

    public class Patient
    {
        public int id;
        public string name, shortName, diagnosis, summary, handoverNote, planText, treatText, comfortText;
        public int age;
        public bool female;
        public Condition condition;
        public bool scale2, dnacpr;

        // hidden physiology
        public float severity;      // 0 = well, 1 = arrest
        public float trend;         // severity per hour
        public float extraTrend;    // added by decisions (med error, wrong oxygen...)
        public Vitals best, worst;

        // what the team knows
        public bool hasObs;
        public Vitals observed;
        public int observedNews;
        public float lastObsMin = -240f;
        public bool notesKnown;

        public float comfort = 70f;
        public bool callBell;
        public float callBellSince, nextBellAt;

        public bool doctorRequested, planPrescribed, treated, rapidResponse;
        public bool sitPending;     // the rapid response team has been called and has not reached the bed yet
        public bool reReview;       // the doctor was called again after an earlier review (the patient got worse)
        public int sitCalls;        // how often the rapid response team came tonight
        public float doctorArrivesAt;

        public bool sitter, sedated, nearStation, fell, onHighFlow;
        public float fallRisk;

        public bool dead, icu, cprDone, familyPresent, diedAlone;
        public float deathMinute;
        public bool inArrest;

        public int bedIndex;
        public Color blanket, skin;
        public bool alertPending;   // new obs scored 5+ and the team has not been prompted yet
        public float softAlertAt = -1f;   // minute a NEWS 5-6 was flagged without a pop-up (a doctor is due within the hour)

        // cardiac telemetry (see the telemetry section in ShiftSim)
        public bool onTelemetry, leadsOff;
        public float teleStart = float.MaxValue;   // the box streams from this minute (leads take a few minutes to attach)
        public TeleArtefact teleArtefact;
        public float teleArtefactUntil, teleNextArtefact;
        public int teleLevel;                       // what the monitor shows: 0 quiet, 1 advisory (yellow), 2 alarm (red)
        public bool teleFalse, teleAcked, teleJudged;
        public float teleAlarmSince = -999f, teleLastAlarm = -999f, teleLastAdvisory = -999f, teleCalmSince;
        public float teleHr, teleSpo2, teleRr;      // last numbers streamed to the central monitor

        public bool TeleLive(float minute) => onTelemetry && !leadsOff && Active && minute >= teleStart;
        public bool TelePairing(float minute) => onTelemetry && !leadsOff && minute < teleStart;
        public static bool SuitsTelemetry(Condition c) => c == Condition.ChestPain || c == Condition.HeartFailure || c == Condition.Sepsis || c == Condition.GIBleed;

        public bool Active => !dead && !icu;

        public Vitals TrueVitals(float minute)
        {
            float t = Mathf.Pow(Mathf.Clamp01(severity), 1.2f);
            var v = Vitals.Lerp(best, worst, t);
            float n = Mathf.PerlinNoise(id * 13.7f, minute * 0.05f) - 0.5f;
            v.rr += n * 2f;
            v.hr += n * 6f;
            v.sbp -= n * 6f;
            v.spo2 = Mathf.Clamp(v.spo2 + n, 70f, 100f);
            v.temp += n * 0.2f;
            v.onO2 = best.onO2 || onHighFlow || (treated && (condition == Condition.COPD || condition == Condition.HeartFailure));
            if (onHighFlow) v.spo2 = Mathf.Min(99f, v.spo2 + 8f);

            if (severity > 0.88f) v.avpu = Avpu.Voice;
            else if (severity > 0.7f) v.avpu = Avpu.Confused;
            else v.avpu = Avpu.Alert;
            if (condition == Condition.HipDelirium && (comfort < 40f || sedated) && !sitter) v.avpu = sedated ? Avpu.Voice : Avpu.Confused;
            if (condition == Condition.COPD && onHighFlow && severity > 0.55f) v.avpu = Avpu.Voice;
            return v;
        }

        public float ObsAge(float minute) => minute - lastObsMin;
        public bool ObsStale(float minute) => !hasObs || ObsAge(minute) > 150f;
    }

    public class StaffTask
    {
        public TaskKind kind;
        public Patient patient;
        public float start, end;
        public string label;
    }

    public class Staff
    {
        public string name, roleLabel;
        public Role role;
        public Color scrub, skin;
        public bool femaleHair;
        public float fatigue, morale, skill = 1f;
        public bool present = true;
        public float leaveAt = -1f, arriveAt = -1f;
        public StaffTask task;
        public int stationSlot;

        public bool Busy => task != null;
        public bool Available => present && task == null;

        public bool CanDo(TaskKind k)
        {
            if (role == Role.HCA || role == Role.Float) return k == TaskKind.Observe || k == TaskKind.Comfort || k == TaskKind.Sitter;
            return true;
        }

        public float DurationFor(float baseMinutes)
        {
            return baseMinutes * (1f + fatigue * 0.6f) / Mathf.Max(0.4f, skill);
        }
    }

    public class LogEntry
    {
        public float minute;
        public string text;
        public Color color;
    }

    public class Choice
    {
        public string label, hint, outcome;
        public System.Action apply;
        public System.Func<bool> available;
    }

    public class Dilemma
    {
        public string id, speaker, title, body;
        public Color tint;
        public System.Func<bool> trigger;
        public System.Func<Dilemma> build; // late binding for dynamic text
        public List<Choice> choices = new List<Choice>();
        public bool repeatable;
        public Patient focus;
    }
}
