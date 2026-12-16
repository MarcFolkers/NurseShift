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
                    if (p.dead) return L.F("Bed {0}  ·  {1}", p.bedIndex + 1, p.name) + $" <color={Hex(Palette.TextDim)}>" + L.F("(died {0})", ShiftSim.Clock(p.deathMinute)) + "</color>";
                    if (p.icu) return null;
                    if (p.inArrest) return $"<color={Hex(Palette.Critical)}>" + L.T("Respond to the arrest") + $"</color>  ·  {p.name}";
                    if (p.callBell) return L.F("Answer the call bell  ·  {0}", p.name);
                    return L.F("Check on {0}", p.name) + $"  <color={Hex(Palette.TextDim)}>" + L.F("Bed {0}", p.bedIndex + 1) + "</color>";
                };
                it.use = () => OpenBed(g, sim, p);

                // bedhead emergency button
                var panel = WardLayout.BedPanels[Mathf.Clamp(p.bedIndex, 0, WardLayout.BedPanels.Length - 1)];
                var em = SimpleInteractable.Make(root, "Emergency buzzer " + (p.bedIndex + 1), panel.pos + panel.face * 0.05f + Vector3.Cross(Vector3.up, panel.face) * 0.6f,
                    () => p.Active && !p.rapidResponse ? $"<color={Hex(Palette.Critical)}>" + L.T("Emergency buzzer") + "</color>  ·  " + L.F("Bed {0}", p.bedIndex + 1) : null,
                    () =>
                    {
                        if (p.dnacpr)
                        {
                            g.ShowMenu(L.T("Emergency buzzer"), L.F("Pull the buzzer for {0}?", p.name), L.F("{0} has a DNACPR decision. The team would come, but they would not resuscitate.\n\nIs that what this moment needs?", p.name),
                                new List<ActionMenu.Item>
                                {
                                    new ActionMenu.Item { label = L.T("Pull it anyway"), hint = L.T("Rapid response team"), act = () => sim.RequestDoctor(p, sim.Charge, true) },
                                    new ActionMenu.Item { label = L.T("Leave it"), hint = "" }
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
                () => L.T("Ward computer") + "  ·  <color=" + Hex(Palette.TextDim) + ">" + L.T("assign your team, wait") + "</color>",
                () => g.ShowMenu(L.T("Nurses' station"), L.T("Ward computer"), L.T("The allocation board shows every patient, their last observations and what your team is doing."),
                    new List<ActionMenu.Item>
                    {
                        new ActionMenu.Item { label = L.T("Open the ward board"), hint = L.T("Assign colleagues to patients (also: Tab)"), act = () => g.OpenBoard(null) },
                        new ActionMenu.Item { label = L.T("Wait 5 minutes"), hint = L.T("Time runs fast until something needs you"), act = () => g.StartWait(5) },
                        new ActionMenu.Item { label = L.T("Wait 15 minutes"), hint = L.T("Time runs fast until something needs you"), act = () => g.StartWait(15) },
                        new ActionMenu.Item { label = L.T("Wait 30 minutes"), hint = L.T("Time runs fast until something needs you"), act = () => g.StartWait(30) },
                    }.Concat(WardJobs.ComputerItems(sim)).Concat(TeamBreaks.ComputerItems(sim)).ToList(), Palette.Cyan), 1.9f);

            SimpleInteractable.Make(root, "Phone", new Vector3(0.85f, 1.1f, -0.2f),
                () => L.T("Phone") + "  ·  <color=" + Hex(Palette.TextDim) + ">" + L.T("bleep Dr. Kemal") + "</color>",
                () =>
                {
                    var items = new List<ActionMenu.Item>();
                    foreach (var p in sim.patients.Where(x => x.Active))
                    {
                        var pp = p;
                        string why = sim.CanAssign(sim.Charge, p, TaskKind.Escalate);
                        bool stale = p.ObsStale(sim.minute);
                        string news = p.hasObs ? (stale ? L.T("obs out of date") : L.F("NEWS {0}, {1} min ago", p.observedNews, Mathf.RoundToInt(p.ObsAge(sim.minute)))) : L.T("no obs");
                        items.Add(new ActionMenu.Item { label = L.F("Bed {0}  {1}", p.bedIndex + 1, p.name), hint = why ?? news, enabled = why == null, act = () => g.DoPersonally(pp, TaskKind.Escalate) });
                    }
                    g.ShowMenu(L.T("Phone  ·  Dr. Kemal, on call for 9 wards"), L.T("Who do you need him to see?"),
                        L.T("He will ask for the numbers. A call without fresh observations is a weak call."), items, Palette.Warn);
                }, 1.6f);

            SimpleInteractable.Make(root, "Whiteboard", new Vector3(1.0f, 1.4f, -3.3f), () => L.T("Patient status board"), () => g.OpenBoard(null), 1.8f);

            SimpleInteractable.Make(root, "Crash trolley", new Vector3(2.9f, 0.9f, -1.3f),
                () => sim.flags.Contains("trolleyChecked") ? L.T("Crash trolley") + " <color=" + Hex(Palette.Good) + ">" + L.T("(checked)") + "</color>" : L.T("Check the crash trolley"),
                () =>
                {
                    if (sim.flags.Contains("trolleyChecked")) { sim.Say(L.T("Checked and sealed. Defibrillator charged."), Palette.Good); return; }
                    sim.flags.Add("trolleyChecked");
                    sim.Occupy(sim.Charge, 3, L.T("Checking the crash trolley"));
                    sim.Integrity(2);
                    sim.Log(L.F("{0}  You checked the crash trolley.", sim.Now), Palette.Good);
                }, 1.5f);

            // ---------------------------------------------------------- comfort and team
            SimpleInteractable.Make(root, "Kettle", new Vector3(9.55f, 1.05f, -1.8f),
                () => L.T("Make tea for the team"),
                () =>
                {
                    if (sim.minute - lastTea(sim) < 90f) { sim.Say(L.T("The team still has a cup of tea."), Palette.TextDim); return; }
                    sim.flags.Add("tea@" + Mathf.RoundToInt(sim.minute));
                    sim.Occupy(sim.Charge, 5, L.T("Making tea for the team"));
                    sim.TeamMorale(0.06f);
                    sim.Say(L.T("Tea for everyone. Small things hold a night shift together."), Palette.Good);
                }, 1.5f);

            SimpleInteractable.Make(root, "Staff sofa", new Vector3(6.75f, 0.5f, -2.9f),
                () => L.T("Take a 15-minute break"),
                () =>
                {
                    sim.Occupy(sim.Charge, 15, L.T("On a break"));
                    sim.Charge.fatigue = Mathf.Max(0f, sim.Charge.fatigue - 0.25f);
                    sim.Log(L.F("{0}  You took a 15-minute break.", sim.Now), Palette.TextDim);
                }, 1.6f);

            var henk = sim.P("de Vries");
            if (henk != null)
                SimpleInteractable.Make(root, "Family chair", new Vector3(-11.4f, 0.5f, 8.6f),
                    () => henk.Active ? L.F("Sit with {0}", henk.name) : null,
                    () =>
                    {
                        var why = sim.CanAssign(sim.Charge, henk, TaskKind.Sitter);
                        if (why != null) { sim.Say(why, Palette.TextDim); return; }
                        g.DoPersonally(henk, TaskKind.Sitter);
                    }, 1.4f);

            SimpleInteractable.Make(root, "Drug cupboard", new Vector3(5.0f, 1.4f, 7.0f),
                () => L.T("Drug cupboard") + "  ·  <color=" + Hex(Palette.TextDim) + ">" + L.T("prepare prescribed treatment") + "</color>",
                () =>
                {
                    var items = new List<ActionMenu.Item>();
                    foreach (var p in sim.patients.Where(x => x.Active && x.planPrescribed && !x.treated))
                    {
                        var pp = p;
                        string why = sim.CanAssign(sim.Charge, p, TaskKind.Treat);
                        items.Add(new ActionMenu.Item { label = L.F("Prepare and give: {0}", p.name), hint = why ?? p.planText, enabled = why == null, act = () => g.DoPersonally(pp, TaskKind.Treat) });
                    }
                    var mr = MedRound.CupboardItem(sim); if (mr != null) items.Insert(0, mr);
                    g.ShowMenu(L.T("Medication room"), L.T("Drug cupboard"), items.Count == 0 ? L.T("Nothing has been prescribed tonight that still needs giving.") : L.T("Double-check the chart, the dose and the patient's wristband."), items, Palette.High);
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
                    () => ward.builder.RoomLightOn(s.room) ? L.F("Switch off the light  ·  {0}", L.T(s.room)) : L.F("Switch on the light  ·  {0}", L.T(s.room)),
                    () =>
                    {
                        bool on = !ward.builder.RoomLightOn(s.room);
                        ward.builder.SetRoomLight(s.room, on);
                        sim.Play("click");
                        if (on && s.bedRoom && sim.minute < 420f)
                        {
                            foreach (var b in ward.beds.Where(b => b.room == s.room && b.patient.Active))
                                b.patient.comfort = Mathf.Max(0, b.patient.comfort - 6f);
                            sim.Say(L.T("Bright light at night. Patients stir and squint."), Palette.TextDim);
                        }
                    }, 1.3f);
            }

            // ---------------------------------------------------------- doors that do not open
            SimpleInteractable.Make(root, "Fire exit", new Vector3(-14.8f, 1.0f, 2.4f),
                () => L.T("Fire exit") + "  ·  <color=" + Hex(Palette.Critical) + ">" + L.T("alarmed") + "</color>",
                () => sim.Say(L.T("An alarmed fire exit. Not tonight."), Palette.TextDim), 1.6f);
            SimpleInteractable.Make(root, "Bathroom cord", new Vector3(-7.15f, 1.3f, -2.6f),
                () => L.T("Bathroom emergency cord"),
                () => sim.Say(L.T("Nobody has pulled the cord. The bathroom is empty."), Palette.TextDim), 1.4f);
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
            if (v.rr >= 25) lines.Add(L.T("Breathing fast and shallow."));
            else if (v.rr >= 21) lines.Add(L.T("Breathing a little quickly."));
            else lines.Add(L.T("Breathing calmly."));
            if (v.spo2 < (p.scale2 ? 86 : 91)) lines.Add(L.T("Lips look grey-blue."));
            if (v.avpu == Avpu.Confused) lines.Add(L.T("Confused, doesn't know where they are."));
            else if (v.avpu != Avpu.Alert) lines.Add(L.T("Hard to rouse. Only opens eyes to your voice."));
            if (v.hr > 115) lines.Add(L.T("You can see the pulse racing in the neck."));
            if (v.temp > 38.4f) lines.Add(L.T("Hot to the touch, flushed."));
            else if (v.sbp < 95) lines.Add(L.T("Cold, clammy hands."));
            if (p.comfort < 30) lines.Add(L.T("Distressed and in pain."));
            else if (p.comfort < 50) lines.Add(L.T("Restless, keeps shifting in the bed."));
            if (p.condition == Condition.HipDelirium && p.fallRisk > 0.25f && !p.sitter) lines.Add(L.T("Trying to climb over the bed rail."));
            if (p.condition == Condition.Palliative && p.severity > 0.85f) lines.Add(L.T("Long pauses between breaths."));
            return string.Join(" ", lines);
        }

        // ------------------------------------------------------------------ telemetry at the bedside

        static string TeleLine(ShiftSim sim, Patient p, bool alarmWasOn)
        {
            if (!p.onTelemetry) return "";
            string head = $"<color={Hex(Palette.Cyan)}>" + L.T("Telemetry:") + "</color> ";
            if (p.leadsOff) return head + $"<color={Hex(Palette.Warn)}>" + L.T("leads off - no signal at the station") + "</color>";
            if (p.TelePairing(sim.minute)) return head + $"<color={Hex(Palette.TextDim)}>" + L.T("connecting...") + "</color>";
            if (!sim.TeleReading(p, out var hr, out var spo2, out var rr)) return "";
            if (p.inArrest) return head + $"<color={Hex(Palette.Critical)}><b>" + L.T("VF on the screen") + "</b></color>";
            string Num(string label, float v, string unit, Color c) => $"{label} <color={Hex(c)}><b>{Mathf.RoundToInt(v)}</b></color>{unit}";
            int lvl = ShiftSim.TeleLevel(p, hr, spo2, rr);
            Color lc = lvl == 2 ? Palette.Critical : lvl == 1 ? Palette.Warn : Palette.Good;
            string line = head + Num(L.T("HR"), hr, "", lc) + "  ·  " + Num("SpO2", spo2, "%", Palette.Cyan) + "  ·  " + Num(L.T("RR"), rr, "", Palette.Text);
            if (alarmWasOn) line += $"  <color={Hex(Palette.TextDim)}>" + L.T("(alarm answered)") + "</color>";
            return line + $"\n<color={Hex(Palette.TextDim)}>" + L.T("Live numbers only: a NEWS2 score still needs a full set of obs.") + "</color>";
        }

        static void AddTelemetryItems(ShiftSim sim, Patient p, List<ActionMenu.Item> items)
        {
            if (!p.Active || p.inArrest) return;
            if (!p.onTelemetry)
            {
                string why = sim.CanAttachTelemetry(p);
                items.Add(new ActionMenu.Item
                {
                    label = L.T("Put on cardiac telemetry"),
                    hint = why ?? L.F("{0} min  ·  {1} of {2} boxes free  ·  {3}", Mathf.RoundToInt(ShiftSim.TeleAttachMinutes), sim.TelemetryFree, sim.telemetrySlots, ShiftSim.TelemetryAdvice(p)),
                    enabled = why == null,
                    act = () => sim.AttachTelemetry(p)
                });
                return;
            }
            if (p.leadsOff)
                items.Add(new ActionMenu.Item
                {
                    label = L.T("Reattach the telemetry leads"),
                    hint = L.F("{0} min  ·  fresh stickers, calm explanation", Mathf.RoundToInt(ShiftSim.TeleLeadsMinutes)),
                    enabled = !sim.Charge.Busy,
                    act = () => sim.ReattachLeads(p)
                });
            items.Add(new ActionMenu.Item
            {
                label = L.T("Take off telemetry"),
                hint = L.F("{0} min  ·  frees a box  ·  ", Mathf.RoundToInt(ShiftSim.TeleRemoveMinutes)) + (p.condition == Condition.Palliative ? (p.female ? L.T("kinder for her") : L.T("kinder for him")) : Patient.SuitsTelemetry(p.condition) ? L.T("you lose the early warning") : L.T("fewer wires and alarms")),
                enabled = !sim.Charge.Busy,
                act = () => sim.DetachTelemetry(p)
            });
        }

        public static void OpenBed(GameBootstrap g, ShiftSim sim, Patient p)
        {
            string tint(Color c) => UIKit.Hex(c);
            string kicker = L.F("Bed {0}  ·  {1}", p.bedIndex + 1, L.T(WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, 6)].room));
            if (p.dead)
            {
                g.ShowMenu(kicker, p.name, L.F("{0} died at {1}. The room is very quiet.", p.name, ShiftSim.Clock(p.deathMinute)), new List<ActionMenu.Item> { new ActionMenu.Item { label = L.T("Stay a moment"), hint = "" } }, Palette.Calm);
                return;
            }
            // being at the bedside answers a telemetry alarm (and shows whether it was real)
            bool alarmWasOn = p.onTelemetry && p.teleLevel > 0 && !p.teleAcked;
            sim.AnswerTeleAlarm(p);
            bool stale = p.ObsStale(sim.minute);
            string obs = p.hasObs
                ? L.F("Last obs {0} ({1} min ago):", ShiftSim.Clock(p.lastObsMin), Mathf.RoundToInt(p.ObsAge(sim.minute))) + $"  <color={tint(Palette.ForNews(p.observedNews, stale))}><b>NEWS {(stale ? "?" : p.observedNews.ToString())}</b></color>" + (stale ? $"  <color={tint(Palette.High)}>" + L.T("out of date") + "</color>" : "")
                : $"<color={tint(Palette.High)}>" + L.T("No observations yet tonight.") + "</color>";
            string status;
            if (p.inArrest) status = $"<color={tint(Palette.Critical)}><b>" + L.T("Not breathing. No pulse.") + "</b></color>";
            else if (p.treated) status = $"<color={tint(Palette.Good)}>" + L.F("Treated: {0}.", p.treatText) + "</color>";
            else if (p.planPrescribed) status = $"<color={tint(Palette.High)}>" + L.F("Prescribed: {0}. Not given yet.", p.planText) + "</color>";
            else if (p.doctorRequested) status = $"<color={tint(Palette.Cyan)}>" + L.F("Doctor expected around {0}.", ShiftSim.Clock(p.doctorArrivesAt)) + "</color>";
            else status = "";
            string note = p.notesKnown ? $"\n<color={tint(Palette.Accent)}>" + L.T("Handover:") + $"</color> {p.handoverNote}" : "";
            string tele = TeleLine(sim, p, alarmWasOn);
            string body = $"<color={tint(Palette.TextDim)}>" + L.F("{0} years", p.age) + $"  ·  {p.diagnosis}" + (p.dnacpr ? $"  ·  <color={tint(Palette.Critical)}>" + L.T("DNACPR") + "</color>" : "") + "</color>\n\n" +
                          $"<i>{Seen(sim, p)}</i>\n\n{obs}" + (tele != "" ? "\n" + tele : "") + (status != "" ? "\n" + status : "") + note;

            var items = new List<ActionMenu.Item>();
            void Add(TaskKind k, string label, string extra)
            {
                string why = sim.CanAssign(sim.Charge, p, k);
                items.Add(new ActionMenu.Item
                {
                    label = label,
                    hint = why ?? L.F("{0} min  ·  {1}", Mathf.RoundToInt(ShiftSim.PersonalMinutes(k)), extra),
                    enabled = why == null,
                    act = () => g.DoPersonally(p, k)
                });
            }
            Add(TaskKind.Observe, L.T("Take a full set of observations"), L.T("the only way to know the numbers"));
            Add(TaskKind.Comfort, p.callBell ? L.T("Answer the bell: comfort, toilet, reposition") : (p.condition == Condition.Palliative ? L.T("End of life care: mouth care, reposition") : L.T("Comfort care: reposition, drink, reassure")), L.T("settles them, lowers fall risk"));
            if (p.planPrescribed && !p.treated) Add(TaskKind.Treat, L.T("Give the prescribed treatment"), p.planText);
            Add(TaskKind.Escalate, L.F("Phone the doctor about {0}", (p.female ? L.T("Mrs. ") : L.T("Mr. ")) + p.shortName), L.T("SBAR: use your latest numbers"));
            if (p.condition == Condition.Palliative || p.condition == Condition.HipDelirium) Add(TaskKind.Sitter, L.F("Sit with {0}", (p.female ? L.T("Mrs. ") : L.T("Mr. ")) + p.shortName), L.T("nobody else gets you meanwhile"));
            AddTelemetryItems(sim, p, items);
            items.Add(new ActionMenu.Item { label = L.T("Ask a colleague to do something here"), hint = L.T("Opens the ward board for this patient"), act = () => g.OpenBoard(p) });
            g.ShowMenu(kicker, p.name, body, items, p.inArrest ? Palette.Critical : p.callBell ? Palette.Accent : Palette.Cyan);
        }
    }
}
