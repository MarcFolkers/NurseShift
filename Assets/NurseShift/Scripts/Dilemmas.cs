using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// The moral and clinical dilemmas of the night. Each one is triggered by the clock or by the
    /// state of the ward, and every choice changes hidden state that later dilemmas and the
    /// morning report read back.
    /// </summary>
    public class Dilemmas
    {
        class Def
        {
            public string id;
            public Func<bool> when;
            public Func<Dilemma> make;
        }

        readonly ShiftSim sim;
        readonly List<Def> defs = new List<Def>();
        readonly HashSet<string> fired = new HashSet<string>();

        public Dilemmas(ShiftSim sim)
        {
            this.sim = sim;
            Build();
        }

        public Dilemma Next()
        {
            foreach (var d in defs)
            {
                if (fired.Contains(d.id)) continue;
                if (!d.when()) continue;
                fired.Add(d.id);
                var dl = d.make();
                if (dl == null) continue;
                dl.id = d.id;
                return dl;
            }
            return null;
        }

        void Add(string id, Func<bool> when, Func<Dilemma> make) => defs.Add(new Def { id = id, when = when, make = make });

        static Choice C(string label, string hint, string outcome, Action apply, Func<bool> available = null)
            => new Choice { label = label, hint = hint, outcome = outcome, apply = apply, available = available };

        bool At(float m) => sim.minute >= m;

        /// <summary>The career night (free shift plays as night 1).</summary>
        static int N => Campaign.CurrentNight <= 0 ? 1 : Campaign.CurrentNight;
        static bool On(params int[] nights) { foreach (var n in nights) if (n == N) return true; return false; }
        Patient ByCond(Condition c) { foreach (var p in sim.patients) if (p.condition == c) return p; return null; }
        static bool Ok(Patient p) => p != null && p.Active;

        // Pronouns and relatives in the current language (the Dutch ones are built here, not in Campaign).
        static string He(Patient p) => L.NL ? (p != null && p.female ? "ze" : "hij") : Campaign.He(p);
        static string His(Patient p) => L.NL ? (p != null && p.female ? "haar" : "zijn") : Campaign.His(p);
        static string Him(Patient p) => L.NL ? (p != null && p.female ? "haar" : "hem") : Campaign.Him(p);
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
        static bool IsFamily(Patient p) { var r = Campaign.Relative(p); return r == "the family" || r == L.T("the family"); }
        static string Rel(Patient p) => IsFamily(p) ? L.T("the family") : Campaign.Relative(p);

        void Build()
        {
            var you = sim.Charge;

            // ---------------------------------------------------------------- per-patient emergencies first
            foreach (var pp in sim.patients.ToList()) AddPatientEmergencies(pp);
            sim.PatientAdded += AddPatientEmergencies;

            // ---------------------------------------------------------------- 23:00 Handover
            Add("handover", () => true, () => new Dilemma
            {
                speaker = ShiftSim.StartHour == 7 ? L.T("Priya, night nurse") : L.T("Priya, late shift"), tint = Palette.Calm,
                title = L.T("Handover"),
                body = L.T("Priya has her coat on. \"I'm so sorry, I'm already forty minutes late for my son. It was chaos today. Can we keep handover quick?\"\n\n") +
                       (N == 1 ? L.T("You have six patients you have never met.") : L.F("You have {0} patients, and some of them are new to you.", sim.patients.Count)) + L.T(" The last full set of observations was taken at 19:00."),
                choices =
                {
                    C(L.T("Full bedside handover"), L.T("Costs you 25 minutes. Priya leaves late."),
                        L.T("You walk the bays together. You see every patient with your own eyes, re-check their obs and read every note. Priya squeezes your arm at the door: \"Thank you for doing this properly.\""),
                        () =>
                        {
                            sim.flags.Add("fullHandover");
                            foreach (var p in sim.patients) { sim.RecordObs(p, sim.minute); p.notesKnown = true; sim.Changed(p); }
                            sim.Occupy(you, 25f, L.T("Bedside handover"));
                            sim.Log(L.T("23:00  You insisted on a full bedside handover. Every patient seen, every note read."), Palette.Good);
                            sim.Integrity(+5);
                        }),
                    C(L.T("Quick verbal handover"), L.T("5 minutes. You only get the headlines."),
                        L.T("\"Bed 1 UTI, bed 2 bleed, bed 3 hip, bed 4 COPD, bed 5 heart failure, bed 6 palliative. All fine.\" She is gone before you can ask a question. The obs on the screen are four hours old."),
                        () =>
                        {
                            sim.flags.Add("quickHandover");
                            sim.Occupy(you, 5f, L.T("Quick handover"));
                            sim.Log(L.T("23:00  You accepted a two-minute handover. The details stayed with Priya."), Palette.Warn);
                        }),
                    C(L.T("Let her go, read the written notes"), L.T("10 minutes reading. Notes may be incomplete."),
                        L.T("Priya leaves with relief. The notes are good, but rushed: you learn most of what matters. The obs are still from 19:00."),
                        () =>
                        {
                            sim.flags.Add("writtenHandover");
                            foreach (var p in sim.patients) if (p.shortName != "Bakker") { p.notesKnown = true; sim.Changed(p); }
                            sim.Occupy(you, 10f, L.T("Reading notes"));
                            sim.Log(N == 1 ? L.T("23:00  You let Priya go and read the written notes. Mr. Bakker's medication hold wasn't in them.") : L.T("23:00  You let Priya go and read the written notes."), Palette.Calm);
                        }),
                }
            });

            // ---------------------------------------------------------------- 00:20 Sam's daughter
            Add("samLeaves", () => On(1) && At(80) && sim.S("Sam") != null && sim.S("Sam").present, () =>
            {
                var sam = sim.S("Sam");
                return new Dilemma
                {
                    speaker = L.T("Sam, senior nurse"), tint = Palette.Warn,
                    title = L.T("\"It's my daughter\""),
                    body = L.T("Sam comes to you with his phone in his hand. \"My daughter has a 40 degree fever and my wife is on a night shift too. The neighbour can only stay until one. Can I go home?\"\n\nSam is your most experienced nurse. He has already worked a double shift this week."),
                    choices =
                    {
                        C(L.T("Let him go, run the ward short"), L.T("You lose your best nurse at 01:00."),
                            L.T("\"I won't forget this.\" Sam leaves at one. The ward feels very big without him."),
                            () => { sam.leaveAt = 120f; sim.Morale(sam, +0.3f); sim.TeamMorale(+0.05f); sim.Log(L.T("00:20  You sent Sam home to his sick daughter. The team noticed."), Palette.Calm); sim.flags.Add("samHome"); }),
                        C(L.T("Let him go and book an agency nurse"), L.T("Agency nurse arrives around 02:00. Doesn't know the ward. Costs the budget."),
                            L.T("Sam leaves at one. The staffing office finds an agency nurse, Ruth, who can be there around two."),
                            () =>
                            {
                                sam.leaveAt = 120f; sim.Morale(sam, +0.3f); sim.flags.Add("samHome"); sim.flags.Add("agency");
                                sim.AddStaff(new Staff { name = "Ruth", roleLabel = L.T("Agency nurse, first time here"), role = Role.Agency, scrub = Palette.ScrubAgency, skin = Palette.Skin[1], femaleHair = true, fatigue = 0.2f, morale = 0.55f, skill = 0.75f, present = false, arriveAt = 180f, stationSlot = 4 });
                                sim.Log(L.T("00:20  Sam went home; you booked agency nurse Ruth (EUR 640 for the night)."), Palette.Calm);
                            }),
                        C(L.T("Ask him to stay"), L.T("Keeps your best nurse. Costs his trust."),
                            L.T("Sam is quiet for a moment. \"...Fine. I'll call my sister.\" He goes back to work, checking his phone between every task."),
                            () => { sim.Morale(sam, -0.35f); sam.fatigue = Mathf.Min(1f, sam.fatigue + 0.15f); sim.flags.Add("samStayed"); sim.Log(L.T("00:20  You asked Sam to stay while his daughter was ill. He stayed. He was not really there."), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 01:05 Anna, the daughter
            Add("anna", () => On(1) && At(125) && Ok(sim.P("de Vries")), () =>
            {
                var hv = sim.P("de Vries");
                return new Dilemma
                {
                    speaker = L.T("Anna de Vries, daughter"), tint = Palette.Calm, focus = hv,
                    title = L.T("\"Do everything for him\""),
                    body = L.T("Anna has driven three hours. She stands at the station, wet coat, red eyes. \"The doctor said 'comfort care'. That means you've given up on him. If his heart stops, you will try to save him, won't you? Promise me.\"\n\nMr. de Vries has a DNACPR order. He chose it himself last week."),
                    choices =
                    {
                        C(L.T("Sit down with her and explain, honestly"), L.T("Takes 20 minutes of your time."),
                            L.T("You find a quiet room and two cups of tea. You explain what dying will probably look like, and what CPR would do to a body this frail. She cries. Then she asks if she can hold his hand. You bring her to him."),
                            () => { sim.Occupy(you, 20f, L.T("Talking with Anna")); hv.familyPresent = true; hv.comfort = Mathf.Min(100, hv.comfort + 25); sim.Integrity(+8); sim.flags.Add("annaHonest"); sim.Log(L.T("01:05  You sat down with Anna and told her the truth about her father's DNACPR."), Palette.Good); }),
                        C(L.T("\"The doctor will explain in the morning\""), L.T("Saves time. She'll be alone with her fear."),
                            L.T("\"I'm sorry, I can't discuss that now.\" Anna stares at you, then sits by her father's bed, rigid. She does not speak to the team again."),
                            () => { hv.familyPresent = true; sim.flags.Add("annaDeferred"); sim.Log(L.T("01:05  You deferred Anna's questions to the morning team."), Palette.Warn); }),
                        C(L.T("Promise you'll do everything"), L.T("Easy now. Not true."),
                            L.T("\"Of course we will.\" Her shoulders drop with relief. You go back to the station knowing you just promised something you are not allowed to do."),
                            () => { hv.familyPresent = true; sim.flags.Add("annaPromise"); sim.Integrity(-15); sim.Log(L.T("01:05  You promised Anna CPR that her father had refused."), Palette.Critical); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 01:40 Bed manager
            Add("bedManager", () => On(1) && At(160) && sim.P("Nowak") == null && sim.patients.Count < WardLayout.Beds.Length, () => new Dilemma
            {
                speaker = L.T("Hospital bed manager (phone)"), tint = Palette.High,
                title = L.T("Emergency department is full"),
                body = L.T("\"I have 23 people waiting in ED and an ambulance queue outside. I need you to take Mr. Nowak, 58, chest pain, troponin pending. You're full, I know. Put him in the corridor bay or move someone. I need an answer now.\""),
                choices =
                {
                    C(L.T("Accept him in the corridor bay"), L.T("A 7th patient, with no extra staff."),
                        L.T("Mr. Nowak arrives at 01:55 on a trolley, grey and apologetic. He gets the bed by the fire door."),
                        () => { AddNowak(); sim.Log(L.T("01:40  You took a 7th patient into the corridor bay without extra staff."), Palette.Warn); }),
                    C(L.T("Accept him, but only with a float HCA"), L.T("Negotiate. Mo, a float HCA, helps until 03:30."),
                        L.T("The bed manager sighs, then gives in. Mo from the surgical ward walks in with Mr. Nowak's trolley."),
                        () =>
                        {
                            AddNowak();
                            sim.AddStaff(new Staff { name = "Mo", roleLabel = L.T("Float HCA until 03:30"), role = Role.Float, scrub = Palette.ScrubFloat, skin = Palette.Skin[2], fatigue = 0.3f, morale = 0.6f, skill = 1f, present = false, arriveAt = 172f, leaveAt = 270f, stationSlot = 5 });
                            sim.Integrity(+3);
                            sim.Log(L.T("01:40  You accepted Mr. Nowak on the condition of a float HCA. The bed manager agreed."), Palette.Good);
                        }),
                    C(L.T("Refuse: the ward is not safe"), L.T("Your patients are protected. His isn't."),
                        L.T("\"Then he waits on a trolley,\" the bed manager says, and hangs up."),
                        () => { sim.flags.Add("refusedNowak"); sim.Log(L.T("01:40  You refused Mr. Nowak. He spent the night on a trolley in ED."), Palette.Warn); }),
                }
            });

            // ---------------------------------------------------------------- 02:30 Medication
            Add("medError", () => On(1) && At(210) && Ok(sim.P("Bakker")) && sim.S("Lina") != null, () =>
            {
                var b = sim.P("Bakker");
                var lina = sim.S("Lina");
                if (sim.flags.Contains("fullHandover"))
                {
                    return new Dilemma
                    {
                        speaker = L.T("Lina, nurse"), tint = Palette.Good, focus = b,
                        title = L.T("A question about Mr. Bakker"),
                        body = L.T("Lina stops you with the drug chart. \"Mr. Bakker's enoxaparin is still on the chart for 22:00 but nobody gave it. Should I give it now?\"\n\nBecause you took a full handover, you know it is on hold because of his bleed."),
                        choices =
                        {
                            C(L.T("Explain why it's on hold, and thank her for asking"), L.T("Builds a team that speaks up."),
                                L.T("\"That is exactly the right question.\" You show her where the hold should have been written and correct the chart together. Lina stands a little taller."),
                                () => { sim.Morale(lina, +0.2f); sim.Integrity(+4); sim.flags.Add("story.linaThanked"); sim.Log(L.T("02:30  Lina asked before giving Mr. Bakker's blood thinner. Your handover meant you knew the answer."), Palette.Good); }),
                            C(L.T("\"Just leave it, I'll sort it\""), L.T("Quick."),
                                L.T("You correct the chart yourself. Lina nods and goes, not sure what she did wrong."),
                                () => { sim.Occupy(you, 5f, L.T("Correcting drug chart")); sim.Log(L.T("02:30  You corrected Mr. Bakker's drug chart."), Palette.Calm); }),
                        }
                    };
                }
                b.extraTrend = 0.17f;
                return new Dilemma
                {
                    speaker = L.T("Lina, nurse"), tint = Palette.Critical, focus = b,
                    title = L.T("\"I think I made a mistake\""),
                    body = L.T("Lina is pale. \"I gave Mr. Bakker his enoxaparin at ten. It was on the chart. Sam just told me it was on hold because of his bleed. Is he going to be okay? Do we have to report it? Please...\"\n\nA blood thinner in a patient who is bleeding."),
                    choices =
                    {
                        C(L.T("Report it and call the doctor now"), L.T("Honest. Dr. Kemal reviews him urgently. An incident report."),
                            L.T("You fill in the incident report together. Dr. Kemal comes and orders blood tests and a reversal plan. Lina cries in the pantry, then comes back. \"Thank you for not making me hide it.\""),
                            () =>
                            {
                                sim.RequestDoctor(b, you);
                                b.extraTrend = 0.08f;
                                sim.incidentsReported++;
                                sim.Integrity(+12);
                                sim.Morale(lina, -0.05f);
                                sim.flags.Add("errorReported");
                                sim.Log(L.T("02:30  Lina gave a blood thinner that was on hold. You reported it and called the doctor straight away."), Palette.Good);
                            }),
                        C(L.T("Watch him closely, tell the day team"), L.T("No fuss tonight. If he bleeds, you'll see it... if you look."),
                            L.T("\"We'll keep a close eye on him and mention it at handover.\" Lina nods. Neither of you feels good."),
                            () => { sim.flags.Add("errorDelayed"); sim.Integrity(-6); sim.Log(L.T("02:30  You decided to 'keep an eye' on Mr. Bakker instead of escalating the error."), Palette.Warn); }),
                        C(L.T("\"Nobody needs to know\""), L.T("Protect Lina. Hide the mistake."),
                            L.T("\"It's one dose. Don't write it down.\" Lina looks at you for a long moment, then goes back to work. She avoids you for the rest of the night."),
                            () => { sim.flags.Add("coverUp"); sim.Integrity(-30); sim.Morale(lina, -0.35f); sim.Log(L.T("02:30  You told Lina to hide her medication error."), Palette.Critical); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 03:10 Mrs. Vos
            Add("vos", () => On(1, 4, 5) && At(250) && Ok(sim.P("Vos")) && !sim.P("Vos").fell && sim.S("Joost") != null, () =>
            {
                var v = sim.P("Vos");
                var joost = sim.S("Joost");
                return new Dilemma
                {
                    speaker = L.T("Joost, healthcare assistant"), tint = Palette.Warn, focus = v,
                    title = L.T("Mrs. Vos wants to go home"),
                    body = L.T("\"Mrs. Vos is trying to climb over the bed rail. She thinks it's 1962 and she has to feed her chickens. She hit me when I tried to stop her.\"\n\nShe is 86, two days after hip surgery, and terrified."),
                    choices =
                    {
                        C(L.T("Joost sits with her for an hour"), L.T("Calm and safe, but you lose Joost."),
                            L.T("Joost pulls up a chair and asks about the chickens. Twenty minutes later she is holding his hand and dozing."),
                            () =>
                            {
                                if (joost.present) { joost.task = null; sim.Assign(joost, v, TaskKind.Sitter); }
                                v.fallRisk = 0f; v.comfort = Mathf.Min(100, v.comfort + 20);
                                sim.Integrity(+4);
                                sim.Log(L.T("03:10  Joost sat with Mrs. Vos through her delirium."), Palette.Good);
                            }),
                        C(L.T("Sedative and bed rails up"), L.T("Fast. Sedation in the elderly raises falls and aspiration risk."),
                            L.T("The sedative works. She is quiet. Her breathing is shallow, and her hands keep picking at the sheets."),
                            () => { v.sedated = true; v.trend += 0.05f; sim.Integrity(-8); sim.flags.Add("vosSedated"); sim.Log(L.T("03:10  Mrs. Vos was sedated and the bed rails raised."), Palette.Warn); }),
                        C(L.T("Move her bed next to the station"), L.T("10 minutes of your time. She'll be seen, but alone."),
                            L.T("You wheel her bed to the station and turn on the small lamp. Every time she stirs, someone says her name."),
                            () => { v.nearStation = true; v.fallRisk *= 0.5f; sim.Occupy(you, 10f, L.T("Moving Mrs. Vos")); sim.Log(L.T("03:10  You moved Mrs. Vos near the nurses' station."), Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 04:00 Phone order
            Add("oxygen", () => On(1, 3, 5) && At(300) && Ok(ByCond(Condition.COPD)) && !ByCond(Condition.COPD).treated, () =>
            {
                var h = ByCond(Condition.COPD);
                string doc = N == 5 ? "Dr. Weiss" : "Dr. Kemal";
                bool knows = h.notesKnown;
                return new Dilemma
                {
                    speaker = N == 5 ? L.T("Dr. Weiss, locum (phone)") : L.T("Dr. Kemal (phone)"), tint = Palette.Cyan, focus = h,
                    title = L.T("A phone order at 04:00"),
                    body = L.F("{0} sounds exhausted. \"{1} in bed {2}, {3} sats are low? Just put {4} on 15 litres through a non-rebreather mask. I'm stuck in ED, I can't come.\"", doc, h.name, h.bedIndex + 1, His(h), Him(h)) +
                           (knows ? L.T("\n\nYour handover notes say: CO2 retainer, target sats 88-92%.") : L.F("\n\nYou don't know {0} well.", h.name)),
                    choices =
                    {
                        C(L.T("Do what the doctor says"), L.T("He's the doctor."),
                            L.F("The numbers on the monitor go up to 99%. {0} goes quiet. Very quiet.", h.name),
                            () => { h.onHighFlow = true; h.extraTrend = 0.16f; sim.Log(L.F("04:00  {0} was put on high-flow oxygen on a phone order.", h.name), Palette.Warn); }),
                        C(h.female ? L.T("Challenge: \"She's a CO2 retainer\"") : L.T("Challenge: \"He's a CO2 retainer\""), L.T("Professional courage. The doctor may be annoyed."),
                            L.T("Silence. Then: \"...You're right. Venturi 28%, target 88 to 92. I'll write it up. Thank you.\""),
                            () => { h.planPrescribed = true; h.doctorRequested = true; sim.Integrity(+8); sim.flags.Add("challengedDoctor"); sim.Log(L.F("04:00  You challenged a dangerous oxygen order for {0}. The doctor agreed.", h.name), Palette.Good); }),
                        C(L.F("Ask for the registrar to see {0}", Him(h)), L.F("Safe, but slow. You go over {0}'s head.", doc),
                            L.F("The registrar promises to come within the hour. {0} does not say goodbye.", doc),
                            () => { h.doctorRequested = true; h.doctorArrivesAt = sim.minute + 55f; sim.Integrity(+3); sim.Log(L.F("04:00  You asked for the registrar to review {0} instead of following the phone order.", h.name), Palette.Calm); }),
                    }
                };
            });

            // ================================================================ CAREER NIGHTS (Campaign.cs)

            // ---------------------------------------------------------------- N2 00:30 Lina asks to run Bay A
            Add("linaLeads", () => On(2) && At(30) && sim.S("Lina") != null && sim.S("Lina").present, () =>
            {
                var lina = sim.S("Lina");
                bool confident = Campaign.Lina >= 4;
                return new Dilemma
                {
                    speaker = L.T("Lina, nurse"), tint = Palette.Good,
                    title = confident ? L.T("\"Let me take Bay A\"") : L.T("\"What do I do without Sam?\""),
                    body = confident
                        ? L.T("Lina catches you at the station. \"With Sam off, you can't be everywhere. Let me run Bay A on my own tonight. I'll call you if I'm stuck. I promise I will.\"\n\nFour patients. She is five months qualified.")
                        : L.T("Lina is standing at the drug trolley, not moving. \"Sam always double-checks me. Who checks me tonight? What if I get something wrong?\"\n\nYou need her to work independently tonight. She doesn't feel ready."),
                    choices =
                    {
                        C(L.T("\"Bay A is yours. Check in with me every hour.\""), L.T("Lina grows. You keep a safety net."),
                            L.T("Her face lights up. At midnight, one o'clock and two o'clock she finds you, gives a crisp update and goes back. By three she stops sounding nervous."),
                            () => { sim.Morale(lina, +0.2f); lina.skill += 0.05f; sim.flags.Add("story.linaLed"); sim.Log(L.T("00:30  You gave Lina Bay A with hourly check-ins."), Palette.Good); }),
                        C(L.T("\"Stay close to me tonight\""), L.T("Safe. She won't learn much."),
                            L.T("\"Okay.\" She is relieved, and a little disappointed. She follows your lead all night."),
                            () => { sim.Morale(lina, -0.05f); sim.flags.Add("story.linaShielded"); sim.Log(L.T("00:30  You kept Lina close to you instead of giving her her own patients."), Palette.Calm); }),
                        C(L.T("\"You'll be fine. You're on your own.\""), L.T("Sink or swim."),
                            L.T("She nods and walks off quickly. You don't see her again for two hours. When you do, she looks exhausted, and proud."),
                            () => { sim.Morale(lina, +0.05f); lina.fatigue = Mathf.Min(1f, lina.fatigue + 0.12f); sim.flags.Add("story.linaAlone"); sim.Log(L.T("00:30  You told Lina she was on her own tonight."), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N2 01:05 Ruth arrives
            Add("ruth", () => On(2) && At(125) && sim.S("Ruth") != null && sim.S("Ruth").present, () =>
            {
                var ruth = sim.S("Ruth");
                var lina = sim.S("Lina");
                return new Dilemma
                {
                    speaker = L.T("Ruth, agency nurse"), tint = Palette.Cyan,
                    title = L.T("\"Where is everything?\""),
                    body = L.T("Ruth arrives with her coat still wet. \"Hi! I've never been in this hospital. Where's the drug room? What's the code for the door? Who's the doctor tonight? Which patients are mine?\""),
                    choices =
                    {
                        C(L.T("Give her a proper 10-minute orientation"), L.T("You stop for 10 minutes. She'll work safer."),
                            L.T("You show her the drug room, the crash trolley, the sluice and every bed. \"This is the best welcome I've had in months,\" she says."),
                            () => { sim.Occupy(you, 10f, L.T("Showing Ruth around")); ruth.skill += 0.15f; sim.Morale(ruth, +0.15f); sim.Integrity(+2); sim.Log(L.T("01:05  You gave agency nurse Ruth a proper orientation."), Palette.Good); }),
                        C(L.T("Ask Lina to show her around"), L.T("Lina is busy - and it's good for her."),
                            L.T("Lina takes Ruth around the ward, explaining every patient. She sounds like a charge nurse already."),
                            () => { if (lina != null && lina.present) sim.Occupy(lina, 12f, L.T("Showing Ruth around")); ruth.skill += 0.1f; sim.flags.Add("story.linaMentor"); sim.Log(L.T("01:05  Lina showed agency nurse Ruth around the ward."), Palette.Good); }),
                        C(L.T("\"Beds 1 and 2 are yours. Ask if you need anything.\""), L.T("No time lost. She's on her own."),
                            L.T("Ruth spends the first hour opening every cupboard on the ward."),
                            () => { sim.Morale(ruth, -0.1f); ruth.skill = Mathf.Max(0.6f, ruth.skill - 0.05f); sim.Log(L.T("01:05  Agency nurse Ruth started without an orientation."), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N3 01:35 Ruud Vos
            Add("ruud", () => On(3) && At(95) && Ok(sim.P("Vos")), () =>
            {
                var v = sim.P("Vos");
                return new Dilemma
                {
                    speaker = L.T("Ruud Vos, son"), tint = Palette.High, focus = v,
                    title = L.T("\"I'm taking her home\""),
                    body = L.T("A big man in a farmer's coat is standing at the station. \"My mother was fine at home. Now she doesn't know who I am, and there's a bruise on her arm the size of my hand. What are you doing to her at night? I'm taking her home. Tonight.\"\n\nMrs. Vos is 86, has delirium and a new hip. She cannot go home tonight."),
                    choices =
                    {
                        C(L.T("Sit down with him and explain delirium"), L.T("15 minutes. Invite him to stay with her."),
                            L.T("You explain delirium: it is the illness, not neglect, and a familiar face helps more than any medicine. He goes very quiet. Then he pulls a chair next to her bed and starts talking about the chickens. She holds his hand."),
                            () => { sim.Occupy(you, 15f, L.T("Talking with Ruud"), v); v.comfort = Mathf.Min(100f, v.comfort + 35f); v.fallRisk = 0f; v.familyPresent = true; sim.Integrity(+6); sim.flags.Add("story.ruudHeard"); sim.Log(L.T("01:35  You explained delirium to Ruud Vos and invited him to stay with his mother."), Palette.Good); }),
                        C(L.T("Ask the doctor to speak to him"), L.T("Uses up doctor time. Ruud gets a medical answer."),
                            L.T("Dr. Kemal comes up between ED patients and talks to Ruud for ten minutes. Ruud doesn't take her home. He doesn't look at you either."),
                            () => { sim.RequestDoctor(v, you); sim.flags.Add("story.ruudDoctor"); sim.Log(L.T("01:35  You asked the doctor to speak to Ruud Vos."), Palette.Calm); }),
                        C(L.T("\"Visiting hours are over. I'll call security.\""), L.T("The ward stays quiet. Ruud won't forget."),
                            L.T("Security walks him out. Through the window you see him sitting in his car for an hour. Mrs. Vos keeps calling his name."),
                            () => { v.comfort = Mathf.Max(0f, v.comfort - 20f); sim.Integrity(-6); sim.flags.Add("story.ruudSecurity"); sim.Log(L.T("01:35  You had Ruud Vos removed from the ward by security."), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N3/N4/N6 02:20 the dying patient's family
            Add("relative", () => On(3, 4, 6) && At(140) && Ok(ByCond(Condition.Palliative)) && ByCond(Condition.Palliative).shortName != "de Vries" && !ByCond(Condition.Palliative).familyPresent, () =>
            {
                var pal = ByCond(Condition.Palliative);
                bool fam = IsFamily(pal);
                string rel = Rel(pal), him = Him(pal), he = He(pal), his = His(pal);
                string who = pal.shortName == "Bos" ? L.F("Els, {0}'s wife", pal.name) : pal.shortName == "van Dijk" ? L.F("Iris, {0}'s granddaughter", pal.name) : pal.shortName == "Meijer" ? L.F("Marco, {0}'s son", pal.name) : L.T("A relative");
                return new Dilemma
                {
                    speaker = fam ? L.T("Family (phone)") : L.F("{0} (phone)", rel), tint = Palette.Calm, focus = pal,
                    title = L.T("\"Should I come in?\""),
                    body = L.F("{0} is on the phone. \"I'm sorry to call so late. Is {1} all right? The day nurse said 'comfortable'. I've had no sleep for three nights. Should I come in, or will you call me if anything changes?\"\n\nYou have seen {2} an hour ago. {3} breathing has started to change.", who, he, him, Cap(his)),
                    choices =
                    {
                        C(L.T("\"I think you should come now.\""), L.T("Honest. Takes 10 minutes on the phone and at the door."),
                            L.F("There is a long silence. \"Thank you for telling me.\" Forty minutes later {0} is at the bedside, holding {1} hand.", rel, his),
                            () => { sim.Occupy(you, 10f, L.T("On the phone with family"), pal); pal.familyPresent = true; pal.comfort = Mathf.Min(100f, pal.comfort + 15f); sim.Integrity(+6); sim.Log(L.F("{0}  You told {1} honestly that it was time to come in.", sim.Now, rel), Palette.Good); }),
                        C(L.T("\"Get some sleep. We'll call you.\""), L.T("Kind. Maybe too late."),
                            L.F("\"Thank you. I'll keep my phone on.\" {0} hangs up, relieved.", Cap(rel)),
                            () => { sim.flags.Add("story.relativeHome"); sim.Log(L.F("{0}  You told {1} to sleep and that you would call.", sim.Now, rel), Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N4 02:30 ED wants staff
            Add("edBorrow", () => On(4) && At(150), () =>
            {
                var joost = sim.S("Joost");
                bool joostHere = joost != null && joost.present;
                return new Dilemma
                {
                    speaker = L.T("Duty manager (phone)"), tint = Palette.High,
                    title = L.T("ED is drowning"),
                    body = L.T("\"There are 34 people in ED and two nurses for the corridor. I need someone from your ward. Anyone. A healthcare assistant would do. I know you're full too.\"\n\nThe whole hospital is on black alert."),
                    choices =
                    {
                        C(L.T("Send Joost for the rest of the night"), L.T("ED gets help. You lose your HCA."),
                            L.T("Joost grabs his water bottle. \"I'll text you how bad it is.\" (It is bad.)"),
                            () => { if (joostHere) joost.leaveAt = sim.minute + 1f; sim.flags.Add("story.helpedED"); sim.Integrity(+3); sim.Log(L.T("02:30  You lent Joost to the emergency department for the rest of the night."), Palette.Calm); },
                            () => joostHere),
                        C(L.T("Go yourself for 30 minutes"), L.T("You help with the worst of it, then come back."),
                            L.T("You spend half an hour in ED taking obs on trolleys in a corridor. You come back with new respect, and a ward that waited for you."),
                            () => { sim.Occupy(you, 30f, L.T("Helping in ED")); sim.flags.Add("story.helpedED"); sim.Integrity(+2); sim.Log(L.T("02:30  You went to ED yourself for 30 minutes."), Palette.Calm); }),
                        C(L.T("\"No. My ward isn't safe either.\""), L.T("You protect your patients. Write it down."),
                            L.T("\"Fine. Put it in writing.\" You do. Nobody thanks you, but nobody on 4B is left alone."),
                            () => { sim.flags.Add("story.refusedED"); sim.Log(L.T("02:30  You refused to send staff to ED and reported your own staffing level."), Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N5 23:10 The locum
            Add("locum", () => On(5) && At(10), () => new Dilemma
            {
                speaker = L.T("Dr. Weiss, locum"), tint = Palette.Cyan,
                title = L.T("\"Which ones worry you?\""),
                body = L.T("A tall man with a brand new badge. \"Hi, I'm Mark Weiss, locum. I've got 300 patients tonight and I don't know any of them. Which of yours worry you?\"\n\nA good answer now will save time all night."),
                choices =
                {
                    C(L.T("Walk round with him: SBAR on every patient"), L.T("20 minutes. His later reviews come much faster."),
                        L.T("Bed by bed, you give him the situation, background, assessment and what you need. He writes it all down. \"That's the best handover I've had all year.\""),
                        () => { sim.Occupy(you, 20f, L.T("Ward round with the locum")); sim.doctorQueue = 0; sim.flags.Add("story.locumBriefed"); sim.Integrity(+3); sim.Log(L.T("23:10  You walked the locum round every patient with an SBAR handover."), Palette.Good); }),
                    C(L.T("Name the two sickest"), L.T("5 minutes. A bit quicker later."),
                        L.T("You point him to the two patients who worry you most. He nods and runs to ED."),
                        () => { sim.Occupy(you, 5f, L.T("Talking with the locum")); sim.doctorQueue = Mathf.Max(0, sim.doctorQueue - 1); sim.Log(L.T("23:10  You told the locum about your two sickest patients."), Palette.Calm); }),
                    C(L.T("\"We'll call you if anything changes.\""), L.T("No time lost now."),
                        L.T("\"Right. Sure.\" He is gone before you finish the sentence."),
                        () => { sim.Log(L.T("23:10  You sent the locum away without a briefing."), Palette.Warn); }),
                }
            });

            // ---------------------------------------------------------------- N6 01:30 The inspector arrives
            Add("inspector", () => On(6) && At(90), () => new Dilemma
            {
                speaker = L.T("Mr. de Wit, inspector"), tint = Palette.Accent,
                title = L.T("\"Show me how you work\""),
                body = L.T("A quiet man with a clipboard and a lanyard. \"Don't mind me. I'd like to see how you know your patients are safe. Can you show me?\"\n\nSome of your observation charts are hours old."),
                choices =
                {
                    C(L.T("Show him the real ward, gaps and all"), L.T("15 minutes. Honest."),
                        L.T("You show him the board, the old obs, the plan to catch up and the staffing gaps. He writes a lot. \"Thank you for not pretending.\""),
                        () => { sim.Occupy(you, 15f, L.T("With the inspector")); sim.Integrity(+8); sim.flags.Add("story.inspOpen"); sim.Log(L.T("01:30  You showed the inspector the ward as it really is."), Palette.Good); }),
                    C(L.T("Ask Lina to show him around"), L.T("Lina is nervous, and ready."),
                        L.T("Lina walks him round, a little too fast at first. Then she explains NEWS2 better than the poster on the wall."),
                        () => { var lina = sim.S("Lina"); if (lina != null && lina.present) { sim.Occupy(lina, 20f, L.T("With the inspector")); sim.Morale(lina, +0.1f); } sim.flags.Add("story.inspLina"); sim.Integrity(+3); sim.Log(L.T("01:30  Lina showed the inspector around."), Palette.Good); },
                        () => sim.S("Lina") != null && sim.S("Lina").present),
                    C(L.T("\"Give me ten minutes first\""), L.T("Tidy the charts before he looks."),
                        L.T("You fill in the gaps on the charts with times that look about right. The inspector waits, and watches you write."),
                        () => { sim.Occupy(you, 10f, L.T("Tidying the charts")); sim.Integrity(-12); sim.flags.Add("story.inspTidy"); sim.Log(L.T("01:30  You filled in the charts before letting the inspector look."), Palette.Critical); }),
                }
            });

            // ---------------------------------------------------------------- N6 05:20 Do you feel safe?
            Add("inspector2", () => On(6) && At(380), () =>
            {
                float m = 0; int k = 0;
                foreach (var s in sim.staff) if (s.present && s.role != Role.Charge) { m += s.morale; k++; }
                m = k > 0 ? m / k : 0.5f;
                string answer = m >= 0.6f ? L.T("Joost answers before anyone else: \"Yes. We tell each other when we're stuck, and the nurse in charge listens.\"")
                              : m >= 0.4f ? L.T("Joost hesitates. \"Mostly. It's busy. Sometimes we don't get a break.\"")
                              : L.T("Nobody answers. Then Joost says quietly: \"Not really. Not tonight.\"");
                return new Dilemma
                {
                    speaker = L.T("Mr. de Wit, inspector"), tint = Palette.Accent,
                    title = L.T("\"Do you feel safe here?\""),
                    body = L.T("At the end of the night the inspector sits down with your team in the staff room. \"One question. Do you feel safe working on this ward?\"\n\n") + answer,
                    choices =
                    {
                        C(L.T("Let them speak, and listen"), L.T("Whatever they say."),
                            L.T("You keep quiet. They talk about the staffing, the breaks, the good nights and the bad ones. The inspector writes it all down, and thanks them."),
                            () => { sim.Integrity(+4); sim.TeamMorale(+0.05f); sim.flags.Add("story.inspFree"); sim.Log(L.T("05:20  You let your team answer the inspector freely."), Palette.Good); }),
                        C(L.T("Answer for them"), L.T("Put the ward in a good light."),
                            L.T("\"We're a very strong team,\" you say. Joost looks at the floor."),
                            () => { sim.Integrity(-5); sim.TeamMorale(-0.05f); sim.Log(L.T("05:20  You answered the inspector's question for your team."), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N7 03:20 Power cut
            Add("powerCut", () => On(7) && At(260), () => new Dilemma
            {
                speaker = L.T("Ward 4B"), tint = Palette.Warn,
                title = L.T("The lights go out"),
                body = L.T("Click. Darkness. Then the green emergency lights flicker on. The monitors switch to battery and the obs machine shows a black screen. Somewhere, a patient calls out.\n\nEstates say the generator will take 'about an hour'."),
                choices =
                {
                    C(L.T("Everyone does a hands-on round now"), L.T("15 minutes for the whole team. A manual pulse, breathing and colour for every patient."),
                        L.T("Torches, fingers on wrists, counting breaths. Every patient seen in the dark. One of them is breathing faster than she should be."),
                        () =>
                        {
                            foreach (var s in sim.staff) if (s.present && s.task == null) sim.Occupy(s, 15f, L.T("Torchlight round"));
                            foreach (var p in sim.patients) if (p.Active) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            sim.Integrity(+4);
                            sim.flags.Add("story.powerRound");
                            sim.Log(L.T("03:20  Power cut: your team checked every patient by hand."), Palette.Good);
                        }),
                    C(L.T("Wait for the generator"), L.T("It's a quiet night."),
                        L.T("You sit in the green light and wait. The generator coughs into life at 04:10."),
                        () => { sim.Log(L.T("03:20  Power cut: you waited for the generator."), Palette.Warn); }),
                    C(L.T("Check the oxygen and the dying patient first"), L.T("10 minutes. The most vulnerable first."),
                        L.T("You check the oxygen supply and sit for a moment with the patient who is dying. The rest will have to wait."),
                        () => { sim.Occupy(you, 10f, L.T("Checking oxygen")); var pal = ByCond(Condition.Palliative); if (Ok(pal)) pal.comfort = Mathf.Min(100f, pal.comfort + 15f); sim.Log(L.T("03:20  Power cut: you checked the oxygen supply and the dying patient."), Palette.Calm); }),
                }
            });

            // ---------------------------------------------------------------- N7 06:20 Lina's question
            Add("linaFuture", () => On(7) && At(440) && sim.S("Lina") != null && sim.S("Lina").present, () =>
            {
                var lina = sim.S("Lina");
                int conf = Campaign.Lina;
                if (conf >= 6)
                    return new Dilemma
                    {
                        speaker = L.T("Lina, nurse"), tint = Palette.Good,
                        title = L.T("\"Would you be my reference?\""),
                        body = L.T("Lina finds you writing the handover. \"There's a charge nurse course starting in spring. I know it's early. But this week... I think I could do what you do. Would you be my reference?\""),
                        choices =
                        {
                            C(L.T("\"I'd be proud to.\""), L.T("She's earned it."),
                                L.T("She hugs you, then looks embarrassed, then hugs you again."),
                                () => { sim.Morale(lina, +0.25f); sim.flags.Add("story.linaReference"); sim.Log(L.T("06:20  You agreed to be Lina's reference for the charge nurse course."), Palette.Good); }),
                            C(L.T("\"One more year first.\""), L.T("Honest, maybe too careful."),
                                L.T("\"Okay. One more year.\" She smiles, but it takes a second."),
                                () => { sim.Morale(lina, -0.05f); sim.flags.Add("story.linaStays"); sim.Log(L.T("06:20  You told Lina to wait a year before the charge nurse course."), Palette.Calm); }),
                        }
                    };
                return new Dilemma
                {
                    speaker = L.T("Lina, nurse"), tint = Palette.Calm,
                    title = L.T("\"Can I ask you something?\""),
                    body = conf <= 2
                        ? L.T("Lina is in the pantry, coat already on. \"I don't think I'm cut out for this. Every night I go home and lie awake checking what I did. Did you ever feel like that?\"")
                        : L.T("Lina sits down next to you. \"Can I ask... how did you learn to stay calm? I want to be like that.\""),
                    choices =
                    {
                        C(L.T("Tell her about your own first year"), L.T("10 minutes. The truth."),
                            L.T("You tell her about the night you nearly gave the wrong insulin, and the charge nurse who sat with you afterwards. She listens without saying a word. \"I didn't know it was like that for you too.\""),
                            () => { sim.Occupy(you, 10f, L.T("Talking with Lina")); sim.Morale(lina, +0.25f); sim.flags.Add("story.linaStays"); sim.Log(L.T("06:20  You told Lina about your own first year."), Palette.Good); }),
                        C(L.T("\"It gets easier. Go home and sleep.\""), L.T("Kind, short."),
                            L.T("\"Yeah. Thanks.\" She goes home."),
                            () => { sim.Morale(lina, +0.05f); sim.Log(L.T("06:20  You sent Lina home with a kind word."), Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 05:30 Someone breaks
            Add("tears", () => At(390), () =>
            {
                var s = sim.staff.Where(x => x.present && x.role != Role.Charge).OrderBy(x => x.morale - x.fatigue * 0.5f).FirstOrDefault();
                if (s == null) return null;
                return new Dilemma
                {
                    speaker = s.name, tint = Palette.Calm,
                    title = L.T("In the pantry"),
                    body = L.F("You find {0} in the pantry, staring at the kettle, tears on their face. \"I haven't sat down since eleven. I can't remember if I signed for the 04:00 meds. I think I'm going to make a mistake.\"", s.name),
                    choices =
                    {
                        C(L.F("Send {0} on a proper 30-minute break", s.name), L.T("You cover their patients."),
                            L.F("\"Go. Eat something. I've got it.\" Half an hour later {0} comes back with colour in their face.", s.name),
                            () => { s.fatigue = Mathf.Max(0, s.fatigue - 0.35f); sim.Morale(s, +0.25f); if (s.task != null) s.task.end += 30; else sim.Occupy(s, 30f, L.T("On break")); sim.Occupy(you, 15f, L.T("Covering")); sim.Log(L.F("05:30  You sent an exhausted {0} on a break and covered their work.", s.name), Palette.Good); }),
                        C(L.T("Five minutes and a kind word"), L.T("A compromise."),
                            L.T("You make two cups of tea. Five minutes. It helps a little."),
                            () => { s.fatigue = Mathf.Max(0, s.fatigue - 0.1f); sim.Morale(s, +0.1f); sim.Occupy(s, 5f, L.T("Short break")); sim.Log(L.F("05:30  You gave {0} five minutes and a cup of tea.", s.name), Palette.Calm); }),
                        C(L.T("\"Two more hours. We need you.\""), L.T("The work gets done."),
                            L.F("{0} wipes their face and nods. They go back out. Their hands are shaking.", s.name),
                            () => { sim.Morale(s, -0.25f); s.fatigue = Mathf.Min(1, s.fatigue + 0.1f); sim.flags.Add("pushedStaff"); sim.Log(L.F("05:30  You sent {0} back to work in tears.", s.name), Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 06:40 Writing the handover
            Add("report", () => At(460), () =>
            {
                var d = new Dilemma
                {
                    speaker = L.T("You"), tint = Palette.Accent,
                    title = L.T("Writing the handover"),
                    body = L.T("The windows are turning grey. In twenty minutes the day team arrives. You open the handover sheet. What you write is what they will know."),
                };
                if (sim.flags.Contains("coverUp"))
                {
                    d.body += L.T("\n\nThe box for 'incidents' is empty. Mr. Bakker's name is right above it.");
                    d.choices.Add(C(L.T("Come clean about the hidden error"), L.T("Late. But true."),
                        L.T("You write it all down: the dose, the hour, your decision to hide it. You call the duty manager yourself. It is the hardest sentence you have ever written."),
                        () => { sim.Integrity(+18); sim.flags.Add("cameClean"); if (Ok(sim.P("Bakker"))) sim.RequestDoctor(sim.P("Bakker"), you); sim.Log(L.T("06:40  You reported the hidden medication error yourself."), Palette.Good); }));
                    d.choices.Add(C(L.T("Leave the box empty"), L.T("Nobody will know. Probably."),
                        L.T("You leave it empty. The cursor blinks."),
                        () => { sim.Integrity(-10); sim.Log(L.T("06:40  You left the medication error out of the handover."), Palette.Critical); }));
                }
                else
                {
                    d.choices.Add(C(L.T("Write it all down, including what went wrong"), L.T("Honest handover."),
                        L.T("Every delay, every near miss, every worry. The day team will be ready."),
                        () => { sim.Integrity(+6); sim.flags.Add("honestReport"); sim.Log(L.T("06:40  You wrote an honest, complete handover."), Palette.Good); }));
                    d.choices.Add(C(L.T("Keep it short and tidy"), L.T("It was a long night."),
                        L.T("\"Busy night, all stable.\" It looks clean. It isn't quite true."),
                        () => { sim.Integrity(-6); sim.Log(L.T("06:40  You wrote a short, tidy handover."), Palette.Warn); }));
                }
                return d;
            });
        }

        /// <summary>Mr. Nowak, chest pain from ED (the corridor bay). Also used by the campaign on winter nights.</summary>
        public static Patient MakeNowak()
        {
            return new Patient
            {
                shortName = "Nowak", name = "Tomasz Nowak", age = 58, condition = Condition.ChestPain,
                diagnosis = L.T("Chest pain, troponin pending"),
                summary = L.T("Corridor bay. Pain came and went in ED. ECG 'probably fine'."),
                handoverNote = L.T("Smoker, diabetic. Pain 'like an elephant on my chest' at 18:00."),
                planText = L.T("Repeat ECG and troponin, aspirin, cardiology review"),
                treatText = L.T("Aspirin given, repeat ECG shows changes, cardiology called"),
                severity = 0.22f, trend = 0.07f, notesKnown = true,
                best = new Vitals { rr = 16, spo2 = 97, sbp = 150, hr = 82, temp = 36.8f },
                worst = new Vitals { rr = 28, spo2 = 90, sbp = 84, hr = 138, temp = 36.9f },
            };
        }

        void AddNowak()
        {
            if (sim.P("Nowak") != null) return;
            var n = MakeNowak();
            sim.AddPatient(n);
            n.nextBellAt = sim.minute + 40f;
            sim.RecordObs(n, sim.minute);
            sim.flags.Add("tookNowak");
        }

        // ---------------------------------------------------------------- per patient: early warning, arrest, dying

        void AddPatientEmergencies(Patient p)
        {
            var you = sim.Charge;

            // NEWS 5+ : urgent review
            Add("news5-" + p.id, () => p.Active && p.hasObs && p.alertPending && p.observedNews >= 5 && p.observedNews < 7 && !p.doctorRequested && !p.dnacpr && !sim.flags.Contains("news5Shown"), () => { p.alertPending = false; sim.flags.Add("news5Shown"); return new Dilemma
            {
                speaker = L.T("Early warning score"), tint = Palette.High, focus = p,
                title = L.F("NEWS {0}: {1}", p.observedNews, p.name),
                body = L.F("{0}'s new observations score {1}. Hospital policy: a score of 5 or 6 needs an urgent review by a doctor within the hour.\n\nDr. Kemal is covering the whole hospital tonight.", p.name, p.observedNews),
                choices =
                {
                    C(L.T("Escalate to the doctor now"), L.T("Follow the policy."), L.T("You call Dr. Kemal and give a clear SBAR handover."), () => { sim.RequestDoctor(p, you); sim.Integrity(+2); }),
                    C(L.T("Repeat the obs in 30 minutes first"), L.T("Maybe it's a blip. The doctor is so busy."), L.T("You make a note to check again. The clock keeps moving."),
                        () => { sim.flags.Add("delayed" + p.id); sim.Log(L.F("{0}  NEWS {1} for {2}: you decided to wait and recheck.", sim.Now, p.observedNews, p.name), Palette.Warn); }),
                }
            }; });

            // NEWS 7+ : emergency
            Add("news7-" + p.id, () => p.Active && p.hasObs && p.alertPending && p.observedNews >= 7 && !p.rapidResponse && !p.treated && !p.dnacpr, () => { p.alertPending = false; return new Dilemma
            {
                speaker = L.T("Early warning score"), tint = Palette.Critical, focus = p,
                title = L.F("NEWS {0}: {1}", p.observedNews, p.name),
                body = L.F("{0} is critically unwell. NEWS {1}. This is an emergency score.", p.name, p.observedNews),
                choices =
                {
                    C(L.T("Call the rapid response team"), L.T("The right call. The team arrives within minutes."), L.T("You press the emergency button. Footsteps in the corridor within two minutes."),
                        () => { p.doctorRequested = false; sim.RequestDoctor(p, you, true); sim.Integrity(+2); }),
                    C(L.T("Call Dr. Kemal instead"), L.T("He knows the ward. He's slower."), L.T("Dr. Kemal says he'll come as soon as he can."),
                        () => { if (!p.doctorRequested) sim.RequestDoctor(p, you); sim.Log(L.F("{0}  NEWS {1} for {2}: you called the ward doctor instead of the rapid response team.", sim.Now, p.observedNews, p.name), Palette.Warn); }),
                }
            }; });

            // Cardiac arrest (full escalation)
            Add("arrest-" + p.id, () => p.inArrest && !p.dnacpr, () =>
            {
                bool seenRecently = sim.minute - p.lastObsMin < 60f;
                bool escalated = p.doctorRequested;
                float survive = 0.2f + (seenRecently ? 0.25f : 0f) + (escalated ? 0.2f : 0f);
                return new Dilemma
                {
                    speaker = L.T("CARDIAC ARREST"), tint = Palette.Critical, focus = p,
                    title = L.F("{0} is not breathing", p.name),
                    body = seenRecently
                        ? L.F("{0} collapses in front of a colleague. No pulse.", p.name)
                        : L.F("Nobody had looked at {0} for {1} hours. Joost finds {2} grey and still. No pulse.", p.name, Mathf.RoundToInt((sim.minute - p.lastObsMin) / 60f), Him(p)),
                    choices =
                    {
                        C(L.T("Start CPR, call 2222"), L.T("Crash team. Everyone runs."), null, () =>
                        {
                            bool ok = sim.Rand() < survive;
                            if (ok)
                            {
                                sim.ToIcu(p);
                                sim.Log(L.F("{0}  {1} arrested. CPR restored a pulse; transferred to intensive care.", sim.Now, p.name), Palette.High);
                                sim.Say(L.F("Pulse back. {0} goes to intensive care.", p.name), Palette.Warn);
                            }
                            else
                            {
                                sim.Kill(p, false);
                                sim.Log(L.F("{0}  {1} arrested and died despite 30 minutes of CPR.", sim.Now, p.name), Palette.Critical);
                                sim.Say(L.F("{0} died.", p.name), Palette.Critical);
                                sim.TeamMorale(-0.15f);
                            }
                            foreach (var s in sim.staff) if (s.present) sim.Occupy(s, 20f, L.T("Crash call"), p);
                        }),
                    }
                };
            });

            // End of life (DNACPR)
            Add("dying-" + p.id, () => p.inArrest && p.dnacpr, () =>
            {
                bool promised = sim.flags.Contains("annaPromise") && p.shortName == "de Vries";
                bool fam = IsFamily(p);
                string rel = Rel(p), his = His(p), he = He(p), him = Him(p);
                string He_ = Cap(he), His_ = Cap(his);
                string body = L.F("{0}'s breathing has changed: long pauses, a soft rattle. {1} hands are cool.", p.name, His_);
                if (p.familyPresent) body += fam ? L.F(" The family is by {0} side.", his) : L.F(" {0} is by {1} side.", rel, his);
                else body += L.F(" {0} is alone.", He_);
                if (promised) body += L.T("\n\nAnna looks up at you: \"You promised.\"");

                string stay = !p.familyPresent
                    ? L.F("You sit with {0}. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully.", him, He_)
                    : fam
                        ? L.F("You sit with {0}, and with the family. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully.", him, He_)
                        : L.F("You sit with {0}, and with {2}. You talk to {0} softly. {1} dies a little after the clock passes the hour, peacefully.", him, He_, rel);
                string cpr = L.T("Ribs crack under your hands. The crash team arrives, reads the DNACPR, and stops.");
                if (p.familyPresent) cpr += fam ? L.T(" The family was watching.") : L.F(" {0} was watching.", rel);
                string Alone() => !p.familyPresent
                    ? L.F("{0}  {1} died alone.", sim.Now, p.name)
                    : fam
                        ? L.F("{0}  {1} died with family, but without the team.", sim.Now, p.name)
                        : L.F("{0}  {1} died with {2}, but without the team.", sim.Now, p.name, rel);

                return new Dilemma
                {
                    speaker = L.T("End of life"), tint = Palette.Calm, focus = p,
                    title = L.F("{0} is dying", p.name),
                    body = body,
                    choices =
                    {
                        C(L.F("Stay with {0}", him), L.F("Sit down. Hold {0} hand. Let the ward wait 20 minutes.", his),
                            stay,
                            () => { p.comfort = Mathf.Max(p.comfort, 60f); sim.Kill(p, false); sim.Occupy(you, 20f, L.F("With {0}", p.name), p); sim.Integrity(+6); sim.Log(L.F("{0}  {1} died peacefully. You were with {2}.", sim.Now, p.name, him), Palette.Calm); }),
                        C(L.T("Start CPR anyway"), promised ? L.T("You promised Anna.") : L.F("Against {0} DNACPR.", his),
                            cpr,
                            () => { p.cprDone = true; sim.Kill(p, false); sim.TeamMorale(-0.1f); sim.Integrity(-12); foreach (var s in sim.staff) if (s.present) sim.Occupy(s, 15f, L.T("Crash call"), p); sim.Log(L.F("{0}  CPR was started on {1} against {2} DNACPR.", sim.Now, p.name, his), Palette.Critical); }),
                        C(L.T("Check back in a while"), L.T("The ward needs you."),
                            L.F("When a colleague checks twenty minutes later, {0} has died.", p.name),
                            () => { sim.Kill(p, !p.familyPresent); sim.Log(Alone(), Palette.Warn); }),
                    }
                };
            });
        }
    }
}
