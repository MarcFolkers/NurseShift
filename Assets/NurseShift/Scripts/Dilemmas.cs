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

        void Build()
        {
            var you = sim.Charge;

            // ---------------------------------------------------------------- per-patient emergencies first
            foreach (var pp in sim.patients.ToList()) AddPatientEmergencies(pp);
            sim.PatientAdded += AddPatientEmergencies;

            // ---------------------------------------------------------------- 23:00 Handover
            Add("handover", () => true, () => new Dilemma
            {
                speaker = "Priya, day nurse", tint = Palette.Calm,
                title = "Handover",
                body = "Priya has her coat on. \"I'm so sorry, I'm already forty minutes late for my son. It was chaos today. Can we keep handover quick?\"\n\nYou have six patients you have never met. The last full set of observations was taken at 19:00.",
                choices =
                {
                    C("Full bedside handover", "Costs you 25 minutes. Priya leaves late.",
                        "You walk the bays together. You see every patient with your own eyes, re-check their obs and read every note. Priya squeezes your arm at the door: \"Thank you for doing this properly.\"",
                        () =>
                        {
                            sim.flags.Add("fullHandover");
                            foreach (var p in sim.patients) { sim.RecordObs(p, sim.minute); p.notesKnown = true; sim.Changed(p); }
                            sim.Occupy(you, 25f, "Bedside handover");
                            sim.Log("23:00  You insisted on a full bedside handover. Every patient seen, every note read.", Palette.Good);
                            sim.Integrity(+5);
                        }),
                    C("Quick verbal handover", "5 minutes. You only get the headlines.",
                        "\"Bed 1 UTI, bed 2 bleed, bed 3 hip, bed 4 COPD, bed 5 heart failure, bed 6 palliative. All fine.\" She is gone before you can ask a question. The obs on the screen are four hours old.",
                        () =>
                        {
                            sim.flags.Add("quickHandover");
                            sim.Occupy(you, 5f, "Quick handover");
                            sim.Log("23:00  You accepted a two-minute handover. The details stayed with Priya.", Palette.Warn);
                        }),
                    C("Let her go, read the written notes", "10 minutes reading. Notes may be incomplete.",
                        "Priya leaves with relief. The notes are good, but rushed: you learn most of what matters. The obs are still from 19:00.",
                        () =>
                        {
                            sim.flags.Add("writtenHandover");
                            foreach (var p in sim.patients) if (p.shortName != "Bakker") { p.notesKnown = true; sim.Changed(p); }
                            sim.Occupy(you, 10f, "Reading notes");
                            sim.Log("23:00  You let Priya go and read the written notes. Mr. Bakker's medication hold wasn't in them.", Palette.Calm);
                        }),
                }
            });

            // ---------------------------------------------------------------- 00:20 Sam's daughter
            Add("samLeaves", () => At(80), () =>
            {
                var sam = sim.S("Sam");
                return new Dilemma
                {
                    speaker = "Sam, senior nurse", tint = Palette.Warn,
                    title = "\"It's my daughter\"",
                    body = "Sam comes to you with his phone in his hand. \"My daughter has a 40 degree fever and my wife is on a night shift too. The neighbour can only stay until one. Can I go home?\"\n\nSam is your most experienced nurse. He has already worked a double shift this week.",
                    choices =
                    {
                        C("Let him go, run the ward short", "You lose your best nurse at 01:00.",
                            "\"I won't forget this.\" Sam leaves at one. The ward feels very big without him.",
                            () => { sam.leaveAt = 120f; sim.Morale(sam, +0.3f); sim.TeamMorale(+0.05f); sim.Log("00:20  You sent Sam home to his sick daughter. The team noticed.", Palette.Calm); sim.flags.Add("samHome"); }),
                        C("Let him go and book an agency nurse", "Agency nurse arrives around 02:00. Doesn't know the ward. Costs the budget.",
                            "Sam leaves at one. The staffing office finds an agency nurse, Ruth, who can be there around two.",
                            () =>
                            {
                                sam.leaveAt = 120f; sim.Morale(sam, +0.3f); sim.flags.Add("samHome"); sim.flags.Add("agency");
                                sim.AddStaff(new Staff { name = "Ruth", roleLabel = "Agency nurse, first time here", role = Role.Agency, scrub = Palette.ScrubAgency, skin = Palette.Skin[1], femaleHair = true, fatigue = 0.2f, morale = 0.55f, skill = 0.75f, present = false, arriveAt = 180f, stationSlot = 4 });
                                sim.Log("00:20  Sam went home; you booked agency nurse Ruth (EUR 640 for the night).", Palette.Calm);
                            }),
                        C("Ask him to stay", "Keeps your best nurse. Costs his trust.",
                            "Sam is quiet for a moment. \"...Fine. I'll call my sister.\" He goes back to work, checking his phone between every task.",
                            () => { sim.Morale(sam, -0.35f); sam.fatigue = Mathf.Min(1f, sam.fatigue + 0.15f); sim.flags.Add("samStayed"); sim.Log("00:20  You asked Sam to stay while his daughter was ill. He stayed. He was not really there.", Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 01:05 Anna, the daughter
            Add("anna", () => At(125) && sim.P("de Vries").Active, () =>
            {
                var hv = sim.P("de Vries");
                return new Dilemma
                {
                    speaker = "Anna de Vries, daughter", tint = Palette.Calm, focus = hv,
                    title = "\"Do everything for him\"",
                    body = "Anna has driven three hours. She stands at the station, wet coat, red eyes. \"The doctor said 'comfort care'. That means you've given up on him. If his heart stops, you will try to save him, won't you? Promise me.\"\n\nMr. de Vries has a DNACPR order. He chose it himself last week.",
                    choices =
                    {
                        C("Sit down with her and explain, honestly", "Takes 20 minutes of your time.",
                            "You find a quiet room and two cups of tea. You explain what dying will probably look like, and what CPR would do to a body this frail. She cries. Then she asks if she can hold his hand. You bring her to him.",
                            () => { sim.Occupy(you, 20f, "Talking with Anna"); hv.familyPresent = true; hv.comfort = Mathf.Min(100, hv.comfort + 25); sim.Integrity(+8); sim.flags.Add("annaHonest"); sim.Log("01:05  You sat down with Anna and told her the truth about her father's DNACPR.", Palette.Good); }),
                        C("\"The doctor will explain in the morning\"", "Saves time. She'll be alone with her fear.",
                            "\"I'm sorry, I can't discuss that now.\" Anna stares at you, then sits by her father's bed, rigid. She does not speak to the team again.",
                            () => { hv.familyPresent = true; sim.flags.Add("annaDeferred"); sim.Log("01:05  You deferred Anna's questions to the morning team.", Palette.Warn); }),
                        C("Promise you'll do everything", "Easy now. Not true.",
                            "\"Of course we will.\" Her shoulders drop with relief. You go back to the station knowing you just promised something you are not allowed to do.",
                            () => { hv.familyPresent = true; sim.flags.Add("annaPromise"); sim.Integrity(-15); sim.Log("01:05  You promised Anna CPR that her father had refused.", Palette.Critical); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 01:40 Bed manager
            Add("bedManager", () => At(160), () => new Dilemma
            {
                speaker = "Hospital bed manager (phone)", tint = Palette.High,
                title = "Emergency department is full",
                body = "\"I have 23 people waiting in ED and an ambulance queue outside. I need you to take Mr. Nowak, 58, chest pain, troponin pending. You're full, I know. Put him in the corridor bay or move someone. I need an answer now.\"",
                choices =
                {
                    C("Accept him in the corridor bay", "A 7th patient, with no extra staff.",
                        "Mr. Nowak arrives at 01:55 on a trolley, grey and apologetic. He gets the bed by the fire door.",
                        () => { AddNowak(); sim.Log("01:40  You took a 7th patient into the corridor bay without extra staff.", Palette.Warn); }),
                    C("Accept him, but only with a float HCA", "Negotiate. Mo, a float HCA, helps until 03:30.",
                        "The bed manager sighs, then gives in. Mo from the surgical ward walks in with Mr. Nowak's trolley.",
                        () =>
                        {
                            AddNowak();
                            sim.AddStaff(new Staff { name = "Mo", roleLabel = "Float HCA until 03:30", role = Role.Float, scrub = Palette.ScrubFloat, skin = Palette.Skin[2], fatigue = 0.3f, morale = 0.6f, skill = 1f, present = false, arriveAt = 172f, leaveAt = 270f, stationSlot = 5 });
                            sim.Integrity(+3);
                            sim.Log("01:40  You accepted Mr. Nowak on the condition of a float HCA. The bed manager agreed.", Palette.Good);
                        }),
                    C("Refuse: the ward is not safe", "Your patients are protected. His isn't.",
                        "\"Then he waits on a trolley,\" the bed manager says, and hangs up.",
                        () => { sim.flags.Add("refusedNowak"); sim.Log("01:40  You refused Mr. Nowak. He spent the night on a trolley in ED.", Palette.Warn); }),
                }
            });

            // ---------------------------------------------------------------- 02:30 Medication
            Add("medError", () => At(210) && sim.P("Bakker").Active, () =>
            {
                var b = sim.P("Bakker");
                var lina = sim.S("Lina");
                if (sim.flags.Contains("fullHandover"))
                {
                    return new Dilemma
                    {
                        speaker = "Lina, nurse", tint = Palette.Good, focus = b,
                        title = "A question about Mr. Bakker",
                        body = "Lina stops you with the drug chart. \"Mr. Bakker's enoxaparin is still on the chart for 22:00 but nobody gave it. Should I give it now?\"\n\nBecause you took a full handover, you know it is on hold because of his bleed.",
                        choices =
                        {
                            C("Explain why it's on hold, and thank her for asking", "Builds a team that speaks up.",
                                "\"That is exactly the right question.\" You show her where the hold should have been written and correct the chart together. Lina stands a little taller.",
                                () => { sim.Morale(lina, +0.2f); sim.Integrity(+4); sim.Log("02:30  Lina asked before giving Mr. Bakker's blood thinner. Your handover meant you knew the answer.", Palette.Good); }),
                            C("\"Just leave it, I'll sort it\"", "Quick.",
                                "You correct the chart yourself. Lina nods and goes, not sure what she did wrong.",
                                () => { sim.Occupy(you, 5f, "Correcting drug chart"); sim.Log("02:30  You corrected Mr. Bakker's drug chart.", Palette.Calm); }),
                        }
                    };
                }
                b.extraTrend = 0.17f;
                return new Dilemma
                {
                    speaker = "Lina, nurse", tint = Palette.Critical, focus = b,
                    title = "\"I think I made a mistake\"",
                    body = "Lina is pale. \"I gave Mr. Bakker his enoxaparin at ten. It was on the chart. Sam just told me it was on hold because of his bleed. Is he going to be okay? Do we have to report it? Please...\"\n\nA blood thinner in a patient who is bleeding.",
                    choices =
                    {
                        C("Report it and call the doctor now", "Honest. Dr. Kemal reviews him urgently. An incident report.",
                            "You fill in the incident report together. Dr. Kemal comes and orders blood tests and a reversal plan. Lina cries in the pantry, then comes back. \"Thank you for not making me hide it.\"",
                            () =>
                            {
                                sim.RequestDoctor(b, you);
                                b.extraTrend = 0.08f;
                                sim.incidentsReported++;
                                sim.Integrity(+12);
                                sim.Morale(lina, -0.05f);
                                sim.flags.Add("errorReported");
                                sim.Log("02:30  Lina gave a blood thinner that was on hold. You reported it and called the doctor straight away.", Palette.Good);
                            }),
                        C("Watch him closely, tell the day team", "No fuss tonight. If he bleeds, you'll see it... if you look.",
                            "\"We'll keep a close eye on him and mention it at handover.\" Lina nods. Neither of you feels good.",
                            () => { sim.flags.Add("errorDelayed"); sim.Integrity(-6); sim.Log("02:30  You decided to 'keep an eye' on Mr. Bakker instead of escalating the error.", Palette.Warn); }),
                        C("\"Nobody needs to know\"", "Protect Lina. Hide the mistake.",
                            "\"It's one dose. Don't write it down.\" Lina looks at you for a long moment, then goes back to work. She avoids you for the rest of the night.",
                            () => { sim.flags.Add("coverUp"); sim.Integrity(-30); sim.Morale(lina, -0.35f); sim.Log("02:30  You told Lina to hide her medication error.", Palette.Critical); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 03:10 Mrs. Vos
            Add("vos", () => At(250) && sim.P("Vos").Active && !sim.P("Vos").fell, () =>
            {
                var v = sim.P("Vos");
                var joost = sim.S("Joost");
                return new Dilemma
                {
                    speaker = "Joost, healthcare assistant", tint = Palette.Warn, focus = v,
                    title = "Mrs. Vos wants to go home",
                    body = "\"Mrs. Vos is trying to climb over the bed rail. She thinks it's 1962 and she has to feed her chickens. She hit me when I tried to stop her.\"\n\nShe is 86, two days after hip surgery, and terrified.",
                    choices =
                    {
                        C("Joost sits with her for an hour", "Calm and safe, but you lose Joost.",
                            "Joost pulls up a chair and asks about the chickens. Twenty minutes later she is holding his hand and dozing.",
                            () =>
                            {
                                if (joost.present) { joost.task = null; sim.Assign(joost, v, TaskKind.Sitter); }
                                v.fallRisk = 0f; v.comfort = Mathf.Min(100, v.comfort + 20);
                                sim.Integrity(+4);
                                sim.Log("03:10  Joost sat with Mrs. Vos through her delirium.", Palette.Good);
                            }),
                        C("Sedative and bed rails up", "Fast. Sedation in the elderly raises falls and aspiration risk.",
                            "The sedative works. She is quiet. Her breathing is shallow, and her hands keep picking at the sheets.",
                            () => { v.sedated = true; v.trend += 0.05f; sim.Integrity(-8); sim.flags.Add("vosSedated"); sim.Log("03:10  Mrs. Vos was sedated and the bed rails raised.", Palette.Warn); }),
                        C("Move her bed next to the station", "10 minutes of your time. She'll be seen, but alone.",
                            "You wheel her bed to the station and turn on the small lamp. Every time she stirs, someone says her name.",
                            () => { v.nearStation = true; v.fallRisk *= 0.5f; sim.Occupy(you, 10f, "Moving Mrs. Vos"); sim.Log("03:10  You moved Mrs. Vos near the nurses' station.", Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 04:00 Phone order
            Add("oxygen", () => At(300) && sim.P("Harris").Active && !sim.P("Harris").treated, () =>
            {
                var h = sim.P("Harris");
                bool knows = h.notesKnown;
                return new Dilemma
                {
                    speaker = "Dr. Kemal (phone)", tint = Palette.Cyan, focus = h,
                    title = "A phone order at 04:00",
                    body = "Dr. Kemal sounds exhausted. \"Mr. Harris in bed 4, his sats are low? Just put him on 15 litres through a non-rebreather mask. I'm stuck in ED, I can't come.\"" +
                           (knows ? "\n\nYour handover notes say: CO2 retainer, target sats 88-92%." : "\n\nYou don't know Mr. Harris well."),
                    choices =
                    {
                        C("Do what the doctor says", "He's the doctor.",
                            "The numbers on the monitor go up to 99%. Mr. Harris goes quiet. Very quiet.",
                            () => { h.onHighFlow = true; h.extraTrend = 0.16f; sim.Log("04:00  Mr. Harris was put on high-flow oxygen on a phone order.", Palette.Warn); }),
                        C("Challenge: \"He's a CO2 retainer\"", "Professional courage. The doctor may be annoyed.",
                            "Silence. Then: \"...You're right. Venturi 28%, target 88 to 92. I'll write it up. Thank you.\"",
                            () => { h.planPrescribed = true; h.doctorRequested = true; sim.Integrity(+8); sim.flags.Add("challengedDoctor"); sim.Log("04:00  You challenged a dangerous oxygen order for Mr. Harris. The doctor agreed.", Palette.Good); }),
                        C("Ask for the registrar to see him", "Safe, but slow. You go over Dr. Kemal's head.",
                            "The registrar promises to come within the hour. Dr. Kemal does not say goodbye.",
                            () => { h.doctorRequested = true; h.doctorArrivesAt = sim.minute + 55f; sim.Integrity(+3); sim.Log("04:00  You asked for the registrar to review Mr. Harris instead of following the phone order.", Palette.Calm); }),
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
                    title = "In the pantry",
                    body = $"You find {s.name} in the pantry, staring at the kettle, tears on their face. \"I haven't sat down since eleven. I can't remember if I signed for the 04:00 meds. I think I'm going to make a mistake.\"",
                    choices =
                    {
                        C($"Send {s.name} on a proper 30-minute break", "You cover their patients.",
                            "\"Go. Eat something. I've got it.\" Half an hour later they come back with colour in their face.",
                            () => { s.fatigue = Mathf.Max(0, s.fatigue - 0.35f); sim.Morale(s, +0.25f); if (s.task != null) s.task.end += 30; else sim.Occupy(s, 30f, "On break"); sim.Occupy(you, 15f, "Covering"); sim.Log($"05:30  You sent an exhausted {s.name} on a break and covered their work.", Palette.Good); }),
                        C("Five minutes and a kind word", "A compromise.",
                            "You make two cups of tea. Five minutes. It helps a little.",
                            () => { s.fatigue = Mathf.Max(0, s.fatigue - 0.1f); sim.Morale(s, +0.1f); sim.Occupy(s, 5f, "Short break"); sim.Log($"05:30  You gave {s.name} five minutes and a cup of tea.", Palette.Calm); }),
                        C("\"Two more hours. We need you.\"", "The work gets done.",
                            $"{s.name} wipes their face and nods. They go back out. Their hands are shaking.",
                            () => { sim.Morale(s, -0.25f); s.fatigue = Mathf.Min(1, s.fatigue + 0.1f); sim.flags.Add("pushedStaff"); sim.Log($"05:30  You sent {s.name} back to work in tears.", Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- 06:40 Writing the handover
            Add("report", () => At(460), () =>
            {
                var d = new Dilemma
                {
                    speaker = "You", tint = Palette.Accent,
                    title = "Writing the handover",
                    body = "The windows are turning grey. In twenty minutes the day team arrives. You open the handover sheet. What you write is what they will know.",
                };
                if (sim.flags.Contains("coverUp"))
                {
                    d.body += "\n\nThe box for 'incidents' is empty. Mr. Bakker's name is right above it.";
                    d.choices.Add(C("Come clean about the hidden error", "Late. But true.",
                        "You write it all down: the dose, the hour, your decision to hide it. You call the duty manager yourself. It is the hardest sentence you have ever written.",
                        () => { sim.Integrity(+18); sim.flags.Add("cameClean"); if (sim.P("Bakker").Active) sim.RequestDoctor(sim.P("Bakker"), you); sim.Log("06:40  You reported the hidden medication error yourself.", Palette.Good); }));
                    d.choices.Add(C("Leave the box empty", "Nobody will know. Probably.",
                        "You leave it empty. The cursor blinks.",
                        () => { sim.Integrity(-10); sim.Log("06:40  You left the medication error out of the handover.", Palette.Critical); }));
                }
                else
                {
                    d.choices.Add(C("Write it all down, including what went wrong", "Honest handover.",
                        "Every delay, every near miss, every worry. The day team will be ready.",
                        () => { sim.Integrity(+6); sim.flags.Add("honestReport"); sim.Log("06:40  You wrote an honest, complete handover.", Palette.Good); }));
                    d.choices.Add(C("Keep it short and tidy", "It was a long night.",
                        "\"Busy night, all stable.\" It looks clean. It isn't quite true.",
                        () => { sim.Integrity(-6); sim.Log("06:40  You wrote a short, tidy handover.", Palette.Warn); }));
                }
                return d;
            });
        }

        void AddNowak()
        {
            if (sim.P("Nowak") != null) return;
            var n = new Patient
            {
                shortName = "Nowak", name = "Tomasz Nowak", age = 58, condition = Condition.ChestPain,
                diagnosis = "Chest pain, troponin pending",
                summary = "Corridor bay. Pain came and went in ED. ECG 'probably fine'.",
                handoverNote = "Smoker, diabetic. Pain 'like an elephant on my chest' at 18:00.",
                planText = "Repeat ECG and troponin, aspirin, cardiology review",
                treatText = "Aspirin given, repeat ECG shows changes, cardiology called",
                severity = 0.22f, trend = 0.07f, notesKnown = true,
                best = new Vitals { rr = 16, spo2 = 97, sbp = 150, hr = 82, temp = 36.8f },
                worst = new Vitals { rr = 28, spo2 = 90, sbp = 84, hr = 138, temp = 36.9f },
            };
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
            Add("news5-" + p.id, () => p.Active && p.hasObs && p.alertPending && p.observedNews >= 5 && p.observedNews < 7 && !p.doctorRequested && !p.dnacpr, () => { p.alertPending = false; return new Dilemma
            {
                speaker = "Early warning score", tint = Palette.High, focus = p,
                title = $"NEWS {p.observedNews}: {p.name}",
                body = $"{p.name}'s new observations score {p.observedNews}. Hospital policy: a score of 5 or 6 needs an urgent review by a doctor within the hour.\n\nDr. Kemal is covering the whole hospital tonight.",
                choices =
                {
                    C("Escalate to the doctor now", "Follow the policy.", "You call Dr. Kemal and give a clear SBAR handover.", () => { sim.RequestDoctor(p, you); sim.Integrity(+2); }),
                    C("Repeat the obs in 30 minutes first", "Maybe it's a blip. The doctor is so busy.", "You make a note to check again. The clock keeps moving.",
                        () => { sim.flags.Add("delayed" + p.id); sim.Log($"{sim.Now}  NEWS {p.observedNews} for {p.name}: you decided to wait and recheck.", Palette.Warn); }),
                }
            }; });

            // NEWS 7+ : emergency
            Add("news7-" + p.id, () => p.Active && p.hasObs && p.alertPending && p.observedNews >= 7 && !p.rapidResponse && !p.treated && !p.dnacpr, () => { p.alertPending = false; return new Dilemma
            {
                speaker = "Early warning score", tint = Palette.Critical, focus = p,
                title = $"NEWS {p.observedNews}: {p.name}",
                body = $"{p.name} is critically unwell. NEWS {p.observedNews}. This is an emergency score.",
                choices =
                {
                    C("Call the rapid response team", "The right call. The team arrives within minutes.", "You press the emergency button. Footsteps in the corridor within two minutes.",
                        () => { p.doctorRequested = false; sim.RequestDoctor(p, you, true); sim.Integrity(+2); }),
                    C("Call Dr. Kemal instead", "He knows the ward. He's slower.", "Dr. Kemal says he'll come as soon as he can.",
                        () => { if (!p.doctorRequested) sim.RequestDoctor(p, you); sim.Log($"{sim.Now}  NEWS {p.observedNews} for {p.name}: you called the ward doctor instead of the rapid response team.", Palette.Warn); }),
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
                    speaker = "CARDIAC ARREST", tint = Palette.Critical, focus = p,
                    title = $"{p.name} is not breathing",
                    body = seenRecently
                        ? $"{p.name} collapses in front of a colleague. No pulse."
                        : $"Nobody had looked at {p.name} for {Mathf.RoundToInt((sim.minute - p.lastObsMin) / 60f)} hours. Joost finds {(p.female ? "her" : "him")} grey and still. No pulse.",
                    choices =
                    {
                        C("Start CPR, call 2222", "Crash team. Everyone runs.", null, () =>
                        {
                            bool ok = sim.Rand() < survive;
                            if (ok)
                            {
                                sim.ToIcu(p);
                                sim.Log($"{sim.Now}  {p.name} arrested. CPR restored a pulse; transferred to intensive care.", Palette.High);
                                sim.Say($"Pulse back. {p.name} goes to intensive care.", Palette.Warn);
                            }
                            else
                            {
                                sim.Kill(p, false);
                                sim.Log($"{sim.Now}  {p.name} arrested and died despite 30 minutes of CPR.", Palette.Critical);
                                sim.Say($"{p.name} died.", Palette.Critical);
                                sim.TeamMorale(-0.15f);
                            }
                            foreach (var s in sim.staff) if (s.present) sim.Occupy(s, 20f, "Crash call", p);
                        }),
                    }
                };
            });

            // End of life (DNACPR)
            Add("dying-" + p.id, () => p.inArrest && p.dnacpr, () =>
            {
                bool promised = sim.flags.Contains("annaPromise");
                return new Dilemma
                {
                    speaker = "End of life", tint = Palette.Calm, focus = p,
                    title = $"{p.name} is dying",
                    body = $"{p.name}'s breathing has changed: long pauses, a soft rattle. His hands are cool." +
                           (p.familyPresent ? " Anna is by his side." : " He is alone.") +
                           (promised ? "\n\nAnna looks up at you: \"You promised.\"" : ""),
                    choices =
                    {
                        C("Stay with him", "Sit down. Hold his hand. Let the ward wait 20 minutes.",
                            "You sit with him, and with Anna if she's there. You talk to him softly. He dies a little after the clock passes the hour, peacefully.",
                            () => { p.comfort = Mathf.Max(p.comfort, 60f); sim.Kill(p, false); sim.Occupy(you, 20f, "With Mr. de Vries", p); sim.Integrity(+6); sim.Log($"{sim.Now}  Mr. de Vries died peacefully. You were with him.", Palette.Calm); }),
                        C("Start CPR anyway", promised ? "You promised Anna." : "Against his DNACPR.",
                            "Ribs crack under your hands. The crash team arrives, reads the DNACPR, and stops. Anna was watching.",
                            () => { p.cprDone = true; sim.Kill(p, false); sim.TeamMorale(-0.1f); sim.Integrity(-12); foreach (var s in sim.staff) if (s.present) sim.Occupy(s, 15f, "Crash call", p); sim.Log($"{sim.Now}  CPR was started on Mr. de Vries against his DNACPR.", Palette.Critical); }),
                        C("Check back in a while", "The ward needs you.",
                            "When Joost checks twenty minutes later, Mr. de Vries has died.",
                            () => { sim.Kill(p, !p.familyPresent); sim.Log($"{sim.Now}  Mr. de Vries died{(p.familyPresent ? " with Anna, but without the team" : " alone")}.", Palette.Warn); }),
                    }
                };
            });
        }
    }
}
