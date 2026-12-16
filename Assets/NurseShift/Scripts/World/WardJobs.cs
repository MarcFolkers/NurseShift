using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// Quiet-moment work: real charge-nurse jobs that keep the ward safe when nothing is ringing.
    /// Each job has a place on the ward, takes a few minutes and pays off in safety, integrity or team morale.
    /// The comfort round is repeatable: look in on every patient within an hour and the ward settles.
    /// </summary>
    public static class WardJobs
    {
        public class Job
        {
            public string id, title, where;
            public bool Done(ShiftSim sim) => sim.flags.Contains(id);
        }

        public static readonly Job[] Jobs =
        {
            new Job { id = "trolleyChecked", title = "Check the crash trolley", where = "station" },
            new Job { id = "job:fridge", title = "Log the fridge temperature", where = "medication room" },
            new Job { id = "job:cd", title = "Controlled drugs count (with a nurse)", where = "medication room" },
            new Job { id = "job:linen", title = "Restock the linen", where = "sluice" },
            new Job { id = "job:plans", title = "Update the care plans", where = "ward computer" },
            new Job { id = "job:teach", title = "Teach Lina: NEWS2 and SBAR", where = "ward computer" },
        };

        public const float RoundWindow = 60f, RoundCooldown = 90f;

        static string Hex(Color c) => UIKit.Hex(c);

        public static void Install(GameBootstrap g, WardView ward, ShiftSim sim, Transform canvas)
        {
            var root = ward.root;

            SimpleInteractable.Make(root, "Fridge", new Vector3(2.7f, 1.0f, 9.45f),
                () => sim.flags.Contains("job:fridge") ? L.T("Drug fridge") + " <color=" + Hex(Palette.Good) + ">" + L.T("(logged)") + "</color>" : L.T("Log the drug fridge temperature"),
                () =>
                {
                    if (sim.flags.Contains("job:fridge")) { sim.Say(L.T("Logged: 4.2 °C, between 2 and 8. All good."), Palette.Good); return; }
                    sim.flags.Add("job:fridge");
                    sim.Occupy(sim.Charge, 3, L.T("Logging the fridge temperature"));
                    sim.Integrity(1.5f);
                    sim.Say(L.T("Fridge 4.2 °C. Logged and signed. Insulin and antibiotics are safe."), Palette.Good);
                    sim.Log(L.F("{0}  You logged the drug fridge temperature.", sim.Now), Palette.Good);
                }, 1.4f);

            SimpleInteractable.Make(root, "CD cupboard", new Vector3(4.0f, 1.3f, 10.0f),
                () => sim.flags.Contains("job:cd") ? L.T("Controlled drugs") + " <color=" + Hex(Palette.Good) + ">" + L.T("(counted)") + "</color>" : L.T("Controlled drugs count") + "  ·  <color=" + Hex(Palette.TextDim) + ">" + L.T("needs a second nurse") + "</color>",
                () =>
                {
                    if (sim.flags.Contains("job:cd")) { sim.Say(L.T("The CD book balances. Two signatures."), Palette.Good); return; }
                    var buddy = sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency));
                    if (buddy == null) { sim.Say(L.T("A CD count needs two registered nurses. Nobody is free right now."), Palette.TextDim); sim.Play("deny"); return; }
                    sim.flags.Add("job:cd");
                    sim.Occupy(sim.Charge, 6, L.T("Controlled drugs count"));
                    sim.Occupy(buddy, 6, L.T("CD count with you"));
                    sim.Integrity(2.5f);
                    sim.Say(L.F("You and {0} count every ampoule. The book balances.", buddy.name), Palette.Good);
                    sim.Log(L.F("{0}  You did the controlled drugs count with {1}.", sim.Now, buddy.name), Palette.Good);
                }, 1.4f);

            SimpleInteractable.Make(root, "Linen shelves", new Vector3(6.4f, 1.0f, 6.4f),
                () => sim.flags.Contains("job:linen") ? L.T("Linen") + " <color=" + Hex(Palette.Good) + ">" + L.T("(stocked)") + "</color>" : L.T("Restock the linen trolley"),
                () =>
                {
                    if (sim.flags.Contains("job:linen")) { sim.Say(L.T("The trolley is full. Sheets, gowns, pads."), Palette.Good); return; }
                    sim.flags.Add("job:linen");
                    sim.Occupy(sim.Charge, 5, L.T("Restocking linen"));
                    sim.TeamMorale(0.03f);
                    sim.Say(L.T("Linen stocked. Nobody will hunt for a sheet at 4 a.m."), Palette.Good);
                }, 1.4f);

            canvas.gameObject.AddComponent<WardJobsHud>().Init(g, ward, sim, canvas);
        }

        /// <summary>Extra items for the ward computer menu.</summary>
        public static IEnumerable<ActionMenu.Item> ComputerItems(ShiftSim sim)
        {
            if (!sim.flags.Contains("job:plans"))
                yield return new ActionMenu.Item
                {
                    label = L.T("Update the care plans (8 min)"), hint = L.T("Falls, pressure areas, DNACPR: written down so the day team knows"),
                    act = () =>
                    {
                        sim.flags.Add("job:plans");
                        sim.Occupy(sim.Charge, 8, L.T("Updating care plans"));
                        sim.Integrity(2f);
                        sim.Say(L.T("Care plans up to date. Nothing lives only in your head now."), Palette.Good);
                        sim.Log(L.F("{0}  You updated the care plans.", sim.Now), Palette.Good);
                    }
                };
            var lina = sim.S("Lina");
            if (lina != null && !sim.flags.Contains("job:teach"))
            {
                bool free = lina.Available && sim.Charge.Available;
                yield return new ActionMenu.Item
                {
                    label = L.T("Teach Lina: NEWS2 and SBAR (10 min)"), hint = free ? L.T("She gets faster and more confident tonight") : L.T("Lina is busy right now"),
                    enabled = free,
                    act = () =>
                    {
                        sim.flags.Add("job:teach");
                        sim.Occupy(sim.Charge, 10, L.T("Teaching Lina"));
                        sim.Occupy(lina, 10, L.T("Learning with you"));
                        lina.skill += 0.12f;
                        sim.Morale(lina, 0.08f);
                        sim.Say(L.T("Lina: \"So a NEWS of 5 means I call, not wait. Got it.\""), Palette.Good);
                        sim.Log(L.F("{0}  You taught Lina NEWS2 and SBAR.", sim.Now), Palette.Good);
                    }
                };
            }
        }
    }

    /// <summary>The quiet-moment card on the left, plus the comfort-round tracker.</summary>
    public class WardJobsHud : MonoBehaviour
    {
        GameBootstrap g;
        WardView ward;
        ShiftSim sim;
        CanvasGroup group;
        TextMeshProUGUI text;
        readonly HashSet<Patient> visited = new HashSet<Patient>();
        float roundStart = -1f, lastRound = -999f;
        float alpha;

        public void Init(GameBootstrap gb, WardView w, ShiftSim s, Transform canvas)
        {
            g = gb; ward = w; sim = s;
            var card = UIKit.Card(canvas, "Ward jobs", Palette.A(Palette.Panel, 0.86f), Palette.A(Palette.PanelLine, 0.9f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 40), new Vector2(540, 270));
            outer.SetAsFirstSibling();
            group = outer.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            text = UIKit.Text(card.transform, "", 16, Palette.Text);
            text.lineSpacing = 4;
            text.textWrappingMode = TextWrappingModes.NoWrap;   // one line per job; shrinks to fit instead of wrapping
            text.rectTransform.Fill(18f);
        }

        bool Quiet()
        {
            foreach (var p in sim.patients)
                if (p.Active && (p.callBell || p.inArrest || (p.onTelemetry && p.teleLevel == 2 && !p.teleAcked))) return false;
            return true;
        }

        void Update()
        {
            if (sim == null || g == null) return;
            TrackRound();
            bool show = g.Started && !g.UiOpen && !sim.ended && sim.Charge.task == null && Quiet();
            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            group.alpha = alpha;
            if (alpha <= 0f) return;

            var sb = new System.Text.StringBuilder();
            sb.Append($"<color={UIKit.Hex(Palette.Accent)}><b>" + L.T("QUIET MOMENT") + $"</b></color>  <color={UIKit.Hex(Palette.TextDim)}>· " + L.T("jobs that keep a ward safe") + "</color>\n");
            int done = 0;
            foreach (var j in WardJobs.Jobs)
            {
                bool d = j.Done(sim);
                if (d) done++;
                if (j.id == "job:teach" && sim.S("Lina") == null) continue;
                sb.Append(d
                    ? $"<color={UIKit.Hex(Palette.Good)}>•</color> <color={UIKit.Hex(Palette.TextDim)}><s>{L.T(j.title)}</s></color>\n"
                    : $"<color={UIKit.Hex(Palette.TextDim)}>•</color> {L.T(j.title)}  <size=13><color={UIKit.Hex(Palette.TextDim)}>{L.T(j.where)}</color></size>\n");
            }
            int active = sim.patients.Count(p => p.Active);
            if (roundStart >= 0f)
            {
                int left = Mathf.Max(0, Mathf.CeilToInt(WardJobs.RoundWindow - (sim.minute - roundStart)));
                sb.Append($"\n<color={UIKit.Hex(Palette.Cyan)}><b>" + L.T("Comfort round") + $"</b>  {visited.Count}/{active}</color>  <size=13><color={UIKit.Hex(Palette.TextDim)}>" + L.F("{0} min left · look in on every patient", left) + "</color></size>");
            }
            else if (sim.minute - lastRound < WardJobs.RoundCooldown)
                sb.Append($"\n<color={UIKit.Hex(Palette.Good)}>" + L.T("Comfort round done") + $"</color>  <size=13><color={UIKit.Hex(Palette.TextDim)}>" + L.F("next one in {0} min", Mathf.CeilToInt(WardJobs.RoundCooldown - (sim.minute - lastRound))) + "</color></size>");
            else
                sb.Append($"\n<color={UIKit.Hex(Palette.Cyan)}>• " + L.T("Comfort round") + $"</color>  <size=13><color={UIKit.Hex(Palette.TextDim)}>" + L.T("walk past every bed within an hour") + "</color></size>");
            text.text = sb.ToString();
        }

        void TrackRound()
        {
            if (!g.Started || sim.ended || g.Player == null) return;
            if (roundStart >= 0f && sim.minute - roundStart > WardJobs.RoundWindow)
            {
                sim.Say(L.T("Comfort round timed out. Start again at any bed."), Palette.TextDim);
                roundStart = -1f; visited.Clear();
            }
            var pp = g.Player.transform.position;
            foreach (var b in ward.beds)
            {
                var p = b.patient;
                if (p == null || !p.Active || visited.Contains(p)) continue;
                var d = b.NurseSpot - pp; d.y = 0f;
                if (d.sqrMagnitude > 2.4f * 2.4f) continue;
                if (roundStart < 0f)
                {
                    if (sim.minute - lastRound < WardJobs.RoundCooldown) return;
                    roundStart = sim.minute;
                    visited.Clear();
                }
                visited.Add(p);
                p.comfort = Mathf.Min(100f, p.comfort + 3f);
            }
            int active = sim.patients.Count(x => x.Active);
            if (roundStart >= 0f && visited.Count >= active && active > 0)
            {
                foreach (var p in sim.patients.Where(x => x.Active))
                {
                    p.comfort = Mathf.Min(100f, p.comfort + 10f);
                    p.nextBellAt = Mathf.Max(p.nextBellAt, sim.minute + 30f);
                    p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.1f);
                }
                sim.Integrity(1f);
                sim.Say(L.T("Comfort round done. Everyone has water, a call bell in reach and a kind word. The ward settles."), Palette.Good);
                sim.Log(L.F("{0}  You did a comfort round of the whole ward.", sim.Now), Palette.Good);
                sim.Play("ping");
                lastRound = sim.minute;
                roundStart = -1f;
                visited.Clear();
            }
        }
    }
}
