using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NurseShift
{
    /// <summary>Everything you can press E on: beds, bedhead buttons, the station, the phone, light switches, the kettle...</summary>
    public static class WorldInteractions
    {
        static string Hex(Color c) => UIKit.Hex(c);

        public static void Create(GameBootstrap g, WardView ward, ShiftSim sim)
        {
            var root = ward.root;

            // ---------------------------------------------------------- beds
            void ForBed(BedView b)
            {
                var p = b.patient;
                var it = b.gameObject.AddComponent<SimpleInteractable>();
                it.focusOffset = new Vector3(0, 0.8f, 0);
                it.range = 2.3f;
                it.prompt = () =>
                {
                    if (p.dead) return $"Bed {p.bedIndex + 1}  ·  {p.name} <color={Hex(Palette.TextDim)}>(died {ShiftSim.Clock(p.deathMinute)})</color>";
                    if (p.icu) return null;
                    if (p.inArrest) return $"<color={Hex(Palette.Critical)}>Respond to the arrest</color>  ·  {p.name}";
                    if (p.callBell) return $"Answer the call bell  ·  {p.name}";
                    return $"Check on {p.name}  <color={Hex(Palette.TextDim)}>Bed {p.bedIndex + 1}</color>";
                };
                it.use = () => OpenBed(g, sim, p);

                // bedhead emergency button
                var panel = WardLayout.BedPanels[Mathf.Clamp(p.bedIndex, 0, WardLayout.BedPanels.Length - 1)];
                var em = SimpleInteractable.Make(root, "Emergency buzzer " + (p.bedIndex + 1), panel.pos + panel.face * 0.05f + Vector3.Cross(Vector3.up, panel.face) * 0.6f,
                    () => p.Active && !p.rapidResponse ? $"<color={Hex(Palette.Critical)}>Emergency buzzer</color>  ·  Bed {p.bedIndex + 1}" : null,
                    () =>
                    {
                        if (p.dnacpr)
                        {
                            g.ShowMenu("Emergency buzzer", "Pull the buzzer for " + p.name + "?", $"{p.name} has a DNACPR decision. The team would come, but they would not resuscitate.\n\nIs that what this moment needs?",
                                new List<ActionMenu.Item>
                                {
                                    new ActionMenu.Item { label = "Pull it anyway", hint = "Rapid response team", act = () => sim.RequestDoctor(p, sim.Charge, true) },
                                    new ActionMenu.Item { label = "Leave it", hint = "" }
                                }, Palette.Critical);
                            return;
                        }
                        sim.RequestDoctor(p, sim.Charge, true);
                        sim.Play("alarm");
                    }, 1.4f);
            }
            foreach (var b in ward.beds) ForBed(b);
            sim.PatientAdded += p => { var b = ward.BedOf(p); if (b) ForBed(b); };

            // ---------------------------------------------------------- station
            SimpleInteractable.Make(root, "Station computer", new Vector3(0, 1.1f, -0.4f),
                () => "Ward computer  ·  <color=" + Hex(Palette.TextDim) + ">assign your team, wait</color>",
                () => g.ShowMenu("Nurses' station", "Ward computer", "The allocation board shows every patient, their last observations and what your team is doing.",
                    new List<ActionMenu.Item>
                    {
                        new ActionMenu.Item { label = "Open the ward board", hint = "Assign colleagues to patients (also: Tab)", act = () => g.OpenBoard(null) },
                        new ActionMenu.Item { label = "Wait 5 minutes", hint = "Time runs fast until something needs you", act = () => g.StartWait(5) },
                        new ActionMenu.Item { label = "Wait 15 minutes", hint = "Time runs fast until something needs you", act = () => g.StartWait(15) },
                        new ActionMenu.Item { label = "Wait 30 minutes", hint = "Time runs fast until something needs you", act = () => g.StartWait(30) },
                    }.Concat(WardJobs.ComputerItems(sim)).Concat(TeamBreaks.ComputerItems(sim)).ToList(), Palette.Cyan), 1.9f);

            SimpleInteractable.Make(root, "Phone", new Vector3(0.85f, 1.1f, -0.2f),
                () => "Phone  ·  <color=" + Hex(Palette.TextDim) + ">bleep Dr. Kemal</color>",
                () =>
                {
                    var items = new List<ActionMenu.Item>();
                    foreach (var p in sim.patients.Where(x => x.Active))
                    {
                        var pp = p;
                        string why = sim.CanAssign(sim.Charge, p, TaskKind.Escalate);
                        bool stale = p.ObsStale(sim.minute);
                        string news = p.hasObs ? (stale ? "obs out of date" : $"NEWS {p.observedNews}, {Mathf.RoundToInt(p.ObsAge(sim.minute))} min ago") : "no obs";
                        items.Add(new ActionMenu.Item { label = $"Bed {p.bedIndex + 1}  {p.name}", hint = why ?? news, enabled = why == null, act = () => g.DoPersonally(pp, TaskKind.Escalate) });
                    }
                    g.ShowMenu("Phone  ·  Dr. Kemal, on call for 9 wards", "Who do you need him to see?",
                        "He will ask for the numbers. A call without fresh observations is a weak call.", items, Palette.Warn);
                }, 1.6f);

            SimpleInteractable.Make(root, "Whiteboard", new Vector3(1.0f, 1.4f, -3.3f), () => "Patient status board", () => g.OpenBoard(null), 1.8f);

            SimpleInteractable.Make(root, "Crash trolley", new Vector3(2.9f, 0.9f, -1.3f),
                () => sim.flags.Contains("trolleyChecked") ? "Crash trolley <color=" + Hex(Palette.Good) + ">(checked)</color>" : "Check the crash trolley",
                () =>
                {
                    if (sim.flags.Contains("trolleyChecked")) { sim.Say("Checked and sealed. Defibrillator charged.", Palette.Good); return; }
                    sim.flags.Add("trolleyChecked");
                    sim.Occupy(sim.Charge, 3, "Checking the crash trolley");
                    sim.Integrity(2);
                    sim.Log($"{sim.Now}  You checked the crash trolley.", Palette.Good);
                }, 1.5f);

            // ---------------------------------------------------------- comfort and team
            SimpleInteractable.Make(root, "Kettle", new Vector3(9.55f, 1.05f, -1.8f),
                () => "Make tea for the team",
                () =>
                {
                    if (sim.minute - lastTea(sim) < 90f) { sim.Say("The team still has a cup of tea.", Palette.TextDim); return; }
                    sim.flags.Add("tea@" + Mathf.RoundToInt(sim.minute));
                    sim.Occupy(sim.Charge, 5, "Making tea for the team");
                    sim.TeamMorale(0.06f);
                    sim.Say("Tea for everyone. Small things hold a night shift together.", Palette.Good);
                }, 1.5f);

            SimpleInteractable.Make(root, "Staff sofa", new Vector3(6.75f, 0.5f, -2.9f),
                () => "Take a 15-minute break",
                () =>
                {
                    sim.Occupy(sim.Charge, 15, "On a break");
                    sim.Charge.fatigue = Mathf.Max(0f, sim.Charge.fatigue - 0.25f);
                    sim.Log($"{sim.Now}  You took a 15-minute break.", Palette.TextDim);
                }, 1.6f);

            var henk = sim.P("de Vries");
            if (henk != null)
                SimpleInteractable.Make(root, "Family chair", new Vector3(-11.4f, 0.5f, 8.6f),
                    () => henk.Active ? $"Sit with {henk.name}" : null,
                    () =>
                    {
                        var why = sim.CanAssign(sim.Charge, henk, TaskKind.Sitter);
                        if (why != null) { sim.Say(why, Palette.TextDim); return; }
                        g.DoPersonally(henk, TaskKind.Sitter);
                    }, 1.4f);

            SimpleInteractable.Make(root, "Drug cupboard", new Vector3(5.0f, 1.4f, 7.0f),
                () => "Drug cupboard  ·  <color=" + Hex(Palette.TextDim) + ">prepare prescribed treatment</color>",
                () =>
                {
                    var items = new List<ActionMenu.Item>();
                    foreach (var p in sim.patients.Where(x => x.Active && x.planPrescribed && !x.treated))
                    {
                        var pp = p;
                        string why = sim.CanAssign(sim.Charge, p, TaskKind.Treat);
                        items.Add(new ActionMenu.Item { label = $"Prepare and give: {p.name}", hint = why ?? p.planText, enabled = why == null, act = () => g.DoPersonally(pp, TaskKind.Treat) });
                    }
                    var mr = MedRound.CupboardItem(sim); if (mr != null) items.Insert(0, mr);
                    g.ShowMenu("Medication room", "Drug cupboard", items.Count == 0 ? "Nothing has been prescribed tonight that still needs giving." : "Double-check the chart, the dose and the patient's wristband.", items, Palette.High);
                }, 1.6f);

            // ---------------------------------------------------------- light switches
            var switches = new (string room, Vector3 pos, bool bedRoom)[]
            {
                ("Side room 1", new Vector3(-11.85f, 1.05f, 3.9f), true), ("Bay A", new Vector3(-3.35f, 1.05f, 3.9f), true),
                ("Side room 2", new Vector3(-0.95f, 1.05f, 3.9f), true), ("Medication room", new Vector3(3.15f, 1.05f, 3.9f), false),
                ("Sluice", new Vector3(7.85f, 1.05f, 3.9f), false), ("Family room", new Vector3(-12.05f, 1.05f, 0.9f), false),
                ("Bathroom", new Vector3(-7.75f, 1.05f, 0.9f), false), ("Staff room", new Vector3(5.45f, 1.05f, 0.9f), false),
            };
            foreach (var sw in switches)
            {
                var s = sw;
                bool north = s.pos.z > 2f;
                Build.Box(root, s.pos, new Vector3(0.08f, 0.12f, 0.02f), Palette.Linen);
                SimpleInteractable.Make(root, "Switch " + s.room, s.pos,
                    () => ward.builder.RoomLightOn(s.room) ? $"Switch off the light  ·  {s.room}" : $"Switch on the light  ·  {s.room}",
                    () =>
                    {
                        bool on = !ward.builder.RoomLightOn(s.room);
                        ward.builder.SetRoomLight(s.room, on);
                        sim.Play("click");
                        if (on && s.bedRoom && sim.minute < 420f)
                        {
                            foreach (var b in ward.beds.Where(b => b.room == s.room && b.patient.Active))
                                b.patient.comfort = Mathf.Max(0, b.patient.comfort - 6f);
                            sim.Say("Bright light at night. Patients stir and squint.", Palette.TextDim);
                        }
                    }, 1.3f);
            }

            // ---------------------------------------------------------- doors that do not open
            SimpleInteractable.Make(root, "Fire exit", new Vector3(-14.8f, 1.0f, 2.4f),
                () => "Fire exit  ·  <color=" + Hex(Palette.Critical) + ">alarmed</color>",
                () => sim.Say("An alarmed fire exit. Not tonight.", Palette.TextDim), 1.6f);
            SimpleInteractable.Make(root, "Bathroom cord", new Vector3(-7.15f, 1.3f, -2.6f),
                () => "Bathroom emergency cord",
                () => sim.Say("Nobody has pulled the cord. The bathroom is empty.", Palette.TextDim), 1.4f);
        }

        static float lastTea(ShiftSim sim)
        {
            float last = -999f;
            foreach (var f in sim.flags) if (f.StartsWith("tea@") && float.TryParse(f.Substring(4), out var m)) last = Mathf.Max(last, m);
            return last;
        }

        // ================================================================== bed menu

        static string Seen(ShiftSim sim, Patient p)
        {
            var v = p.TrueVitals(sim.minute);
            var lines = new List<string>();
            if (v.rr >= 25) lines.Add("Breathing fast and shallow.");
            else if (v.rr >= 21) lines.Add("Breathing a little quickly.");
            else lines.Add("Breathing calmly.");
            if (v.spo2 < (p.scale2 ? 86 : 91)) lines.Add("Lips look grey-blue.");
            if (v.avpu == Avpu.Confused) lines.Add("Confused, doesn't know where they are.");
            else if (v.avpu != Avpu.Alert) lines.Add("Hard to rouse. Only opens eyes to your voice.");
            if (v.hr > 115) lines.Add("You can see the pulse racing in the neck.");
            if (v.temp > 38.4f) lines.Add("Hot to the touch, flushed.");
            else if (v.sbp < 95) lines.Add("Cold, clammy hands.");
            if (p.comfort < 30) lines.Add("Distressed and in pain.");
            else if (p.comfort < 50) lines.Add("Restless, keeps shifting in the bed.");
            if (p.condition == Condition.HipDelirium && p.fallRisk > 0.25f && !p.sitter) lines.Add("Trying to climb over the bed rail.");
            if (p.condition == Condition.Palliative && p.severity > 0.85f) lines.Add("Long pauses between breaths.");
            return string.Join(" ", lines);
        }

        // ------------------------------------------------------------------ telemetry at the bedside

        static string TeleLine(ShiftSim sim, Patient p, bool alarmWasOn)
        {
            if (!p.onTelemetry) return "";
            string head = $"<color={Hex(Palette.Cyan)}>Telemetry:</color> ";
            if (p.leadsOff) return head + $"<color={Hex(Palette.Warn)}>leads off - no signal at the station</color>";
            if (p.TelePairing(sim.minute)) return head + $"<color={Hex(Palette.TextDim)}>connecting...</color>";
            if (!sim.TeleReading(p, out var hr, out var spo2, out var rr)) return "";
            if (p.inArrest) return head + $"<color={Hex(Palette.Critical)}><b>VF on the screen</b></color>";
            string Num(string label, float v, string unit, Color c) => $"{label} <color={Hex(c)}><b>{Mathf.RoundToInt(v)}</b></color>{unit}";
            int lvl = ShiftSim.TeleLevel(p, hr, spo2, rr);
            Color lc = lvl == 2 ? Palette.Critical : lvl == 1 ? Palette.Warn : Palette.Good;
            string line = head + Num("HR", hr, "", lc) + "  ·  " + Num("SpO2", spo2, "%", Palette.Cyan) + "  ·  " + Num("RR", rr, "", Palette.Text);
            if (alarmWasOn) line += $"  <color={Hex(Palette.TextDim)}>(alarm answered)</color>";
            return line + $"\n<color={Hex(Palette.TextDim)}>Live numbers only: a NEWS2 score still needs a full set of obs.</color>";
        }

        static void AddTelemetryItems(ShiftSim sim, Patient p, List<ActionMenu.Item> items)
        {
            if (!p.Active || p.inArrest) return;
            if (!p.onTelemetry)
            {
                string why = sim.CanAttachTelemetry(p);
                items.Add(new ActionMenu.Item
                {
                    label = "Put on cardiac telemetry",
                    hint = why ?? $"{Mathf.RoundToInt(ShiftSim.TeleAttachMinutes)} min  ·  {sim.TelemetryFree} of {sim.telemetrySlots} boxes free  ·  {ShiftSim.TelemetryAdvice(p)}",
                    enabled = why == null,
                    act = () => sim.AttachTelemetry(p)
                });
                return;
            }
            if (p.leadsOff)
                items.Add(new ActionMenu.Item
                {
                    label = "Reattach the telemetry leads",
                    hint = $"{Mathf.RoundToInt(ShiftSim.TeleLeadsMinutes)} min  ·  fresh stickers, calm explanation",
                    enabled = !sim.Charge.Busy,
                    act = () => sim.ReattachLeads(p)
                });
            items.Add(new ActionMenu.Item
            {
                label = "Take off telemetry",
                hint = $"{Mathf.RoundToInt(ShiftSim.TeleRemoveMinutes)} min  ·  frees a box  ·  " + (p.condition == Condition.Palliative ? (p.female ? "kinder for her" : "kinder for him") : Patient.SuitsTelemetry(p.condition) ? "you lose the early warning" : "fewer wires and alarms"),
                enabled = !sim.Charge.Busy,
                act = () => sim.DetachTelemetry(p)
            });
        }

        public static void OpenBed(GameBootstrap g, ShiftSim sim, Patient p)
        {
            string tint(Color c) => UIKit.Hex(c);
            string kicker = $"Bed {p.bedIndex + 1}  ·  {WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, 6)].room}";
            if (p.dead)
            {
                g.ShowMenu(kicker, p.name, $"{p.name} died at {ShiftSim.Clock(p.deathMinute)}. The room is very quiet.", new List<ActionMenu.Item> { new ActionMenu.Item { label = "Stay a moment", hint = "" } }, Palette.Calm);
                return;
            }
            // being at the bedside answers a telemetry alarm (and shows whether it was real)
            bool alarmWasOn = p.onTelemetry && p.teleLevel > 0 && !p.teleAcked;
            sim.AnswerTeleAlarm(p);
            bool stale = p.ObsStale(sim.minute);
            string obs = p.hasObs
                ? $"Last obs {ShiftSim.Clock(p.lastObsMin)} ({Mathf.RoundToInt(p.ObsAge(sim.minute))} min ago):  <color={tint(Palette.ForNews(p.observedNews, stale))}><b>NEWS {(stale ? "?" : p.observedNews.ToString())}</b></color>{(stale ? $"  <color={tint(Palette.High)}>out of date</color>" : "")}"
                : $"<color={tint(Palette.High)}>No observations yet tonight.</color>";
            string status;
            if (p.inArrest) status = $"<color={tint(Palette.Critical)}><b>Not breathing. No pulse.</b></color>";
            else if (p.treated) status = $"<color={tint(Palette.Good)}>Treated: {p.treatText}.</color>";
            else if (p.planPrescribed) status = $"<color={tint(Palette.High)}>Prescribed: {p.planText}. Not given yet.</color>";
            else if (p.doctorRequested) status = $"<color={tint(Palette.Cyan)}>Doctor expected around {ShiftSim.Clock(p.doctorArrivesAt)}.</color>";
            else status = "";
            string note = p.notesKnown ? $"\n<color={tint(Palette.Accent)}>Handover:</color> {p.handoverNote}" : "";
            string tele = TeleLine(sim, p, alarmWasOn);
            string body = $"<color={tint(Palette.TextDim)}>{p.age} years  ·  {p.diagnosis}{(p.dnacpr ? $"  ·  <color={tint(Palette.Critical)}>DNACPR</color>" : "")}</color>\n\n" +
                          $"<i>{Seen(sim, p)}</i>\n\n{obs}" + (tele != "" ? "\n" + tele : "") + (status != "" ? "\n" + status : "") + note;

            var items = new List<ActionMenu.Item>();
            void Add(TaskKind k, string label, string extra)
            {
                string why = sim.CanAssign(sim.Charge, p, k);
                items.Add(new ActionMenu.Item
                {
                    label = label,
                    hint = why ?? $"{Mathf.RoundToInt(ShiftSim.PersonalMinutes(k))} min  ·  {extra}",
                    enabled = why == null,
                    act = () => g.DoPersonally(p, k)
                });
            }
            Add(TaskKind.Observe, "Take a full set of observations", "the only way to know the numbers");
            Add(TaskKind.Comfort, p.callBell ? "Answer the bell: comfort, toilet, reposition" : (p.condition == Condition.Palliative ? "End of life care: mouth care, reposition" : "Comfort care: reposition, drink, reassure"), "settles them, lowers fall risk");
            if (p.planPrescribed && !p.treated) Add(TaskKind.Treat, "Give the prescribed treatment", p.planText);
            Add(TaskKind.Escalate, "Phone the doctor about " + (p.female ? "Mrs. " : "Mr. ") + p.shortName, "SBAR: use your latest numbers");
            if (p.condition == Condition.Palliative || p.condition == Condition.HipDelirium) Add(TaskKind.Sitter, "Sit with " + (p.female ? "Mrs. " : "Mr. ") + p.shortName, "nobody else gets you meanwhile");
            AddTelemetryItems(sim, p, items);
            items.Add(new ActionMenu.Item { label = "Ask a colleague to do something here", hint = "Opens the ward board for this patient", act = () => g.OpenBoard(p) });
            g.ShowMenu(kicker, p.name, body, items, p.inArrest ? Palette.Critical : p.callBell ? Palette.Accent : Palette.Cyan);
        }
    }
}
