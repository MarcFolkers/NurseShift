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
            return string.Join(", ", n.Take(n.Count - 1)) + L.T(" and ") + n[n.Count - 1];
        }

        /// <summary>Why this person cannot go on break now (null = they can).</summary>
        public static string CanSend(ShiftSim sim, Staff s)
        {
            Bind(sim);
            if (s == null || !s.present) return L.T("Not on the ward");
            if (sim.ended) return L.T("The shift is over");
            if (onBreak != null)
            {
                string until = ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute);
                return onBreak == s ? L.F("On break until {0}", until) : L.F("One at a time: {0} is on break until {1}", onBreak.name, until);
            }
            if (HadBreak(s)) return s == sim.Charge ? L.F("You already had a break at {0}", ShiftSim.Clock(hadBreakAt[s])) : L.F("{0} already had a break at {1}", s.name, ShiftSim.Clock(hadBreakAt[s]));
            if (sim.minute < 45f) return L.T("Too early: let the ward settle first");
            if (sim.minute > ShiftSim.ShiftLength - 50f) return L.F("Too late: {0} is nearly here", ShiftSim.NextTeam);
            if (s.Busy) return s == sim.Charge ? L.F("You are busy ({0})", s.task.label) : L.F("{0} is busy ({1})", s.name, s.task.label);
            if (Pacer.WardInTrouble(sim)) return L.T("Not now: the ward needs everyone (emergency, alarm or bells ringing)");
            int others = sim.staff.Count(o => o != s && o.present && o != sim.Charge);
            if (s == sim.Charge)
            {
                if (!sim.staff.Any(o => o != s && o.present && (o.role == Role.Nurse || o.role == Role.Agency)))
                    return L.T("A registered nurse must hold the bleep while you are off the ward");
            }
            else if (others < 1) return L.T("Nobody else would be left on the floor with you");
            return null;
        }

        // ------------------------------------------------------------------ actions

        public static bool Send(ShiftSim sim, Staff s)
        {
            var why = CanSend(sim, s);
            if (why != null) { sim.Say(why, Palette.TextDim); sim.Play("deny"); return false; }
            sim.Occupy(s, BreakMinutes, L.T(BreakLabel));
            if (s.task == null) return false;
            onBreak = s;
            breakTask = s.task;
            breakStart = sim.minute;
            sim.Play("click");
            if (s == sim.Charge)
            {
                var holder = sim.staff.FirstOrDefault(o => o != s && o.present && (o.role == Role.Nurse || o.role == Role.Agency));
                sim.Say(holder != null ? L.F("{0} holds the bleep. Thirty minutes off your feet.", holder.name) : L.T("A colleague holds the bleep. Thirty minutes off your feet."), Palette.Calm);
                sim.Log(holder != null ? L.F("{0}  You took a 30-minute break; {1} held the bleep.", sim.Now, holder.name) : L.F("{0}  You took a 30-minute break.", sim.Now), Palette.Calm);
            }
            else
            {
                sim.Say(L.F("{0} goes for a 30-minute break. Back at {1}.", s.name, ShiftSim.Clock(breakTask.end)), Palette.Calm);
                sim.Log(L.F("{0}  You sent {1} on a 30-minute break.", sim.Now, s.name), Palette.Calm);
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
                if (s.present && s.task != null && s.task != breakTask && (s.task.label == BreakLabel || s.task.label == L.T(BreakLabel)) && !hadBreakAt.ContainsKey(s))
                    hadBreakAt[s] = sim.minute;

            if (onBreak != null && onBreak.task != breakTask) EndBreak(sim);
            if (sim.ended) return;

            if (!reminded && sim.minute >= ReminderAt)
            {
                reminded = true;
                var waiting = sim.staff.Where(s => Owed(sim, s) && !HadBreak(s) && s != onBreak).ToList();
                if (waiting.Count > 0)
                {
                    sim.Say(waiting.Count == 1
                        ? L.F("{0} hasn't had a break yet. Send them from the ward computer, one at a time, before {1}.", Names(waiting), ShiftSim.Clock(DeadlineAt))
                        : L.F("{0} haven't had a break yet. Send them from the ward computer, one at a time, before {1}.", Names(waiting), ShiftSim.Clock(DeadlineAt)), Palette.Calm);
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
                    sim.Log(L.F("{0}  {1} has worked five hours without a break.", sim.Now, s.name), Palette.Warn);
                }
                if (none.Count > 0)
                    sim.Say(none.Count == 1 ? L.F("{0} has had no break all night. It shows.", Names(none)) : L.F("{0} have had no break all night. It shows.", Names(none)), Palette.Warn);
                else if (owed.Count > 0)
                {
                    sim.TeamMorale(0.03f);
                    sim.Log(L.F("{0}  Everyone on the team had a proper break before {1}.", sim.Now, ShiftSim.Clock(DeadlineAt)), Palette.Good);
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
                if (s == sim.Charge) sim.Say(L.T("Back from your break. The ward looks a little sharper."), Palette.Good);
                else sim.Say(L.F("{0} is back from break, with some colour in their face.", s.name), Palette.Good);
            }
            else
            {
                int mins = Mathf.RoundToInt(rested);
                sim.Say(s == sim.Charge ? L.F("Your break was cut short after {0} min. It doesn't count as a break.", mins) : L.F("{0}'s break was cut short after {1} min. It doesn't count as a break.", s.name, mins), Palette.TextDim);
                sim.Log(s == sim.Charge ? L.F("{0}  Your break was cut short after {1} minutes.", sim.Now, mins) : L.F("{0}  {1}'s break was cut short after {2} minutes.", sim.Now, s.name, mins), Palette.TextDim);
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
                ? (onBreak == sim.Charge
                    ? L.F("You are on break until {0}", ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute))
                    : L.F("{0} is on break until {1}", onBreak.name, ShiftSim.Clock(breakTask != null ? breakTask.end : sim.minute)))
                : L.F("{0} of {1} on duty have had a break  ·  one at a time, 30 min", had, team.Count);
            yield return new ActionMenu.Item
            {
                label = L.T("Team breaks"),
                hint = hint,
                act = () =>
                {
                    var g = GameBootstrap.Instance;
                    if (g != null) g.ShowMenu(L.T("Ward computer"), L.T("Team breaks"), BreakBoard(sim), BreakItems(sim), Palette.Calm);
                }
            };
        }

        static string BreakBoard(ShiftSim sim)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(L.F("Everyone needs 30 minutes off the ward. One at a time, and not while the ward is in trouble. Plan them before {0}.", ShiftSim.Clock(DeadlineAt)));
            return sb.ToString();
        }

        static List<ActionMenu.Item> BreakItems(ShiftSim sim)
        {
            var items = new List<ActionMenu.Item>();
            foreach (var s in sim.staff.Where(x => Colleague(sim, x) && x.present))
            {
                var st = s;
                string why = CanSend(sim, st);
                string tired = L.F("tiredness {0}%", Mathf.RoundToInt(st.fatigue * 100f));
                items.Add(new ActionMenu.Item
                {
                    label = HadBreak(st) ? L.F("{0}  <size=70%><color={1}>break taken</color></size>", st.name, UIKit.Hex(Palette.Good)) : L.F("Send {0} on a 30-min break", st.name),
                    hint = (why ?? L.T("Back rested in half an hour")) + "  ·  " + tired,
                    enabled = why == null,
                    act = () => Send(sim, st),
                });
            }
            var you = sim.Charge;
            string ywhy = CanSend(sim, you);
            items.Add(new ActionMenu.Item
            {
                label = HadBreak(you) ? L.F("You  <size=70%><color={0}>break taken</color></size>", UIKit.Hex(Palette.Good)) : L.T("Take your own 30-min break"),
                hint = (ywhy ?? L.T("A nurse holds the bleep; time runs fast")) + "  ·  " + L.F("tiredness {0}%", Mathf.RoundToInt(you.fatigue * 100f)),
                enabled = ywhy == null,
                act = () => Send(sim, you),
            });
            items.Add(new ActionMenu.Item { label = L.T("Back"), hint = "", act = null });
            return items;
        }

        // ------------------------------------------------------------------ morning report

        /// <summary>One line for the morning report.</summary>
        public static string SummaryLine(ShiftSim sim)
        {
            Bind(sim);
            var colleagues = sim.staff.Where(s => Colleague(sim, s) && (firstSeen.ContainsKey(s) || hadBreakAt.ContainsKey(s))).ToList();
            if (colleagues.Count == 0) return L.T("You worked alone tonight.");
            var got = colleagues.Where(HadBreak).ToList();
            var without = sim.staff.Where(s => missed.Contains(s) && !HadBreak(s)).ToList();
            string you = HadBreak(sim.Charge) ? L.T(" You took one too.") : "";
            if (got.Count == 0) return L.F("Nobody on the team had a break tonight.{0}", you);
            if (without.Count == 0) return L.F("Breaks: {0} got a proper break.{1}", Names(got), you);
            return L.F("Breaks: {0} got a proper break; {1} worked the night without one.{2}", Names(got), Names(without), you);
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
