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
                body = "Priya has her coat on. \"I'm so sorry, I'm already forty minutes late for my son. It was chaos today. Can we keep handover quick?\"\n\n" +
                       (N == 1 ? "You have six patients you have never met." : $"You have {sim.patients.Count} patients, and some of them are new to you.") + " The last full set of observations was taken at 19:00.",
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
                            sim.Log(N == 1 ? "23:00  You let Priya go and read the written notes. Mr. Bakker's medication hold wasn't in them." : "23:00  You let Priya go and read the written notes.", Palette.Calm);
                        }),
                }
            });

            // ---------------------------------------------------------------- 00:20 Sam's daughter
            Add("samLeaves", () => On(1) && At(80) && sim.S("Sam") != null && sim.S("Sam").present, () =>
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
            Add("anna", () => On(1) && At(125) && Ok(sim.P("de Vries")), () =>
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
            Add("bedManager", () => On(1) && At(160) && sim.P("Nowak") == null && sim.patients.Count < WardLayout.Beds.Length, () => new Dilemma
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
            Add("medError", () => On(1) && At(210) && Ok(sim.P("Bakker")) && sim.S("Lina") != null, () =>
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
                                () => { sim.Morale(lina, +0.2f); sim.Integrity(+4); sim.flags.Add("story.linaThanked"); sim.Log("02:30  Lina asked before giving Mr. Bakker's blood thinner. Your handover meant you knew the answer.", Palette.Good); }),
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
            Add("vos", () => On(1, 4, 5) && At(250) && Ok(sim.P("Vos")) && !sim.P("Vos").fell && sim.S("Joost") != null, () =>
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
            Add("oxygen", () => On(1, 3, 5) && At(300) && Ok(ByCond(Condition.COPD)) && !ByCond(Condition.COPD).treated, () =>
            {
                var h = ByCond(Condition.COPD);
                string doc = N == 5 ? "Dr. Weiss" : "Dr. Kemal";
                bool knows = h.notesKnown;
                return new Dilemma
                {
                    speaker = N == 5 ? "Dr. Weiss, locum (phone)" : "Dr. Kemal (phone)", tint = Palette.Cyan, focus = h,
                    title = "A phone order at 04:00",
                    body = $"{doc} sounds exhausted. \"{h.name} in bed {h.bedIndex + 1}, {Campaign.His(h)} sats are low? Just put {Campaign.Him(h)} on 15 litres through a non-rebreather mask. I'm stuck in ED, I can't come.\"" +
                           (knows ? "\n\nYour handover notes say: CO2 retainer, target sats 88-92%." : $"\n\nYou don't know {h.name} well."),
                    choices =
                    {
                        C("Do what the doctor says", "He's the doctor.",
                            $"The numbers on the monitor go up to 99%. {h.name} goes quiet. Very quiet.",
                            () => { h.onHighFlow = true; h.extraTrend = 0.16f; sim.Log($"04:00  {h.name} was put on high-flow oxygen on a phone order.", Palette.Warn); }),
                        C($"Challenge: \"{(h.female ? "She" : "He")}'s a CO2 retainer\"", "Professional courage. The doctor may be annoyed.",
                            "Silence. Then: \"...You're right. Venturi 28%, target 88 to 92. I'll write it up. Thank you.\"",
                            () => { h.planPrescribed = true; h.doctorRequested = true; sim.Integrity(+8); sim.flags.Add("challengedDoctor"); sim.Log($"04:00  You challenged a dangerous oxygen order for {h.name}. The doctor agreed.", Palette.Good); }),
                        C($"Ask for the registrar to see {Campaign.Him(h)}", $"Safe, but slow. You go over {doc}'s head.",
                            $"The registrar promises to come within the hour. {doc} does not say goodbye.",
                            () => { h.doctorRequested = true; h.doctorArrivesAt = sim.minute + 55f; sim.Integrity(+3); sim.Log($"04:00  You asked for the registrar to review {h.name} instead of following the phone order.", Palette.Calm); }),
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
                    speaker = "Lina, nurse", tint = Palette.Good,
                    title = confident ? "\"Let me take Bay A\"" : "\"What do I do without Sam?\"",
                    body = confident
                        ? "Lina catches you at the station. \"With Sam off, you can't be everywhere. Let me run Bay A on my own tonight. I'll call you if I'm stuck. I promise I will.\"\n\nFour patients. She is five months qualified."
                        : "Lina is standing at the drug trolley, not moving. \"Sam always double-checks me. Who checks me tonight? What if I get something wrong?\"\n\nYou need her to work independently tonight. She doesn't feel ready.",
                    choices =
                    {
                        C("\"Bay A is yours. Check in with me every hour.\"", "Lina grows. You keep a safety net.",
                            "Her face lights up. At midnight, one o'clock and two o'clock she finds you, gives a crisp update and goes back. By three she stops sounding nervous.",
                            () => { sim.Morale(lina, +0.2f); lina.skill += 0.05f; sim.flags.Add("story.linaLed"); sim.Log("00:30  You gave Lina Bay A with hourly check-ins.", Palette.Good); }),
                        C("\"Stay close to me tonight\"", "Safe. She won't learn much.",
                            "\"Okay.\" She is relieved, and a little disappointed. She follows your lead all night.",
                            () => { sim.Morale(lina, -0.05f); sim.flags.Add("story.linaShielded"); sim.Log("00:30  You kept Lina close to you instead of giving her her own patients.", Palette.Calm); }),
                        C("\"You'll be fine. You're on your own.\"", "Sink or swim.",
                            "She nods and walks off quickly. You don't see her again for two hours. When you do, she looks exhausted, and proud.",
                            () => { sim.Morale(lina, +0.05f); lina.fatigue = Mathf.Min(1f, lina.fatigue + 0.12f); sim.flags.Add("story.linaAlone"); sim.Log("00:30  You told Lina she was on her own tonight.", Palette.Warn); }),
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
                    speaker = "Ruth, agency nurse", tint = Palette.Cyan,
                    title = "\"Where is everything?\"",
                    body = "Ruth arrives with her coat still wet. \"Hi! I've never been in this hospital. Where's the drug room? What's the code for the door? Who's the doctor tonight? Which patients are mine?\"",
                    choices =
                    {
                        C("Give her a proper 10-minute orientation", "You stop for 10 minutes. She'll work safer.",
                            "You show her the drug room, the crash trolley, the sluice and every bed. \"This is the best welcome I've had in months,\" she says.",
                            () => { sim.Occupy(you, 10f, "Showing Ruth around"); ruth.skill += 0.15f; sim.Morale(ruth, +0.15f); sim.Integrity(+2); sim.Log("01:05  You gave agency nurse Ruth a proper orientation.", Palette.Good); }),
                        C("Ask Lina to show her around", "Lina is busy - and it's good for her.",
                            "Lina takes Ruth around the ward, explaining every patient. She sounds like a charge nurse already.",
                            () => { if (lina != null && lina.present) sim.Occupy(lina, 12f, "Showing Ruth around"); ruth.skill += 0.1f; sim.flags.Add("story.linaMentor"); sim.Log("01:05  Lina showed agency nurse Ruth around the ward.", Palette.Good); }),
                        C("\"Beds 1 and 2 are yours. Ask if you need anything.\"", "No time lost. She's on her own.",
                            "Ruth spends the first hour opening every cupboard on the ward.",
                            () => { sim.Morale(ruth, -0.1f); ruth.skill = Mathf.Max(0.6f, ruth.skill - 0.05f); sim.Log("01:05  Agency nurse Ruth started without an orientation.", Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N3 01:35 Ruud Vos
            Add("ruud", () => On(3) && At(95) && Ok(sim.P("Vos")), () =>
            {
                var v = sim.P("Vos");
                return new Dilemma
                {
                    speaker = "Ruud Vos, son", tint = Palette.High, focus = v,
                    title = "\"I'm taking her home\"",
                    body = "A big man in a farmer's coat is standing at the station. \"My mother was fine at home. Now she doesn't know who I am, and there's a bruise on her arm the size of my hand. What are you doing to her at night? I'm taking her home. Tonight.\"\n\nMrs. Vos is 86, has delirium and a new hip. She cannot go home tonight.",
                    choices =
                    {
                        C("Sit down with him and explain delirium", "15 minutes. Invite him to stay with her.",
                            "You explain delirium: it is the illness, not neglect, and a familiar face helps more than any medicine. He goes very quiet. Then he pulls a chair next to her bed and starts talking about the chickens. She holds his hand.",
                            () => { sim.Occupy(you, 15f, "Talking with Ruud", v); v.comfort = Mathf.Min(100f, v.comfort + 35f); v.fallRisk = 0f; v.familyPresent = true; sim.Integrity(+6); sim.flags.Add("story.ruudHeard"); sim.Log("01:35  You explained delirium to Ruud Vos and invited him to stay with his mother.", Palette.Good); }),
                        C("Ask the doctor to speak to him", "Uses up doctor time. Ruud gets a medical answer.",
                            "Dr. Kemal comes up between ED patients and talks to Ruud for ten minutes. Ruud doesn't take her home. He doesn't look at you either.",
                            () => { sim.RequestDoctor(v, you); sim.flags.Add("story.ruudDoctor"); sim.Log("01:35  You asked the doctor to speak to Ruud Vos.", Palette.Calm); }),
                        C("\"Visiting hours are over. I'll call security.\"", "The ward stays quiet. Ruud won't forget.",
                            "Security walks him out. Through the window you see him sitting in his car for an hour. Mrs. Vos keeps calling his name.",
                            () => { v.comfort = Mathf.Max(0f, v.comfort - 20f); sim.Integrity(-6); sim.flags.Add("story.ruudSecurity"); sim.Log("01:35  You had Ruud Vos removed from the ward by security.", Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N3/N4/N6 02:20 the dying patient's family
            Add("relative", () => On(3, 4, 6) && At(140) && Ok(ByCond(Condition.Palliative)) && ByCond(Condition.Palliative).shortName != "de Vries" && !ByCond(Condition.Palliative).familyPresent, () =>
            {
                var pal = ByCond(Condition.Palliative);
                string rel = Campaign.Relative(pal), him = Campaign.Him(pal), he = Campaign.He(pal);
                string who = pal.shortName == "Bos" ? $"Els, {pal.name}'s wife" : pal.shortName == "van Dijk" ? $"Iris, {pal.name}'s granddaughter" : pal.shortName == "Meijer" ? $"Marco, {pal.name}'s son" : "A relative";
                return new Dilemma
                {
                    speaker = rel == "the family" ? "Family (phone)" : rel + " (phone)", tint = Palette.Calm, focus = pal,
                    title = "\"Should I come in?\"",
                    body = $"{who} is on the phone. \"I'm sorry to call so late. Is {he} all right? The day nurse said 'comfortable'. I've had no sleep for three nights. Should I come in, or will you call me if anything changes?\"\n\nYou have seen {him} an hour ago. {Campaign.His(pal)} breathing has started to change.",
                    choices =
                    {
                        C("\"I think you should come now.\"", "Honest. Takes 10 minutes on the phone and at the door.",
                            $"There is a long silence. \"Thank you for telling me.\" Forty minutes later {rel} is at the bedside, holding {Campaign.His(pal)} hand.",
                            () => { sim.Occupy(you, 10f, "On the phone with family", pal); pal.familyPresent = true; pal.comfort = Mathf.Min(100f, pal.comfort + 15f); sim.Integrity(+6); sim.Log($"{sim.Now}  You told {rel} honestly that it was time to come in.", Palette.Good); }),
                        C("\"Get some sleep. We'll call you.\"", "Kind. Maybe too late.",
                            $"\"Thank you. I'll keep my phone on.\" {rel} hangs up, relieved.",
                            () => { sim.flags.Add("story.relativeHome"); sim.Log($"{sim.Now}  You told {rel} to sleep and that you would call.", Palette.Calm); }),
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
                    speaker = "Duty manager (phone)", tint = Palette.High,
                    title = "ED is drowning",
                    body = "\"There are 34 people in ED and two nurses for the corridor. I need someone from your ward. Anyone. A healthcare assistant would do. I know you're full too.\"\n\nThe whole hospital is on black alert.",
                    choices =
                    {
                        C("Send Joost for the rest of the night", "ED gets help. You lose your HCA.",
                            "Joost grabs his water bottle. \"I'll text you how bad it is.\" (It is bad.)",
                            () => { if (joostHere) joost.leaveAt = sim.minute + 1f; sim.flags.Add("story.helpedED"); sim.Integrity(+3); sim.Log("02:30  You lent Joost to the emergency department for the rest of the night.", Palette.Calm); },
                            () => joostHere),
                        C("Go yourself for 30 minutes", "You help with the worst of it, then come back.",
                            "You spend half an hour in ED taking obs on trolleys in a corridor. You come back with new respect, and a ward that waited for you.",
                            () => { sim.Occupy(you, 30f, "Helping in ED"); sim.flags.Add("story.helpedED"); sim.Integrity(+2); sim.Log("02:30  You went to ED yourself for 30 minutes.", Palette.Calm); }),
                        C("\"No. My ward isn't safe either.\"", "You protect your patients. Write it down.",
                            "\"Fine. Put it in writing.\" You do. Nobody thanks you, but nobody on 4B is left alone.",
                            () => { sim.flags.Add("story.refusedED"); sim.Log("02:30  You refused to send staff to ED and reported your own staffing level.", Palette.Calm); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N5 23:10 The locum
            Add("locum", () => On(5) && At(10), () => new Dilemma
            {
                speaker = "Dr. Weiss, locum", tint = Palette.Cyan,
                title = "\"Which ones worry you?\"",
                body = "A tall man with a brand new badge. \"Hi, I'm Mark Weiss, locum. I've got 300 patients tonight and I don't know any of them. Which of yours worry you?\"\n\nA good answer now will save time all night.",
                choices =
                {
                    C("Walk round with him: SBAR on every patient", "20 minutes. His later reviews come much faster.",
                        "Bed by bed, you give him the situation, background, assessment and what you need. He writes it all down. \"That's the best handover I've had all year.\"",
                        () => { sim.Occupy(you, 20f, "Ward round with the locum"); sim.doctorQueue = 0; sim.flags.Add("story.locumBriefed"); sim.Integrity(+3); sim.Log("23:10  You walked the locum round every patient with an SBAR handover.", Palette.Good); }),
                    C("Name the two sickest", "5 minutes. A bit quicker later.",
                        "You point him to the two patients who worry you most. He nods and runs to ED.",
                        () => { sim.Occupy(you, 5f, "Talking with the locum"); sim.doctorQueue = Mathf.Max(0, sim.doctorQueue - 1); sim.Log("23:10  You told the locum about your two sickest patients.", Palette.Calm); }),
                    C("\"We'll call you if anything changes.\"", "No time lost now.",
                        "\"Right. Sure.\" He is gone before you finish the sentence.",
                        () => { sim.Log("23:10  You sent the locum away without a briefing.", Palette.Warn); }),
                }
            });

            // ---------------------------------------------------------------- N6 01:30 The inspector arrives
            Add("inspector", () => On(6) && At(90), () => new Dilemma
            {
                speaker = "Mr. de Wit, inspector", tint = Palette.Accent,
                title = "\"Show me how you work\"",
                body = "A quiet man with a clipboard and a lanyard. \"Don't mind me. I'd like to see how you know your patients are safe. Can you show me?\"\n\nSome of your observation charts are hours old.",
                choices =
                {
                    C("Show him the real ward, gaps and all", "15 minutes. Honest.",
                        "You show him the board, the old obs, the plan to catch up and the staffing gaps. He writes a lot. \"Thank you for not pretending.\"",
                        () => { sim.Occupy(you, 15f, "With the inspector"); sim.Integrity(+8); sim.flags.Add("story.inspOpen"); sim.Log("01:30  You showed the inspector the ward as it really is.", Palette.Good); }),
                    C("Ask Lina to show him around", "Lina is nervous, and ready.",
                        "Lina walks him round, a little too fast at first. Then she explains NEWS2 better than the poster on the wall.",
                        () => { var lina = sim.S("Lina"); if (lina != null && lina.present) { sim.Occupy(lina, 20f, "With the inspector"); sim.Morale(lina, +0.1f); } sim.flags.Add("story.inspLina"); sim.Integrity(+3); sim.Log("01:30  Lina showed the inspector around.", Palette.Good); },
                        () => sim.S("Lina") != null && sim.S("Lina").present),
                    C("\"Give me ten minutes first\"", "Tidy the charts before he looks.",
                        "You fill in the gaps on the charts with times that look about right. The inspector waits, and watches you write.",
                        () => { sim.Occupy(you, 10f, "Tidying the charts"); sim.Integrity(-12); sim.flags.Add("story.inspTidy"); sim.Log("01:30  You filled in the charts before letting the inspector look.", Palette.Critical); }),
                }
            });

            // ---------------------------------------------------------------- N6 05:20 Do you feel safe?
            Add("inspector2", () => On(6) && At(380), () =>
            {
                float m = 0; int k = 0;
                foreach (var s in sim.staff) if (s.present && s.role != Role.Charge) { m += s.morale; k++; }
                m = k > 0 ? m / k : 0.5f;
                string answer = m >= 0.6f ? "Joost answers before anyone else: \"Yes. We tell each other when we're stuck, and the nurse in charge listens.\""
                              : m >= 0.4f ? "Joost hesitates. \"Mostly. It's busy. Sometimes we don't get a break.\""
                              : "Nobody answers. Then Joost says quietly: \"Not really. Not tonight.\"";
                return new Dilemma
                {
                    speaker = "Mr. de Wit, inspector", tint = Palette.Accent,
                    title = "\"Do you feel safe here?\"",
                    body = "At the end of the night the inspector sits down with your team in the staff room. \"One question. Do you feel safe working on this ward?\"\n\n" + answer,
                    choices =
                    {
                        C("Let them speak, and listen", "Whatever they say.",
                            "You keep quiet. They talk about the staffing, the breaks, the good nights and the bad ones. The inspector writes it all down, and thanks them.",
                            () => { sim.Integrity(+4); sim.TeamMorale(+0.05f); sim.flags.Add("story.inspFree"); sim.Log("05:20  You let your team answer the inspector freely.", Palette.Good); }),
                        C("Answer for them", "Put the ward in a good light.",
                            "\"We're a very strong team,\" you say. Joost looks at the floor.",
                            () => { sim.Integrity(-5); sim.TeamMorale(-0.05f); sim.Log("05:20  You answered the inspector's question for your team.", Palette.Warn); }),
                    }
                };
            });

            // ---------------------------------------------------------------- N7 03:20 Power cut
            Add("powerCut", () => On(7) && At(260), () => new Dilemma
            {
                speaker = "Ward 4B", tint = Palette.Warn,
                title = "The lights go out",
                body = "Click. Darkness. Then the green emergency lights flicker on. The monitors switch to battery and the obs machine shows a black screen. Somewhere, a patient calls out.\n\nEstates say the generator will take 'about an hour'.",
                choices =
                {
                    C("Everyone does a hands-on round now", "15 minutes for the whole team. A manual pulse, breathing and colour for every patient.",
                        "Torches, fingers on wrists, counting breaths. Every patient seen in the dark. One of them is breathing faster than she should be.",
                        () =>
                        {
                            foreach (var s in sim.staff) if (s.present && s.task == null) sim.Occupy(s, 15f, "Torchlight round");
                            foreach (var p in sim.patients) if (p.Active) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            sim.Integrity(+4);
                            sim.flags.Add("story.powerRound");
                            sim.Log("03:20  Power cut: your team checked every patient by hand.", Palette.Good);
                        }),
                    C("Wait for the generator", "It's a quiet night.",
                        "You sit in the green light and wait. The generator coughs into life at 04:10.",
                        () => { sim.Log("03:20  Power cut: you waited for the generator.", Palette.Warn); }),
                    C("Check the oxygen and the dying patient first", "10 minutes. The most vulnerable first.",
                        "You check the oxygen supply and sit for a moment with the patient who is dying. The rest will have to wait.",
                        () => { sim.Occupy(you, 10f, "Checking oxygen"); var pal = ByCond(Condition.Palliative); if (Ok(pal)) pal.comfort = Mathf.Min(100f, pal.comfort + 15f); sim.Log("03:20  Power cut: you checked the oxygen supply and the dying patient.", Palette.Calm); }),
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
                        speaker = "Lina, nurse", tint = Palette.Good,
                        title = "\"Would you be my reference?\"",
                        body = "Lina finds you writing the handover. \"There's a charge nurse course starting in spring. I know it's early. But this week... I think I could do what you do. Would you be my reference?\"",
                        choices =
                        {
                            C("\"I'd be proud to.\"", "She's earned it.",
                                "She hugs you, then looks embarrassed, then hugs you again.",
                                () => { sim.Morale(lina, +0.25f); sim.flags.Add("story.linaReference"); sim.Log("06:20  You agreed to be Lina's reference for the charge nurse course.", Palette.Good); }),
                            C("\"One more year first.\"", "Honest, maybe too careful.",
                                "\"Okay. One more year.\" She smiles, but it takes a second.",
                                () => { sim.Morale(lina, -0.05f); sim.flags.Add("story.linaStays"); sim.Log("06:20  You told Lina to wait a year before the charge nurse course.", Palette.Calm); }),
                        }
                    };
                return new Dilemma
                {
                    speaker = "Lina, nurse", tint = Palette.Calm,
                    title = "\"Can I ask you something?\"",
                    body = conf <= 2
                        ? "Lina is in the pantry, coat already on. \"I don't think I'm cut out for this. Every night I go home and lie awake checking what I did. Did you ever feel like that?\""
                        : "Lina sits down next to you. \"Can I ask... how did you learn to stay calm? I want to be like that.\"",
                    choices =
                    {
                        C("Tell her about your own first year", "10 minutes. The truth.",
                            "You tell her about the night you nearly gave the wrong insulin, and the charge nurse who sat with you afterwards. She listens without saying a word. \"I didn't know it was like that for you too.\"",
                            () => { sim.Occupy(you, 10f, "Talking with Lina"); sim.Morale(lina, +0.25f); sim.flags.Add("story.linaStays"); sim.Log("06:20  You told Lina about your own first year.", Palette.Good); }),
                        C("\"It gets easier. Go home and sleep.\"", "Kind, short.",
                            "\"Yeah. Thanks.\" She goes home.",
                            () => { sim.Morale(lina, +0.05f); sim.Log("06:20  You sent Lina home with a kind word.", Palette.Calm); }),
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
                        () => { sim.Integrity(+18); sim.flags.Add("cameClean"); if (Ok(sim.P("Bakker"))) sim.RequestDoctor(sim.P("Bakker"), you); sim.Log("06:40  You reported the hidden medication error yourself.", Palette.Good); }));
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

        /// <summary>Mr. Nowak, chest pain from ED (the corridor bay). Also used by the campaign on winter nights.</summary>
        public static Patient MakeNowak()
        {
            return new Patient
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
                bool promised = sim.flags.Contains("annaPromise") && p.shortName == "de Vries";
                string rel = Campaign.Relative(p), his = Campaign.His(p), he = Campaign.He(p), him = Campaign.Him(p);
                string He = char.ToUpper(he[0]) + he.Substring(1), His = char.ToUpper(his[0]) + his.Substring(1);
                return new Dilemma
                {
                    speaker = "End of life", tint = Palette.Calm, focus = p,
                    title = $"{p.name} is dying",
                    body = $"{p.name}'s breathing has changed: long pauses, a soft rattle. {His} hands are cool." +
                           (p.familyPresent ? $" {(rel == "the family" ? "The family is" : rel + " is")} by {his} side." : $" {He} is alone.") +
                           (promised ? "\n\nAnna looks up at you: \"You promised.\"" : ""),
                    choices =
                    {
                        C($"Stay with {him}", $"Sit down. Hold {his} hand. Let the ward wait 20 minutes.",
                            $"You sit with {him}{(p.familyPresent ? (rel == "the family" ? ", and with the family" : ", and with " + rel) : "")}. You talk to {him} softly. {He} dies a little after the clock passes the hour, peacefully.",
                            () => { p.comfort = Mathf.Max(p.comfort, 60f); sim.Kill(p, false); sim.Occupy(you, 20f, "With " + p.name, p); sim.Integrity(+6); sim.Log($"{sim.Now}  {p.name} died peacefully. You were with {him}.", Palette.Calm); }),
                        C("Start CPR anyway", promised ? "You promised Anna." : $"Against {his} DNACPR.",
                            $"Ribs crack under your hands. The crash team arrives, reads the DNACPR, and stops.{(p.familyPresent ? " " + (rel == "the family" ? "The family" : rel) + " was watching." : "")}",
                            () => { p.cprDone = true; sim.Kill(p, false); sim.TeamMorale(-0.1f); sim.Integrity(-12); foreach (var s in sim.staff) if (s.present) sim.Occupy(s, 15f, "Crash call", p); sim.Log($"{sim.Now}  CPR was started on {p.name} against {his} DNACPR.", Palette.Critical); }),
                        C("Check back in a while", "The ward needs you.",
                            $"When a colleague checks twenty minutes later, {p.name} has died.",
                            () => { sim.Kill(p, !p.familyPresent); sim.Log($"{sim.Now}  {p.name} died{(p.familyPresent ? (rel == "the family" ? " with family, but" : " with " + rel + ", but") + " without the team" : " alone")}.", Palette.Warn); }),
                    }
                };
            });
        }
    }
}
