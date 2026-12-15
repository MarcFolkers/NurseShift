using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// Paced, optional ward events: relatives on the phone or at the bedside, one admission from ED and one
    /// small incident (power dip, a lost patient from another ward, a fire alarm). They are spread over a few
    /// slots per shift, each slot fires with GameDifficulty.EventChance, and every event asks Pacer.TryStart
    /// first and calls Pacer.Finish when it is resolved, so the player is never buried.
    /// Dilemmas are shown through GameBootstrap.ShowEventDilemma (reuses the DilemmaModal).
    /// </summary>
    public static class WardEvents
    {
        public const string FamilyId = "event:family", AdmissionId = "event:admission", IncidentId = "event:incident";

        public static WardEventsDriver Driver { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Driver = null; }

        public static void Install(GameBootstrap g, WardView ward, ShiftSim sim, Transform canvas)
        {
            if (g == null || ward == null || sim == null) return;
            Pacer.Reset();
            Driver = g.gameObject.AddComponent<WardEventsDriver>();
            Driver.Init(g, ward, sim, canvas);
        }

        // ---------------------------------------------------------------- small text helpers (shared with the driver)

        public static string Title(Patient p) => p == null ? "the patient" : (p.female ? "Mrs. " : "Mr. ") + p.shortName;
        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        static readonly string[] Daughters = { "Sanne", "Esther", "Marloes", "Ilse", "Petra" };
        static readonly string[] Sons = { "Jeroen", "Bas", "Mark", "Thijs", "Erik" };
        static readonly string[] Wives = { "Marijke", "Ineke", "Joke", "Ria" };
        static readonly string[] Husbands = { "Gerard", "Wim", "Hans", "Kees" };
        static readonly string[] Grandkids = { "Lotte", "Daan", "Noor", "Milan" };

        static string Pick(string[] arr, Patient p, int salt) => arr[Mathf.Abs((p != null ? p.id * 7 + p.age : 0) + salt) % arr.Length];
        public static string DaughterOf(Patient p) => Pick(Daughters, p, 1);
        public static string SonOf(Patient p) => p != null && p.shortName == "Vos" ? "Ruud" : Pick(Sons, p, 2);
        public static string PartnerOf(Patient p) => p != null && p.female ? Pick(Husbands, p, 3) : Pick(Wives, p, 4);
        public static string GrandchildOf(Patient p) => Pick(Grandkids, p, 5);
    }

    public class WardEventsDriver : MonoBehaviour
    {
        GameBootstrap g;
        WardView ward;
        ShiftSim sim;
        Transform canvas;

        class Slot { public float at; public bool rolled, consumed; }
        readonly List<Slot> slots = new List<Slot>();
        int maxEvents, maxFamily, fired, familyCount;
        bool admissionDone, incidentDone;
        readonly HashSet<string> usedScenarios = new HashSet<string>();

        // the paced event that is running now
        string activeId;
        float activeSince;
        bool holdPacer;                    // set by a choice that keeps the event open (e.g. "give me 30 minutes")
        Dilemma pendingDilemma;
        float showAt;

        // admission booked for later
        Patient admitLater;
        float admitAt = -1f;

        WanderingPatient wanderer;
        float nextTry;

        static int N => Campaign.CurrentNight <= 0 ? 1 : Campaign.CurrentNight;
        bool Day => ShiftSim.StartHour == 7;

        public void Init(GameBootstrap gb, WardView w, ShiftSim s, Transform c)
        {
            g = gb; ward = w; sim = s; canvas = c;
            var lvl = GameDifficulty.Level;
            int slotCount = lvl == Difficulty.Calm ? 4 : lvl == Difficulty.Winter ? 6 : 5;
            // balance: the night already has scripted dilemmas, two med rounds and a handover
            maxEvents = lvl == Difficulty.Calm ? 2 : lvl == Difficulty.Winter ? 4 : 3;
            maxFamily = lvl == Difficulty.Calm ? 1 : 2;
            // career nights are already full of scripted moments: one slot fewer
            if (Campaign.InCareerNight) { slotCount = Mathf.Max(3, slotCount - 1); maxEvents = Mathf.Max(2, maxEvents - 1); }

            const float first = 40f, last = 410f;
            float span = (last - first) / slotCount;
            for (int i = 0; i < slotCount; i++)
                slots.Add(new Slot { at = first + i * span + Random.Range(0f, span * 0.6f) });
        }

        // ================================================================== loop

        void Update()
        {
            if (g == null || sim == null || !g.Started || sim.ended) return;

            // scripted dilemmas count for pacing too, so an event never lands right after one
            if (sim.modalOpen && Pacer.Active == null) Pacer.NoteDilemma(sim.minute);

            // a dilemma waiting for the screen to be free
            if (pendingDilemma != null)
            {
                if (Time.unscaledTime >= showAt && !g.UiOpen && !sim.modalOpen)
                {
                    var d = pendingDilemma;
                    pendingDilemma = null;
                    g.ShowEventDilemma(d);
                }
                return;
            }

            // an admission that was given 30 minutes to get ready
            if (admitLater != null && sim.minute >= admitAt && !sim.modalOpen)
            {
                var p = admitLater;
                admitLater = null;
                if (sim.patients.Count < WardLayout.Beds.Length)
                {
                    Admit(p, true);
                    sim.Say($"The porter wheels {p.name} in. The bed is ready, the notes are read.", Palette.Good);
                    sim.Log($"{sim.Now}  {p.name} arrived from ED to a bed that was ready for {Campaign.Him(p)}.", Palette.Good);
                }
                End(WardEvents.AdmissionId);
            }

            // safety: never keep the pacer locked by an event that got lost
            if (activeId != null)
            {
                if (Pacer.Active != activeId) activeId = null;
                else if (sim.minute - activeSince > 150f && admitLater == null && wanderer == null) End(activeId);
                return;
            }

            if (fired >= maxEvents) return;
            foreach (var s in slots)
            {
                if (s.consumed || sim.minute < s.at) continue;
                if (!s.rolled)
                {
                    s.rolled = true;
                    if (Random.value > GameDifficulty.EventChance) { s.consumed = true; continue; }
                }
                if (sim.minute - s.at > 60f) { s.consumed = true; continue; }   // the moment passed
                if (g.UiOpen) return;
                if (sim.Charge.task != null && sim.minute - s.at < 15f) return;  // let her finish what she's doing first
                if (Time.unscaledTime < nextTry) return;
                nextTry = Time.unscaledTime + 2f;
                TryFire(s);
                return;
            }
        }

        void TryFire(Slot s)
        {
            // what could happen now?
            var options = new List<(string id, float w, System.Action start)>();
            var family = PickFamily();
            if (family != null && familyCount < maxFamily) options.Add((WardEvents.FamilyId, 3f, new System.Action(() => StartFamily(family))));
            if (AdmissionPossible()) options.Add((WardEvents.AdmissionId, 1.5f, new System.Action(StartAdmission)));
            var incident = PickIncident();
            if (incident != null) options.Add((WardEvents.IncidentId, 1.5f, incident));
            if (options.Count == 0) { s.consumed = true; return; }

            float total = options.Sum(o => o.w), r = Random.value * total;
            var pick = options[options.Count - 1];
            foreach (var o in options) { if (r < o.w) { pick = o; break; } r -= o.w; }

            if (!Pacer.TryStart(sim, pick.id)) return;   // ward busy or too soon: try again later in this slot
            s.consumed = true;
            fired++;
            activeId = pick.id;
            activeSince = sim.minute;
            pick.start();
        }

        void End(string id)
        {
            Pacer.Finish(id);
            if (activeId == id) activeId = null;
        }

        void Show(Dilemma d, string pacerId, float delay)
        {
            d.id = pacerId;
            foreach (var c in d.choices)
            {
                var inner = c.apply;
                c.apply = () =>
                {
                    holdPacer = false;
                    inner?.Invoke();
                    if (!holdPacer) End(pacerId);
                    holdPacer = false;
                };
            }
            pendingDilemma = d;
            showAt = Time.unscaledTime + delay;
        }

        static Choice C(string label, string hint, string outcome, System.Action apply, System.Func<bool> available = null)
            => new Choice { label = label, hint = hint, outcome = outcome, apply = apply, available = available };

        // ================================================================== helpers

        static bool Calm(Patient p) => p != null && p.Active && !p.inArrest && !p.rapidResponse && p.severity < 0.75f;

        Patient Any(System.Func<Patient, bool> pred)
        {
            var list = sim.patients.Where(p => Calm(p) && pred(p)).ToList();
            return list.Count == 0 ? null : list[Random.Range(0, list.Count)];
        }

        Staff FreeHelper() => sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.HCA || s.role == Role.Float))
                              ?? sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available);

        static void Comfort(Patient p, float d) { if (p != null) p.comfort = Mathf.Clamp(p.comfort + d, 0f, 100f); }

        string doorLine;   // set by a family builder for a bedside / ward-door visit (null = phone call)

        void Phone() { doorLine = null; }
        void AtDoor(string line) { doorLine = line; }

        void Announce()
        {
            sim.Play("ping");
            sim.Say(doorLine ?? "The ward phone is ringing at the station.", Palette.Accent);
        }

        // ================================================================== 1. family contact

        System.Action PickFamily()
        {
            var builders = new List<(string id, System.Func<Dilemma> make)>
            {
                ("confused", new System.Func<Dilemma>(FamConfused)), ("confidential", new System.Func<Dilemma>(FamConfidential)),
                ("stay", new System.Func<Dilemma>(FamStay)), ("smoke", new System.Func<Dilemma>(FamSmoke)),
                ("abroad", new System.Func<Dilemma>(FamAbroad)), ("chestPain", new System.Func<Dilemma>(FamChestPain)),
            };
            var open = builders.Where(b => !usedScenarios.Contains(b.id)).OrderBy(_ => Random.value).ToList();
            foreach (var b in open)
            {
                var d = b.make();   // null = no suitable patient right now
                if (d == null) continue;
                var id = b.id;
                var line = doorLine;
                return () => { usedScenarios.Add(id); familyCount++; doorLine = line; Announce(); Show(d, WardEvents.FamilyId, 1.4f); };
            }
            return null;
        }

        void StartFamily(System.Action start) => start();

        // a son or daughter worried about a confused parent
        Dilemma FamConfused()
        {
            if (N == 3) return null;   // night 3 has Ruud's own scripted visit
            var p = Any(x => x.condition == Condition.HipDelirium) ?? Any(x => x.age >= 78 && x.condition != Condition.Palliative);
            if (p == null) return null;
            bool son = p.shortName == "Vos" || Random.value < 0.4f;
            string rel = son ? WardEvents.SonOf(p) : WardEvents.DaughterOf(p);
            string kin = son ? "son" : "daughter";
            string mum = p.female ? "Mum" : "Dad", he = Campaign.He(p), him = Campaign.Him(p), his = Campaign.His(p);
            var helper = FreeHelper();
            Phone();
            return new Dilemma
            {
                speaker = $"{rel}, {WardEvents.Title(p)}'s {kin} (phone)", tint = Palette.Calm, focus = p,
                title = $"\"{mum} isn't {(p.female ? "herself" : "himself")}\"",
                body = $"\"I'm sorry to ring so late. {mum} called me earlier saying there were strangers in {his} room and nobody would let {him} go home. {WardEvents.Cap(he)}'s never like this. Is something wrong? Should I come in?\"\n\n{p.name}: {p.diagnosis}.",
                choices =
                {
                    C("Explain delirium and what helps", "8 minutes on the phone. Honest and kind.",
                        $"You explain that sudden confusion after surgery or an infection is common, that it usually settles, and that familiar things help: glasses, hearing aids, photos, a known voice. {rel} sounds calmer. \"I'll bring the photo albums tomorrow.\"",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 8f, "On the phone with " + rel);
                            Comfort(p, 10f); p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.05f);
                            sim.Integrity(3f);
                            sim.Log($"{sim.Now}  {rel} phoned about {WardEvents.Title(p)}. You explained delirium and what helps.", Palette.Good);
                        }),
                    C($"Let {rel} talk to {him}", helper != null ? $"{helper.name} takes the cordless phone to the bedside (6 min)" : "Nobody is free to take the phone over",
                        $"{helper?.name ?? "Your colleague"} holds the phone to {WardEvents.Title(p)}'s ear. A familiar voice in the dark: {he} stops picking at the sheets and settles.",
                        () =>
                        {
                            var h = FreeHelper();
                            if (h != null) sim.Occupy(h, 6f, "Phone at the bedside - " + p.shortName, p);
                            Comfort(p, 20f); p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.1f);
                            sim.Integrity(2f);
                            sim.Log($"{sim.Now}  {rel} spoke to {WardEvents.Title(p)} on the phone. {WardEvents.Cap(he)} settled.", Palette.Good);
                        }, () => FreeHelper() != null),
                    C($"Reassure {rel} briefly", "1 minute. The ward needs you.",
                        $"\"{WardEvents.Cap(he)}'s safe and we're keeping an eye on {him}. Ring in the morning.\" {rel} thanks you, not quite convinced.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 1f, "On the phone");
                            sim.Log($"{sim.Now}  {rel} phoned about {WardEvents.Title(p)}. You kept it short.", Palette.Calm);
                        }),
                }
            };
        }

        // an unknown caller asks for details and the resuscitation decision
        Dilemma FamConfidential()
        {
            var p = Any(x => !x.dnacpr && x.condition != Condition.Palliative && x.age >= 55);
            if (p == null) return null;
            bool son = Random.value < 0.6f;
            string rel = son ? WardEvents.SonOf(p) : WardEvents.DaughterOf(p);
            string parent = p.female ? "mother" : "father", he = Campaign.He(p), his = Campaign.His(p), him = Campaign.Him(p);
            Phone();
            return new Dilemma
            {
                speaker = "Caller (phone)", tint = Palette.Warn, focus = p,
                title = "\"I just need to know\"",
                body = $"A {(son ? "man" : "woman")} says {(son ? "he" : "she")} is {rel}, {p.name}'s {(son ? "son" : "daughter")}. {(son ? "He" : "She")} wants to know {his} test results and asks: \"Is {parent} for resuscitation? I need to know before I drive up.\"\n\nYou don't recognise the voice. There is no password in the notes.",
                choices =
                {
                    C("Check who is calling first", "Call back on the number in the notes. Share only what the patient agreed to (6 min).",
                        $"The number matches. You give a general update and suggest that resuscitation is something to talk about with the doctors, together with {his} {parent} and in person. \"That makes sense. Thank you for being careful.\"",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 6f, "Calling back " + rel);
                            sim.Integrity(5f);
                            sim.Log($"{sim.Now}  You checked a caller's identity before sharing anything about {WardEvents.Title(p)}.", Palette.Good);
                        }),
                    C($"Ask {WardEvents.Title(p)} first", $"If {he} is awake: let the patient decide (5 min).",
                        $"{WardEvents.Title(p)} is awake. \"That's my {(son ? "boy" : "girl")}. Tell {(son ? "him" : "her")} what you like.\" With {his} consent you give a short, honest update, and a resuscitation chat is booked for the morning.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, "Asking " + p.shortName + " for consent", p);
                            Comfort(p, 8f);
                            sim.Integrity(4f);
                            sim.Log($"{sim.Now}  You asked {WardEvents.Title(p)} before sharing anything with a caller.", Palette.Good);
                        }, () => p.Active && p.severity < 0.6f),
                    C("Answer the questions", "The caller sounds genuinely worried.",
                        $"{rel} thanks you and hangs up. Only afterwards do you realise you never checked who it was. Probably family. Probably.",
                        () =>
                        {
                            sim.Integrity(-6f);
                            sim.Log($"{sim.Now}  You gave {WardEvents.Title(p)}'s confidential details to an unverified caller.", Palette.Warn);
                        }),
                }
            };
        }

        // a partner wants to stay the night with a dying patient
        Dilemma FamStay()
        {
            if (N == 3 || N == 4 || N == 6) return null;   // the scripted "relative" moment covers these nights
            var p = sim.patients.FirstOrDefault(x => x.Active && !x.inArrest && x.condition == Condition.Palliative && !x.familyPresent && x.shortName != "de Vries");
            if (p == null) return null;
            string rel = Campaign.Relative(p), kin;
            switch (rel)
            {
                case "Els": kin = "wife"; break;
                case "Iris": kin = "granddaughter"; break;
                case "Marco": kin = "son"; break;
                case "Anna": kin = "daughter"; break;
                default: rel = WardEvents.PartnerOf(p); kin = p.female ? "husband" : "wife"; break;
            }
            string he = Campaign.He(p), him = Campaign.Him(p), his = Campaign.His(p);
            var helper = FreeHelper();
            AtDoor($"{rel} is at the ward door with an overnight bag.");
            return new Dilemma
            {
                speaker = $"{rel}, {p.name}'s {kin}", tint = Palette.Calm, focus = p,
                title = "\"Can I stay with him?\"".Replace("him", him),
                body = $"{rel} holds a small bag and a thermos. \"I know visitors are meant to go home at night. But the doctor said it could be soon. I don't want {him} to be on {his} own. Please, can I stay?\"\n\n{p.name}: {p.diagnosis}. DNACPR in place.",
                choices =
                {
                    C("Of course. Settle them in yourself", "10 minutes: a recliner, a blanket, tea, and what to expect tonight.",
                        $"You bring the recliner, a blanket and tea, and explain gently how breathing can change near the end, and that {he} can still hear {rel}. {rel} takes {his} hand. \"Thank you. I didn't know I was allowed.\"",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 10f, "Settling " + rel + " in", p);
                            p.familyPresent = true; Comfort(p, 20f);
                            sim.Integrity(5f);
                            sim.Log($"{sim.Now}  {rel} stayed with {p.name}. You settled them in and explained what to expect.", Palette.Good);
                        }),
                    C($"Yes, and ask {helper?.name ?? "a colleague"} to help", helper != null ? $"{helper.name} sets up a chair and makes tea (10 min)" : "Nobody is free right now",
                        $"{helper?.name ?? "Your colleague"} finds a recliner and a spare blanket and makes the tea just how {rel} likes it.",
                        () =>
                        {
                            var h = FreeHelper();
                            if (h != null) sim.Occupy(h, 10f, "Making " + rel + " comfortable", p);
                            p.familyPresent = true; Comfort(p, 15f);
                            sim.Integrity(3f);
                            sim.Log($"{sim.Now}  {rel} stayed with {p.name}. {h?.name ?? "A colleague"} made them comfortable.", Palette.Good);
                        }, () => FreeHelper() != null),
                    C("Send them home to rest, promise to call", "Visiting rules. The drive back may take too long.",
                        $"{rel} nods, kisses {his} forehead and leaves the thermos on the locker. \"You'll ring me? Straight away?\"",
                        () =>
                        {
                            sim.Integrity(-4f);
                            sim.Log($"{sim.Now}  You sent {rel} home from {p.name}'s bedside and promised to call.", Palette.Warn);
                        }),
                }
            };
        }

        // a relative brings cigarettes for a COPD patient
        Dilemma FamSmoke()
        {
            var p = Any(x => x.condition == Condition.COPD);
            if (p == null) return null;
            string rel = WardEvents.SonOf(p), parent = p.female ? "Mum" : "Dad", he = Campaign.He(p), him = Campaign.Him(p), his = Campaign.His(p);
            AtDoor($"{rel} is at the ward door, still in his work jacket.");
            return new Dilemma
            {
                speaker = $"{rel}, {WardEvents.Title(p)}'s son", tint = Palette.Warn, focus = p,
                title = "\"Just one, outside\"",
                body = $"{rel} has come straight from a late shift. He holds up a packet of cigarettes. \"{parent} texted me, {he}'s climbing the walls. Can I take {him} downstairs for five minutes? It's the only thing that calms {him} down.\"\n\n{p.name} is on oxygen. {p.diagnosis}.",
                choices =
                {
                    C("Explain the oxygen risk, offer nicotine patches", "6 minutes. Ask the doctor for nicotine replacement.",
                        $"You explain that oxygen and cigarettes are a fire risk and that cold night air could tip {his} breathing over. A nicotine patch is prescribed. {rel} stays a while and they watch the late football together, quietly.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 6f, "Talking with " + rel, p);
                            Comfort(p, 12f);
                            sim.Integrity(3f);
                            sim.Log($"{sim.Now}  {rel} brought {WardEvents.Title(p)} cigarettes. You explained the oxygen risk and arranged nicotine patches.", Palette.Good);
                        }),
                    C("Let them go outside for ten minutes", "Off oxygen, in the cold, at night.",
                        $"They come back twenty minutes later. {WardEvents.Title(p)} is happier, and noticeably more breathless.",
                        () =>
                        {
                            p.severity = Mathf.Min(0.95f, p.severity + 0.06f);
                            Comfort(p, 10f);
                            sim.Integrity(-3f);
                            sim.Changed(p);
                            sim.Log($"{sim.Now}  You let {WardEvents.Title(p)} go outside to smoke, off oxygen.", Palette.Warn);
                        }),
                    C("Say no, kindly but firmly", "2 minutes. No smoking, no night visit.",
                        $"{rel} sighs and pockets the packet. \"Fair enough. Tell {parent} I came.\" {WardEvents.Title(p)} sulks for an hour.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 2f, "Talking with " + rel);
                            Comfort(p, -8f);
                            sim.Log($"{sim.Now}  You turned away {rel}'s cigarettes for {WardEvents.Title(p)}.", Palette.Calm);
                        }),
                }
            };
        }

        // a grandchild calls from abroad
        Dilemma FamAbroad()
        {
            var p = Any(x => x.age >= 65 && x.condition != Condition.Palliative && x.severity < 0.6f);
            if (p == null) return null;
            string rel = WardEvents.GrandchildOf(p), he = Campaign.He(p), him = Campaign.Him(p), his = Campaign.His(p);
            string where = Random.value < 0.5f ? "Canada" : "Australia";
            Phone();
            return new Dilemma
            {
                speaker = $"{rel}, {WardEvents.Title(p)}'s grandchild (phone)", tint = Palette.Calm, focus = p,
                title = $"A call from {where}",
                body = $"The line crackles. \"Hi, sorry, I'm calling from {where}, I never get the time difference right. I only just heard {(p.female ? "Grandma" : "Grandpa")} is in hospital. Is {he} OK? Could I say hello, just for a minute?\"\n\n{p.name}: {p.diagnosis}.",
                choices =
                {
                    C("Bring the phone to the bedside", $"5 minutes, if {he} is awake.",
                        $"{WardEvents.Title(p)} is awake. You hear {him} laugh for the first time {(Day ? "today" : "tonight")}. Afterwards {he} holds your hand for a second. \"That was the best medicine.\"",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, "Phone at the bedside - " + p.shortName, p);
                            Comfort(p, 15f);
                            sim.Integrity(2f);
                            sim.Log($"{sim.Now}  {WardEvents.Title(p)} spoke to {his} grandchild abroad. You took the phone to the bed.", Palette.Good);
                        }),
                    C("Take a message for the morning", "1 minute. You write it on the handover sheet.",
                        $"You write it down word for word. The day team reads it to {WardEvents.Title(p)} with breakfast, and {he} keeps the note on the locker.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 1f, "Taking a message");
                            Comfort(p, 5f);
                            sim.Log($"{sim.Now}  You took a message for {WardEvents.Title(p)} from {his} grandchild abroad.", Palette.Calm);
                        }),
                }
            };
        }

        // the partner of a chest pain patient wants to know what is going on
        Dilemma FamChestPain()
        {
            var p = Any(x => x.condition == Condition.ChestPain || x.condition == Condition.HeartFailure);
            if (p == null) return null;
            string rel = WardEvents.PartnerOf(p), kin = p.female ? "husband" : "wife", he = Campaign.He(p), him = Campaign.Him(p), his = Campaign.His(p);
            bool chest = p.condition == Condition.ChestPain;
            Phone();
            return new Dilemma
            {
                speaker = $"{rel}, {WardEvents.Title(p)}'s {kin} (phone)", tint = Palette.Calm, focus = p,
                title = chest ? "\"Is it a heart attack?\"" : "\"Is it the heart again?\"",
                body = $"\"Nobody tells me anything. They sent me home from ED and said someone would phone. {(chest ? $"Is {he} having a heart attack?" : $"Is {his} heart giving up?")} I can't sleep. I keep looking at my phone.\"\n\n{p.name}: {p.diagnosis}.",
                choices =
                {
                    C($"Tell {(p.female ? "him" : "her")} honestly what you know",
                        "5 minutes: what is known, what is pending, who is watching.",
                        chest
                            ? $"You explain that the blood test that shows heart damage is still pending, that {he} is being watched closely and that a doctor will review the results. \"So you don't know yet. But someone's watching. OK. OK.\""
                            : $"You explain that {his} heart is struggling to keep up, what the treatment is for, and that you are watching {his} breathing and weight closely. \"Thank you. That's the first time someone explained it.\"",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, "On the phone with " + rel);
                            Comfort(p, 6f);
                            sim.Integrity(4f);
                            sim.Log($"{sim.Now}  {rel} phoned about {WardEvents.Title(p)}. You gave an honest update.", Palette.Good);
                        }),
                    C($"Let {rel} talk to {him}", "Take the phone to the bed (4 min).",
                        $"{WardEvents.Title(p)} takes the phone. \"I'm fine, love. Go to sleep.\" {WardEvents.Cap(he)} isn't entirely fine, but both of them sound calmer.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 4f, "Phone at the bedside - " + p.shortName, p);
                            Comfort(p, 15f);
                            sim.Integrity(2f);
                            sim.Log($"{sim.Now}  {rel} spoke to {WardEvents.Title(p)} on the ward phone.", Palette.Good);
                        }, () => p.Active && p.severity < 0.65f),
                    C("Say it's probably nothing", "Everyone will sleep better. Is it true?",
                        $"\"Oh, thank God.\" {rel} hangs up relieved. You look at {WardEvents.Title(p)}'s chart and hope you were right.",
                        () =>
                        {
                            sim.Integrity(-4f);
                            sim.Log($"{sim.Now}  You told {rel} that {WardEvents.Title(p)}'s condition was 'probably nothing'.", Palette.Warn);
                        }),
                }
            };
        }

        // ================================================================== 2. admission from ED

        bool AdmissionPossible()
        {
            if (admissionDone) return false;
            int n = Campaign.CurrentNight;
            if (n == 2 || n == 3 || n == 4 || n == 7) return false;           // these nights script their own admissions
            if (sim.patients.Count >= WardLayout.Beds.Length) return false;   // no empty bed
            if (N == 1 && !sim.flags.Contains("refusedNowak")) return false;  // the scripted bed manager call owns the corridor bay first
            return true;
        }

        Patient MakeAdmission()
        {
            var templates = new List<Patient>
            {
                new Patient
                {
                    shortName = "Jansen", name = "Wilma Jansen", age = 78, female = true, condition = Condition.Sepsis,
                    diagnosis = "Chest infection (pneumonia)",
                    summary = "Sent in by her GP: cough, fever and 'off her legs' for two days.",
                    handoverNote = "First dose of IV antibiotics given in ED. Her husband is frail and at home alone.",
                    planText = "IV antibiotics, fluids, oxygen to target 94-98%",
                    treatText = "Antibiotics continued, fluids running, sitting upright",
                    severity = 0.22f, trend = 0.045f, notesKnown = true,
                    best = new Vitals { rr = 18, spo2 = 95, sbp = 126, hr = 92, temp = 38.1f },
                    worst = new Vitals { rr = 30, spo2 = 88, sbp = 84, hr = 128, temp = 39.4f },
                },
                new Patient
                {
                    shortName = "de Boer", name = "Rob de Boer", age = 69, condition = Condition.HeartFailure,
                    diagnosis = "Heart failure, new swelling",
                    summary = "Breathless for a week, ankles 'like balloons'.",
                    handoverNote = "IV furosemide given in ED. Needs fluid balance and a weight in the morning.",
                    planText = "IV furosemide, fluid balance, daily weight",
                    treatText = "Second furosemide dose given, catheter in, sat upright",
                    severity = 0.20f, trend = 0.04f, notesKnown = true,
                    best = new Vitals { rr = 19, spo2 = 94, sbp = 138, hr = 92, temp = 36.8f },
                    worst = new Vitals { rr = 31, spo2 = 86, sbp = 98, hr = 128, temp = 36.9f },
                },
                new Patient
                {
                    shortName = "Kaya", name = "Emre Kaya", age = 61, condition = Condition.GIBleed,
                    diagnosis = "Vomited blood once, now stable",
                    summary = "One episode of fresh blood at home. Stable in ED for four hours.",
                    handoverNote = "Haemoglobin 108. Nil by mouth for a camera test in the morning.",
                    planText = "Blood cross-match, IV fluids, urgent endoscopy",
                    treatText = "IV fluids running, blood cross-matched, endoscopy booked",
                    severity = 0.18f, trend = 0.035f, notesKnown = true,
                    best = new Vitals { rr = 16, spo2 = 97, sbp = 128, hr = 88, temp = 36.7f },
                    worst = new Vitals { rr = 26, spo2 = 93, sbp = 82, hr = 134, temp = 36.2f },
                },
            };
            var free = templates.Where(t => sim.P(t.shortName) == null).ToList();
            return free.Count == 0 ? null : free[Random.Range(0, free.Count)];
        }

        bool WardStretched()
        {
            int nurses = sim.staff.Count(s => s.present && s != sim.Charge);
            if (nurses < 3) return true;
            foreach (var p in sim.patients)
            {
                if (!p.Active) continue;
                if (p.hasObs && p.observedNews >= 5 && !p.treated) return true;
                if (p.rapidResponse && !p.treated) return true;
            }
            return false;
        }

        void StartAdmission()
        {
            admissionDone = true;
            var p = MakeAdmission();
            if (p == null) { End(WardEvents.AdmissionId); return; }
            string he = Campaign.He(p), him = Campaign.Him(p);
            int nurses = sim.staff.Count(s => s.present && s != sim.Charge);
            Phone();
            Announce();
            var d = new Dilemma
            {
                speaker = "Yvonne, site manager (phone)", tint = Palette.High,
                title = "A bed for ED",
                body = (N == 1 ? "\"Mr. Nowak got a cardiology bed in the end. But I'm calling about someone else.\" " : "") +
                       $"\"ED is full again. {p.name}, {p.age}, {p.diagnosis.ToLower()}. Stable, NEWS 2, been on a trolley for nine hours. You have an empty bed in the corridor bay. Can you take {him}?\"\n\nYou have {sim.patients.Count(x => x.Active)} patients and {nurses} colleague{(nurses == 1 ? "" : "s")} on.",
                choices =
                {
                    C("Accept now", "A new patient straight away. 10 minutes to admit them yourself.",
                        $"{p.name} arrives ten minutes later, pale and apologetic. \"Sorry to be a bother at this hour.\" You check {him} over and read the ED notes.",
                        () =>
                        {
                            Admit(p, false);
                            sim.Occupy(sim.Charge, 10f, "Admitting " + p.shortName, p);
                            sim.TeamMorale(-0.03f);
                            sim.Integrity(2f);
                            sim.Log($"{sim.Now}  You accepted {p.name} from ED straight away.", Palette.Calm);
                        }),
                    C("Accept, but ask for 30 minutes", "Make up the bed, read the notes, plan who looks after them.",
                        $"\"Thirty minutes. Not thirty-one.\" You make up the bed, read the ED notes and decide who will look after {him}.",
                        () =>
                        {
                            holdPacer = true;   // the event stays open until the patient arrives
                            admitLater = p;
                            admitAt = sim.minute + 30f;
                            sim.Occupy(sim.Charge, 5f, "Preparing the corridor bay");
                            sim.Integrity(3f);
                            sim.Log($"{sim.Now}  You agreed to take {p.name} from ED in 30 minutes, once the bed was ready.", Palette.Good);
                        }),
                    C("Escalate: the ward is not safe", WardStretched() ? "Honest: you really are stretched right now." : "Is it true? The ward is fairly settled.",
                        WardStretched()
                            ? $"You explain who is sick and how many of you there are. Yvonne listens. \"OK. I'll find {him} a bed on 6B. Thanks for telling me straight.\""
                            : $"Yvonne goes quiet. \"Your board looks calm from here.\" {p.name} spends the rest of the night on a trolley in ED.",
                        () =>
                        {
                            if (WardStretched())
                            {
                                sim.Integrity(2f);
                                sim.Log($"{sim.Now}  You told the site manager the ward was unsafe for another patient. She agreed.", Palette.Good);
                            }
                            else
                            {
                                sim.Integrity(-3f);
                                sim.Log($"{sim.Now}  You refused {p.name} from ED on a settled ward. {WardEvents.Cap(he)} stayed on a trolley.", Palette.Warn);
                            }
                        }),
                }
            };
            Show(d, WardEvents.AdmissionId, 1.4f);
        }

        void Admit(Patient p, bool prepared)
        {
            if (p == null || sim.patients.Count >= WardLayout.Beds.Length) return;
            sim.AddPatient(p);
            p.nextBellAt = sim.minute + 40f;
            p.handoverNote = (Day ? "From ED today. " : "From ED tonight. ") + p.handoverNote;
            if (prepared) p.comfort = Mathf.Min(100f, p.comfort + 10f);
            sim.RecordObs(p, sim.minute);
            sim.flags.Add("eventAdmission");
            sim.Changed(p);
        }

        // ================================================================== 3. incidents

        System.Action PickIncident()
        {
            if (incidentDone) return null;
            var list = new List<System.Action> { new System.Action(StartFireAlarm), new System.Action(StartWanderer) };
            if (N != 7) list.Add(StartPowerDip);   // night 7 has its own power cut
            return () =>
            {
                incidentDone = true;
                list[Random.Range(0, list.Count)]();
            };
        }

        // ---- (a) power dip
        void StartPowerDip()
        {
            sim.Play("alert");
            sim.Say("The lights flicker and dim. Somewhere a monitor beeps as it switches to battery.", Palette.Accent);
            StartCoroutine(Flicker());
            var pal = sim.patients.FirstOrDefault(x => x.Active && x.condition == Condition.Palliative);
            var tele = sim.patients.Where(x => x.Active && x.onTelemetry).ToList();
            var nurse = sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency));
            var d = new Dilemma
            {
                speaker = "Ward 4B", tint = Palette.Warn,
                title = "The power dipped",
                body = "Three seconds of flicker, then the lights steady. Estates say a generator test went wrong and \"everything should be fine\".\n\n" +
                       (tele.Count > 0 ? $"{tele.Count} patient{(tele.Count == 1 ? " is" : "s are")} on telemetry. " : "") +
                       (pal != null ? "A syringe driver is running in " + WardEvents.Title(pal) + "'s room. " : "") +
                       "Equipment does not always come back on by itself.",
                choices =
                {
                    C("Check the monitors and pumps yourself", "5 minutes: telemetry, pumps, oxygen, the obs machine.",
                        "The central monitor rebooted on its own. One pump had paused and was beeping softly; you restart it. Everything is running again.",
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, "Checking equipment");
                            foreach (var p in tele) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            if (pal != null) Comfort(pal, 5f);
                            sim.Integrity(2f);
                            sim.Log($"{sim.Now}  Power dip: you checked the monitors, pumps and oxygen yourself.", Palette.Good);
                        }),
                    C($"Ask {nurse?.name ?? "a nurse"} to check", nurse != null ? $"{nurse.name} goes round the equipment (6 min)" : "No nurse is free right now",
                        $"{nurse?.name ?? "Your colleague"} goes round every pump and monitor and reports back: one paused pump, restarted. All good.",
                        () =>
                        {
                            var n = sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency));
                            if (n != null) sim.Occupy(n, 6f, "Checking equipment");
                            foreach (var p in tele) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            sim.Integrity(1f);
                            sim.Log($"{sim.Now}  Power dip: {n?.name ?? "a colleague"} checked the equipment.", Palette.Good);
                        }, () => sim.staff.Any(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency))),
                    C("It was only a second. Carry on", "Estates said everything is fine.",
                        pal != null
                            ? $"Forty minutes later {WardEvents.Title(pal)} is restless. The syringe driver had stopped in the dip and nobody noticed."
                            : "Nothing seems to have gone wrong. This time.",
                        () =>
                        {
                            if (pal != null) { Comfort(pal, -15f); sim.Changed(pal); }
                            sim.Integrity(-1f);
                            sim.Log(pal != null ? $"{sim.Now}  Power dip: nobody checked the equipment. {WardEvents.Title(pal)}'s syringe driver had stopped." : $"{sim.Now}  Power dip: nobody checked the equipment.", Palette.Warn);
                        }),
                }
            };
            Show(d, WardEvents.IncidentId, 3.2f);
        }

        IEnumerator Flicker()
        {
            var lights = new List<(Light l, float i)>();
            if (ward != null && ward.root != null)
                foreach (var l in ward.root.GetComponentsInChildren<Light>())
                    if (l != null && l.enabled && (ward.builder == null || l != ward.builder.moon)) lights.Add((l, l.intensity));
            float t = 0f;
            while (t < 2.8f)
            {
                float f = t < 2.2f ? Random.Range(0.08f, 0.55f) : 0.6f;
                foreach (var e in lights) if (e.l) e.l.intensity = e.i * f;
                float step = Random.Range(0.06f, 0.2f);
                yield return new WaitForSecondsRealtime(step);
                t += step;
            }
            foreach (var e in lights) if (e.l && e.l.enabled) e.l.intensity = e.i;
        }

        // ---- (c) fire alarm
        void StartFireAlarm()
        {
            sim.Play("alarm");
            sim.Say("The fire alarm sounds: an intermittent tone.", Palette.High);
            var you = sim.Charge;
            var d = new Dilemma
            {
                speaker = "Fire alarm", tint = Palette.High,
                title = "Intermittent alarm",
                body = "The fire panel by the station shows a pulsing tone: the alarm is in the zone next to yours, not on 4B. The fire plan says: close the doors, get ready to move patients sideways, wait for instructions.\n\nA continuous tone would mean evacuate. Your patients are starting to wake up.",
                choices =
                {
                    C("Follow the fire plan", "6 minutes: close the fire doors, brief the team, reassure the patients.",
                        "Doors closed, team briefed, the bays told calmly what is happening. Eight minutes later: \"Stand down. Burnt toast on 5A.\" Your team knows exactly what they would have done.",
                        () =>
                        {
                            sim.Occupy(you, 6f, "Fire alarm: closing doors");
                            foreach (var s in sim.staff) if (s != you && s.Available) sim.Occupy(s, 3f, "Fire alarm briefing");
                            foreach (var p in sim.patients) if (p.Active) Comfort(p, 3f);
                            sim.Integrity(3f);
                            sim.Log($"{sim.Now}  Fire alarm (adjacent zone): you followed the fire plan. False alarm.", Palette.Good);
                        }),
                    C("Phone switchboard first", "3 minutes: find out what is going on before acting.",
                        "\"Smoke detector on 5A, the fire team is on its way up.\" Five minutes later: burnt toast. You stand down.",
                        () =>
                        {
                            sim.Occupy(you, 3f, "Phoning switchboard");
                            sim.Integrity(1f);
                            sim.Log($"{sim.Now}  Fire alarm (adjacent zone): you phoned switchboard. False alarm.", Palette.Calm);
                        }),
                    C("Ignore it. It's always a false alarm", "No time lost.",
                        "It was a false alarm. This time. A patient in Bay A asks you, wide-eyed, whether you heard the bell.",
                        () =>
                        {
                            foreach (var p in sim.patients) if (p.Active) Comfort(p, -3f);
                            sim.Integrity(-3f);
                            sim.Log($"{sim.Now}  Fire alarm (adjacent zone): you ignored it. It was a false alarm.", Palette.Warn);
                        }),
                }
            };
            Show(d, WardEvents.IncidentId, 1.2f);
        }

        // ---- (b) a lost patient from another ward
        void StartWanderer()
        {
            var go = new GameObject("Wandering patient (Mr. Dekker)");
            go.transform.SetParent(ward.root, false);
            wanderer = go.AddComponent<WanderingPatient>();
            wanderer.Init(this, sim);
            sim.Say("An elderly man in a hospital gown is shuffling down your corridor.", Palette.Accent);
            sim.Play("ping");
        }

        internal void TalkToWanderer(WanderingPatient w)
        {
            var helper = FreeHelper();
            var items = new List<ActionMenu.Item>
            {
                new ActionMenu.Item
                {
                    label = "Walk him back to Ward 2A yourself (10 min)",
                    hint = "Kind and safe. The ward is without you for a while.",
                    act = () =>
                    {
                        sim.Occupy(sim.Charge, 10f, "Walking Mr. Dekker back to 2A");
                        sim.Integrity(3f);
                        sim.Say("Mr. Dekker takes your arm. \"You're very kind, dear. Is it far to the bus?\"", Palette.Good);
                        sim.Log($"{sim.Now}  A lost patient from Ward 2A wandered onto 4B. You walked him back yourself.", Palette.Good);
                        w.Leave();
                    }
                },
                new ActionMenu.Item
                {
                    label = helper != null ? $"Ask {helper.name} to take him back (12 min)" : "Ask a colleague to take him back",
                    hint = helper != null ? $"{helper.name} is free" : "Nobody is free right now",
                    enabled = helper != null,
                    act = () =>
                    {
                        var h = FreeHelper();
                        if (h != null) sim.Occupy(h, 12f, "Taking Mr. Dekker back to 2A");
                        sim.Integrity(2f);
                        sim.Say($"{h?.name ?? "Your colleague"} links arms with Mr. Dekker and chats about the war all the way to the lift.", Palette.Good);
                        sim.Log($"{sim.Now}  A lost patient from Ward 2A wandered onto 4B. {h?.name ?? "A colleague"} took him back.", Palette.Good);
                        w.Leave();
                    }
                },
                new ActionMenu.Item
                {
                    label = "Sit him down and phone Ward 2A (4 min)",
                    hint = "Their nurse comes to collect him in about 15 minutes.",
                    act = () =>
                    {
                        sim.Occupy(sim.Charge, 4f, "Phoning Ward 2A");
                        sim.Integrity(1f);
                        sim.Say("Ward 2A had been searching for him. \"Thank you so much, we're on our way.\"", Palette.Good);
                        sim.Log($"{sim.Now}  A lost patient from Ward 2A wandered onto 4B. You phoned his ward to collect him.", Palette.Calm);
                        w.WaitForCollection(sim.minute + 15f);
                    }
                },
                new ActionMenu.Item { label = "Not now", hint = "He keeps wandering. Someone should help him soon." },
            };
            g.ShowMenu("Ward 4B corridor", "Mr. Dekker, lost",
                "A man of about eighty-five, barefoot, a Ward 2A wristband. \"I need to catch the bus. My wife will be worried sick.\" He has dementia and he is getting cold.",
                items, Palette.Accent);
        }

        internal void WandererGone(WanderingPatient w, bool helped)
        {
            if (!helped)
            {
                sim.Integrity(-1f);
                sim.Say("A nurse from Ward 2A collects Mr. Dekker from your corridor.", Palette.TextDim);
                sim.Log($"{sim.Now}  A lost patient from Ward 2A wandered your corridor until his own ward found him. Nobody on 4B had helped him.", Palette.Warn);
            }
            if (wanderer == w) wanderer = null;
            End(WardEvents.IncidentId);
        }

        void OnDestroy()
        {
            if (activeId != null) Pacer.Finish(activeId);
        }
    }

    /// <summary>Mr. Dekker, a confused patient from Ward 2A, shuffling along the corridor until someone helps him.</summary>
    public class WanderingPatient : MonoBehaviour
    {
        WardEventsDriver driver;
        ShiftSim sim;
        CharacterAnimator anim;
        readonly List<Vector3> path = new List<Vector3>();
        int node;
        float pause, walkSpeed;
        bool leaving, waiting, helped, gone;
        float collectAt = -1f, giveUpAt;

        static readonly string[] Wander = { "c3", "c4", "c5", "c6", "c7", "c8", "c9", "c10", "alcove" };

        public void Init(WardEventsDriver d, ShiftSim s)
        {
            driver = d; sim = s;
            node = NavGraph.N("outside");
            transform.localPosition = NavGraph.Nodes.Count > node ? NavGraph.Nodes[node] : WardLayout.Outside;
            transform.localRotation = Quaternion.Euler(0, -90f, 0);
            var ch = CharacterFactory.Create(transform, false, Palette.Skin[0], CharacterFactory.Outfit.Gown, new Color(0.62f, 0.74f, 0.86f), "Hair_SimpleParted", Palette.HairGrey, 1.7f);
            anim = CharacterAnimator.Attach(ch);
            if (anim != null) { anim.Play("Idle_Loop", 0.01f); anim.mood = 0.6f; anim.illness = 0.15f; }
            var talk = SimpleInteractable.Make(transform, "Talk", transform.position + Vector3.up * 1.3f, Prompt, () => { if (driver) driver.TalkToWanderer(this); }, 1.9f);
            talk.transform.localPosition = new Vector3(0, 1.3f, 0);
            giveUpAt = sim.minute + 40f;
            RouteTo("c9");
            if (!Door.Movers.Contains(transform)) Door.Movers.Add(transform);   // automatic doors open for him
        }

        void OnDestroy() { Door.Movers.Remove(transform); }

        string Prompt()
        {
            if (gone || leaving) return null;
            if (waiting) return "Mr. Dekker  ·  <color=" + UIKit.Hex(Palette.TextDim) + ">waiting for Ward 2A</color>";
            return "Talk to the lost gentleman  ·  <color=" + UIKit.Hex(Palette.TextDim) + ">Mr. Dekker, Ward 2A</color>";
        }

        float Pace => sim == null || sim.paused || sim.modalOpen ? 0f : Mathf.Clamp(sim.speed * 3f, 1f, 3f);

        void RouteTo(string toNode)
        {
            int to = NavGraph.N(toNode);
            path.Clear();
            path.AddRange(NavGraph.Path(node, to));
            node = to;
        }

        public void Leave()
        {
            helped = true;
            waiting = false;
            leaving = true;
            pause = 0f;
            RouteTo("outside");
        }

        public void WaitForCollection(float minute)
        {
            helped = true;
            waiting = true;
            collectAt = minute;
            path.Clear();
            RouteTo("famDoor");   // sit him down near the family room
        }

        void Update()
        {
            if (sim == null || gone) return;
            float pace = Pace;
            if (pace <= 0f) { if (anim) { anim.Play("Idle_Loop"); anim.speed = 0.3f; } return; }

            if (!helped && sim.minute >= giveUpAt && !leaving)
            {
                leaving = true;
                RouteTo("outside");
            }
            if (waiting && sim.minute >= collectAt && !leaving)
            {
                waiting = false;
                leaving = true;
                sim.Say("A nurse from Ward 2A arrives and walks Mr. Dekker back, arm in arm.", Palette.Good);
                RouteTo("outside");
            }

            if (path.Count > 0)
            {
                var pos = transform.localPosition;
                var to = path[0] - pos; to.y = 0f;
                float dist = to.magnitude;
                if (dist < 0.05f) { path.RemoveAt(0); return; }
                walkSpeed = (leaving ? 0.8f : 0.55f) * pace;
                transform.localPosition = pos + Vector3.ClampMagnitude(to, walkSpeed * Time.deltaTime);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to / dist), Time.deltaTime * 5f);
                if (anim) { anim.Play("Walk_Loop"); anim.speed = walkSpeed / 1.35f; }
                return;
            }

            if (anim) { anim.Play("Idle_Loop"); anim.speed = 1f; }
            if (leaving)
            {
                gone = true;
                if (driver) driver.WandererGone(this, helped);
                Destroy(gameObject);
                return;
            }
            if (waiting) return;
            pause -= Time.deltaTime * pace;
            if (pause <= 0f)
            {
                pause = Random.Range(3f, 7f);
                RouteTo(Wander[Random.Range(0, Wander.Length)]);
            }
        }
    }
}
