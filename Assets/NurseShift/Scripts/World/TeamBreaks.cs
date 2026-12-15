using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// Night-shift breaks. From the ward computer the charge nurse sends one colleague at a time on a 30-minute break
    /// (sim.Occupy "On break"): fatigue drops a lot, morale rises a little. Colleagues who have had no break by 04:00
    /// (five hours into the shift) lose morale and get more tired; a gentle reminder comes at 02:30.
    /// Breaks are refused while the ward is in trouble (Pacer.WardInTrouble). The break given in the 05:30 "tears"
    /// dilemma (also labelled "On break") is recognised and counted.
    /// </summary>
    public static class TeamBreaks
    {
        public const float BreakMinutes = 30f;
        public const float ReminderAt = 210f;   // 02:30 on a night shift
        public const float DeadlineAt = 300f;   // 04:00 on a night shift
        public const string BreakLabel = "On break";
        const float FullRestShare = 0.6f;       // a break cut short before 60% does not count as a break

        static ShiftSim bound;
        static Staff onBreak;
        static StaffTask breakTask;
        static float breakStart;
        static bool reminded, deadlineDone;
        static readonly Dictionary<Staff, float> hadBreakAt = new Dictionary<Staff, float>();
        static readonly Dictionary<Staff, float> firstSeen = new Dictionary<Staff, float>();
        static readonly HashSet<Staff> missed = new HashSet<Staff>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bound = null; Clear(); }

        static void Clear()
        {
            onBreak = null; breakTask = null; breakStart = 0f;
            reminded = false; deadlineDone = false;
            hadBreakAt.Clear(); firstSeen.Clear(); missed.Clear();
        }

        /// <summary>Statics follow the current ShiftSim: a new shift (new sim) starts with a clean slate.</summary>
        static void Bind(ShiftSim sim)
        {
            if (sim == null || ReferenceEquals(bound, sim)) return;
            bound = sim;
            Clear();
        }

        /// <summary>Call once per shift (GameBootstrap.Awake, after the sim and canvas exist).</summary>
        public static void Install(ShiftSim sim, Transform canvas)
        {
            Bind(sim);
            var d = canvas.gameObject.AddComponent<TeamBreaksDriver>();
            d.sim = sim;
            d.canvas = canvas;
        }

        // ------------------------------------------------------------------ queries

        public static Staff OnBreak => onBreak;
        public static bool HadBreak(Staff s) => s != null && hadBreakAt.ContainsKey(s);

        static bool Colleague(ShiftSim sim, Staff s) => s != null && s != sim.Charge && s.role != Role.Charge;

        /// <summary>Colleagues who are owed a break by the deadline: on the ward from early on and not leaving early.</summary>
        static bool Owed(ShiftSim sim, Staff s)
        {
            if (!Colleague(sim, s) || !s.present || s.leaveAt >= 0f) return false;
            return firstSeen.TryGetValue(s, out var m) && m <= 60f;
        }

        static string Names(List<Staff> l)
        {
            var n = l.Select(s => s.name).ToList();
            if (n.Count == 0) return "";
            if (n.Count == 1) return n[0];
            return string.Join(", ", n.Take(n.Count - 1)) + " and " + n[n.Count - 1];
        }

        /// <summary>Why this person cannot go on break now (null = they can).</summary>
        public static string CanSend(ShiftSim sim, Staff s)
        {
            Bind(sim);
            if (s == null || !s.present) return "Not on the ward";
            if (sim.ended) return "The shift is over";
            if (onBreak != null) return onBreak == s ? $"On break until {ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute)}" : $"One at a time: {onBreak.name} is on break until {ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute)}";
            if (HadBreak(s)) return $"{(s == sim.Charge ? "You" : s.name)} already had a break at {ShiftSim.Clock(hadBreakAt[s])}";
            if (sim.minute < 45f) return "Too early: let the ward settle first";
            if (sim.minute > ShiftSim.ShiftLength - 50f) return $"Too late: {ShiftSim.NextTeam} is nearly here";
            if (s.Busy) return $"{(s == sim.Charge ? "You are" : s.name + " is")} busy ({s.task.label})";
            if (Pacer.WardInTrouble(sim)) return "Not now: the ward needs everyone (emergency, alarm or bells ringing)";
            int others = sim.staff.Count(o => o != s && o.present && o != sim.Charge);
            if (s == sim.Charge)
            {
                if (!sim.staff.Any(o => o != s && o.present && (o.role == Role.Nurse || o.role == Role.Agency)))
                    return "A registered nurse must hold the bleep while you are off the ward";
            }
            else if (others < 1) return "Nobody else would be left on the floor with you";
            return null;
        }

        // ------------------------------------------------------------------ actions

        public static bool Send(ShiftSim sim, Staff s)
        {
            var why = CanSend(sim, s);
            if (why != null) { sim.Say(why, Palette.TextDim); sim.Play("deny"); return false; }
            sim.Occupy(s, BreakMinutes, BreakLabel);
            if (s.task == null) return false;
            onBreak = s;
            breakTask = s.task;
            breakStart = sim.minute;
            sim.Play("click");
            if (s == sim.Charge)
            {
                var holder = sim.staff.FirstOrDefault(o => o != s && o.present && (o.role == Role.Nurse || o.role == Role.Agency));
                sim.Say($"{(holder != null ? holder.name : "A colleague")} holds the bleep. Thirty minutes off your feet.", Palette.Calm);
                sim.Log($"{sim.Now}  You took a 30-minute break{(holder != null ? $"; {holder.name} held the bleep" : "")}.", Palette.Calm);
            }
            else
            {
                sim.Say($"{s.name} goes for a 30-minute break. Back at {ShiftSim.Clock(breakTask.end)}.", Palette.Calm);
                sim.Log($"{sim.Now}  You sent {s.name} on a 30-minute break.", Palette.Calm);
            }
            return true;
        }

        /// <summary>Per-frame bookkeeping (TeamBreaksDriver calls this).</summary>
        public static void Tick(ShiftSim sim, Transform canvas)
        {
            if (sim == null) return;
            Bind(sim);
            foreach (var s in sim.staff)
                if (s.present && !firstSeen.ContainsKey(s)) firstSeen[s] = sim.minute;

            // a break given elsewhere (the 05:30 "tears" dilemma) counts too
            foreach (var s in sim.staff)
                if (s.present && s.task != null && s.task != breakTask && s.task.label == BreakLabel && !hadBreakAt.ContainsKey(s))
                    hadBreakAt[s] = sim.minute;

            if (onBreak != null && onBreak.task != breakTask) EndBreak(sim);
            if (sim.ended) return;

            if (!reminded && sim.minute >= ReminderAt)
            {
                reminded = true;
                var waiting = sim.staff.Where(s => Owed(sim, s) && !HadBreak(s) && s != onBreak).ToList();
                if (waiting.Count > 0)
                {
                    sim.Say($"{Names(waiting)} {(waiting.Count == 1 ? "hasn't" : "haven't")} had a break yet. Send them from the ward computer, one at a time, before {ShiftSim.Clock(DeadlineAt)}.", Palette.Calm);
                    LearnCards.Show(canvas, "breaks");
                }
            }

            if (!deadlineDone && sim.minute >= DeadlineAt)
            {
                deadlineDone = true;
                var owed = sim.staff.Where(s => Owed(sim, s)).ToList();
                var none = owed.Where(s => !HadBreak(s) && s != onBreak).ToList();
                foreach (var s in none)
                {
                    missed.Add(s);
                    sim.Morale(s, -0.12f);
                    s.fatigue = Mathf.Min(1f, s.fatigue + 0.1f);
                    sim.Log($"{sim.Now}  {s.name} has worked five hours without a break.", Palette.Warn);
                }
                if (none.Count > 0)
                    sim.Say($"{Names(none)} {(none.Count == 1 ? "has" : "have")} had no break all night. It shows.", Palette.Warn);
                else if (owed.Count > 0)
                {
                    sim.TeamMorale(0.03f);
                    sim.Log($"{sim.Now}  Everyone on the team had a proper break before {ShiftSim.Clock(DeadlineAt)}.", Palette.Good);
                }
            }
        }

        static void EndBreak(ShiftSim sim)
        {
            var s = onBreak;
            var t = breakTask;
            onBreak = null;
            breakTask = null;
            float rested = Mathf.Clamp(Mathf.Min(sim.minute, t.end) - breakStart, 0f, BreakMinutes);
            float share = rested / BreakMinutes;
            s.fatigue = Mathf.Max(0f, s.fatigue - 0.4f * share);
            sim.Morale(s, 0.08f * share);
            if (share >= FullRestShare)
            {
                hadBreakAt[s] = breakStart;
                missed.Remove(s);
                if (s == sim.Charge) sim.Say("Back from your break. The ward looks a little sharper.", Palette.Good);
                else sim.Say($"{s.name} is back from break, with some colour in their face.", Palette.Good);
            }
            else
            {
                sim.Say($"{(s == sim.Charge ? "Your" : s.name + "'s")} break was cut short after {Mathf.RoundToInt(rested)} min. It doesn't count as a break.", Palette.TextDim);
                sim.Log($"{sim.Now}  {(s == sim.Charge ? "Your" : s.name + "'s")} break was cut short after {Mathf.RoundToInt(rested)} minutes.", Palette.TextDim);
            }
            sim.Changed(s);
        }

        // ------------------------------------------------------------------ ward computer

        /// <summary>Extra items for the ward computer menu (like WardJobs.ComputerItems).</summary>
        public static IEnumerable<ActionMenu.Item> ComputerItems(ShiftSim sim)
        {
            Bind(sim);
            var team = sim.staff.Where(s => Colleague(sim, s) && s.present).ToList();
            if (team.Count == 0) yield break;
            int had = team.Count(HadBreak);
            string hint = onBreak != null
                ? $"{(onBreak == sim.Charge ? "You are" : onBreak.name + " is")} on break until {ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute)}"
                : $"{had} of {team.Count} on duty have had a break  ·  one at a time, 30 min";
            yield return new ActionMenu.Item
            {
                label = "Team breaks",
                hint = hint,
                act = () =>
                {
                    var g = GameBootstrap.Instance;
                    if (g != null) g.ShowMenu("Ward computer", "Team breaks", BreakBoard(sim), BreakItems(sim), Palette.Calm);
                }
            };
        }

        static string BreakBoard(ShiftSim sim)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"Everyone needs 30 minutes off the ward. One at a time, and not while the ward is in trouble. Plan them before {ShiftSim.Clock(DeadlineAt)}.");
            return sb.ToString();
        }

        static List<ActionMenu.Item> BreakItems(ShiftSim sim)
        {
            var items = new List<ActionMenu.Item>();
            foreach (var s in sim.staff.Where(x => Colleague(sim, x) && x.present))
            {
                var st = s;
                string why = CanSend(sim, st);
                string tired = $"tiredness {Mathf.RoundToInt(st.fatigue * 100f)}%";
                items.Add(new ActionMenu.Item
                {
                    label = HadBreak(st) ? $"{st.name}  <size=70%><color={UIKit.Hex(Palette.Good)}>break taken</color></size>" : $"Send {st.name} on a 30-min break",
                    hint = (why ?? "Back rested in half an hour") + "  ·  " + tired,
                    enabled = why == null,
                    act = () => Send(sim, st),
                });
            }
            var you = sim.Charge;
            string ywhy = CanSend(sim, you);
            items.Add(new ActionMenu.Item
            {
                label = HadBreak(you) ? $"You  <size=70%><color={UIKit.Hex(Palette.Good)}>break taken</color></size>" : "Take your own 30-min break",
                hint = (ywhy ?? "A nurse holds the bleep; time runs fast") + $"  ·  tiredness {Mathf.RoundToInt(you.fatigue * 100f)}%",
                enabled = ywhy == null,
                act = () => Send(sim, you),
            });
            items.Add(new ActionMenu.Item { label = "Back", hint = "", act = null });
            return items;
        }

        // ------------------------------------------------------------------ morning report

        /// <summary>One line for the morning report.</summary>
        public static string SummaryLine(ShiftSim sim)
        {
            Bind(sim);
            var colleagues = sim.staff.Where(s => Colleague(sim, s) && (firstSeen.ContainsKey(s) || hadBreakAt.ContainsKey(s))).ToList();
            if (colleagues.Count == 0) return "You worked alone tonight.";
            var got = colleagues.Where(HadBreak).ToList();
            var without = sim.staff.Where(s => missed.Contains(s) && !HadBreak(s)).ToList();
            string you = HadBreak(sim.Charge) ? " You took one too." : "";
            if (got.Count == 0) return $"Nobody on the team had a break tonight.{you}";
            if (without.Count == 0) return $"Breaks: {Names(got)} got a proper break.{you}";
            return $"Breaks: {Names(got)} got a proper break; {Names(without)} worked the night without one.{you}";
        }
    }

    /// <summary>Drives TeamBreaks.Tick each frame (lives on the canvas, dies with the scene).</summary>
    public class TeamBreaksDriver : MonoBehaviour
    {
        [System.NonSerialized] public ShiftSim sim;
        [System.NonSerialized] public Transform canvas;

        void Update()
        {
            if (sim == null) return;
            TeamBreaks.Tick(sim, canvas);
        }
    }
}
