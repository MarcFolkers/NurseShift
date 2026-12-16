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

        public static string Title(Patient p) => p == null ? L.T("the patient") : (p.female ? L.T("Mrs. ") : L.T("Mr. ")) + p.shortName;
        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // pronouns in the current language (Dutch: hij/ze, hem/haar, zijn/haar)
        public static string He(Patient p) => L.NL ? (p != null && p.female ? "ze" : "hij") : Campaign.He(p);
        public static string Him(Patient p) => L.NL ? (p != null && p.female ? "haar" : "hem") : Campaign.Him(p);
        public static string His(Patient p) => L.NL ? (p != null && p.female ? "haar" : "zijn") : Campaign.His(p);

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
                    sim.Say(L.F("The porter wheels {0} in. The bed is ready, the notes are read.", p.name), Palette.Good);
                    sim.Log(sim.Now + "  " + L.F("{0} arrived from ED to a bed that was ready for {1}.", p.name, WardEvents.Him(p)), Palette.Good);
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
            sim.Say(doorLine ?? L.T("The ward phone is ringing at the station."), Palette.Accent);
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
            string mum = p.female ? L.T("Mum") : L.T("Dad"), he = WardEvents.He(p), him = WardEvents.Him(p), his = WardEvents.His(p);
            var helper = FreeHelper();
            Phone();
            return new Dilemma
            {
                speaker = son ? L.F("{0}, {1}'s son (phone)", rel, WardEvents.Title(p)) : L.F("{0}, {1}'s daughter (phone)", rel, WardEvents.Title(p)),
                tint = Palette.Calm, focus = p,
                title = p.female ? L.F("\"{0} isn't herself\"", mum) : L.F("\"{0} isn't himself\"", mum),
                body = L.F("\"I'm sorry to ring so late. {0} called me earlier saying there were strangers in {1} room and nobody would let {2} go home. {3}'s never like this. Is something wrong? Should I come in?\"\n\n{4}: {5}.",
                           mum, his, him, WardEvents.Cap(he), p.name, p.diagnosis),
                choices =
                {
                    C(L.T("Explain delirium and what helps"), L.T("8 minutes on the phone. Honest and kind."),
                        L.F("You explain that sudden confusion after surgery or an infection is common, that it usually settles, and that familiar things help: glasses, hearing aids, photos, a known voice. {0} sounds calmer. \"I'll bring the photo albums tomorrow.\"", rel),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 8f, L.F("On the phone with {0}", rel));
                            Comfort(p, 10f); p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.05f);
                            sim.Integrity(3f);
                            sim.Log(sim.Now + "  " + L.F("{0} phoned about {1}. You explained delirium and what helps.", rel, WardEvents.Title(p)), Palette.Good);
                        }),
                    C(L.F("Let {0} talk to {1}", rel, him), helper != null ? L.F("{0} takes the cordless phone to the bedside (6 min)", helper.name) : L.T("Nobody is free to take the phone over"),
                        L.F("{0} holds the phone to {1}'s ear. A familiar voice in the dark: {2} stops picking at the sheets and settles.", helper?.name ?? L.T("Your colleague"), WardEvents.Title(p), he),
                        () =>
                        {
                            var h = FreeHelper();
                            if (h != null) sim.Occupy(h, 6f, L.F("Phone at the bedside - {0}", p.shortName), p);
                            Comfort(p, 20f); p.fallRisk = Mathf.Max(0f, p.fallRisk - 0.1f);
                            sim.Integrity(2f);
                            sim.Log(sim.Now + "  " + L.F("{0} spoke to {1} on the phone. {2} settled.", rel, WardEvents.Title(p), WardEvents.Cap(he)), Palette.Good);
                        }, () => FreeHelper() != null),
                    C(L.F("Reassure {0} briefly", rel), L.T("1 minute. The ward needs you."),
                        L.F("\"{0}'s safe and we're keeping an eye on {1}. Ring in the morning.\" {2} thanks you, not quite convinced.", WardEvents.Cap(he), him, rel),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 1f, L.T("On the phone"));
                            sim.Log(sim.Now + "  " + L.F("{0} phoned about {1}. You kept it short.", rel, WardEvents.Title(p)), Palette.Calm);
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
            string parent = p.female ? L.T("mother") : L.T("father"), he = WardEvents.He(p), his = WardEvents.His(p);
            Phone();
            return new Dilemma
            {
                speaker = L.T("Caller (phone)"), tint = Palette.Warn, focus = p,
                title = L.T("\"I just need to know\""),
                body = son
                    ? L.F("A man says he is {0}, {1}'s son. He wants to know {2} test results and asks: \"Is {3} for resuscitation? I need to know before I drive up.\"\n\nYou don't recognise the voice. There is no password in the notes.", rel, p.name, his, parent)
                    : L.F("A woman says she is {0}, {1}'s daughter. She wants to know {2} test results and asks: \"Is {3} for resuscitation? I need to know before I drive up.\"\n\nYou don't recognise the voice. There is no password in the notes.", rel, p.name, his, parent),
                choices =
                {
                    C(L.T("Check who is calling first"), L.T("Call back on the number in the notes. Share only what the patient agreed to (6 min)."),
                        L.F("The number matches. You give a general update and suggest that resuscitation is something to talk about with the doctors, together with {0} {1} and in person. \"That makes sense. Thank you for being careful.\"", his, parent),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 6f, L.F("Calling back {0}", rel));
                            sim.Integrity(5f);
                            sim.Log(sim.Now + "  " + L.F("You checked a caller's identity before sharing anything about {0}.", WardEvents.Title(p)), Palette.Good);
                        }),
                    C(L.F("Ask {0} first", WardEvents.Title(p)), L.F("If {0} is awake: let the patient decide (5 min).", he),
                        son
                            ? L.F("{0} is awake. \"That's my boy. Tell him what you like.\" With {1} consent you give a short, honest update, and a resuscitation chat is booked for the morning.", WardEvents.Title(p), his)
                            : L.F("{0} is awake. \"That's my girl. Tell her what you like.\" With {1} consent you give a short, honest update, and a resuscitation chat is booked for the morning.", WardEvents.Title(p), his),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, L.F("Asking {0} for consent", p.shortName), p);
                            Comfort(p, 8f);
                            sim.Integrity(4f);
                            sim.Log(sim.Now + "  " + L.F("You asked {0} before sharing anything with a caller.", WardEvents.Title(p)), Palette.Good);
                        }, () => p.Active && p.severity < 0.6f),
                    C(L.T("Answer the questions"), L.T("The caller sounds genuinely worried."),
                        L.F("{0} thanks you and hangs up. Only afterwards do you realise you never checked who it was. Probably family. Probably.", rel),
                        () =>
                        {
                            sim.Integrity(-6f);
                            sim.Log(sim.Now + "  " + L.F("You gave {0}'s confidential details to an unverified caller.", WardEvents.Title(p)), Palette.Warn);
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
                case "Els": kin = L.T("wife"); break;
                case "Iris": kin = L.T("granddaughter"); break;
                case "Marco": kin = L.T("son"); break;
                case "Anna": kin = L.T("daughter"); break;
                default: rel = WardEvents.PartnerOf(p); kin = p.female ? L.T("husband") : L.T("wife"); break;
            }
            string he = WardEvents.He(p), him = WardEvents.Him(p), his = WardEvents.His(p);
            var helper = FreeHelper();
            AtDoor(L.F("{0} is at the ward door with an overnight bag.", rel));
            return new Dilemma
            {
                speaker = L.F("{0}, {1}'s {2}", rel, p.name, kin), tint = Palette.Calm, focus = p,
                title = L.F("\"Can I stay with {0}?\"", him),
                body = L.F("{0} holds a small bag and a thermos. \"I know visitors are meant to go home at night. But the doctor said it could be soon. I don't want {1} to be on {2} own. Please, can I stay?\"\n\n{3}: {4}. DNACPR in place.",
                           rel, him, his, p.name, p.diagnosis),
                choices =
                {
                    C(L.T("Of course. Settle them in yourself"), L.T("10 minutes: a recliner, a blanket, tea, and what to expect tonight."),
                        L.F("You bring the recliner, a blanket and tea, and explain gently how breathing can change near the end, and that {0} can still hear {1}. {1} takes {2} hand. \"Thank you. I didn't know I was allowed.\"", he, rel, his),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 10f, L.F("Settling {0} in", rel), p);
                            p.familyPresent = true; Comfort(p, 20f);
                            sim.Integrity(5f);
                            sim.Log(sim.Now + "  " + L.F("{0} stayed with {1}. You settled them in and explained what to expect.", rel, p.name), Palette.Good);
                        }),
                    C(L.F("Yes, and ask {0} to help", helper?.name ?? L.T("a colleague")), helper != null ? L.F("{0} sets up a chair and makes tea (10 min)", helper.name) : L.T("Nobody is free right now"),
                        L.F("{0} finds a recliner and a spare blanket and makes the tea just how {1} likes it.", helper?.name ?? L.T("Your colleague"), rel),
                        () =>
                        {
                            var h = FreeHelper();
                            if (h != null) sim.Occupy(h, 10f, L.F("Making {0} comfortable", rel), p);
                            p.familyPresent = true; Comfort(p, 15f);
                            sim.Integrity(3f);
                            sim.Log(sim.Now + "  " + L.F("{0} stayed with {1}. {2} made them comfortable.", rel, p.name, h?.name ?? L.T("A colleague")), Palette.Good);
                        }, () => FreeHelper() != null),
                    C(L.T("Send them home to rest, promise to call"), L.T("Visiting rules. The drive back may take too long."),
                        L.F("{0} nods, kisses {1} forehead and leaves the thermos on the locker. \"You'll ring me? Straight away?\"", rel, his),
                        () =>
                        {
                            sim.Integrity(-4f);
                            sim.Log(sim.Now + "  " + L.F("You sent {0} home from {1}'s bedside and promised to call.", rel, p.name), Palette.Warn);
                        }),
                }
            };
        }

        // a relative brings cigarettes for a COPD patient
        Dilemma FamSmoke()
        {
            var p = Any(x => x.condition == Condition.COPD);
            if (p == null) return null;
            string rel = WardEvents.SonOf(p), parent = p.female ? L.T("Mum") : L.T("Dad"), he = WardEvents.He(p), him = WardEvents.Him(p), his = WardEvents.His(p);
            AtDoor(L.F("{0} is at the ward door, still in his work jacket.", rel));
            return new Dilemma
            {
                speaker = L.F("{0}, {1}'s son", rel, WardEvents.Title(p)), tint = Palette.Warn, focus = p,
                title = L.T("\"Just one, outside\""),
                body = L.F("{0} has come straight from a late shift. He holds up a packet of cigarettes. \"{1} texted me, {2}'s climbing the walls. Can I take {3} downstairs for five minutes? It's the only thing that calms {3} down.\"\n\n{4} is on oxygen. {5}.",
                           rel, parent, he, him, p.name, p.diagnosis),
                choices =
                {
                    C(L.T("Explain the oxygen risk, offer nicotine patches"), L.T("6 minutes. Ask the doctor for nicotine replacement."),
                        L.F("You explain that oxygen and cigarettes are a fire risk and that cold night air could tip {0} breathing over. A nicotine patch is prescribed. {1} stays a while and they watch the late football together, quietly.", his, rel),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 6f, L.F("Talking with {0}", rel), p);
                            Comfort(p, 12f);
                            sim.Integrity(3f);
                            sim.Log(sim.Now + "  " + L.F("{0} brought {1} cigarettes. You explained the oxygen risk and arranged nicotine patches.", rel, WardEvents.Title(p)), Palette.Good);
                        }),
                    C(L.T("Let them go outside for ten minutes"), L.T("Off oxygen, in the cold, at night."),
                        L.F("They come back twenty minutes later. {0} is happier, and noticeably more breathless.", WardEvents.Title(p)),
                        () =>
                        {
                            p.severity = Mathf.Min(0.95f, p.severity + 0.06f);
                            Comfort(p, 10f);
                            sim.Integrity(-3f);
                            sim.Changed(p);
                            sim.Log(sim.Now + "  " + L.F("You let {0} go outside to smoke, off oxygen.", WardEvents.Title(p)), Palette.Warn);
                        }),
                    C(L.T("Say no, kindly but firmly"), L.T("2 minutes. No smoking, no night visit."),
                        L.F("{0} sighs and pockets the packet. \"Fair enough. Tell {1} I came.\" {2} sulks for an hour.", rel, parent, WardEvents.Title(p)),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 2f, L.F("Talking with {0}", rel));
                            Comfort(p, -8f);
                            sim.Log(sim.Now + "  " + L.F("You turned away {0}'s cigarettes for {1}.", rel, WardEvents.Title(p)), Palette.Calm);
                        }),
                }
            };
        }

        // a grandchild calls from abroad
        Dilemma FamAbroad()
        {
            var p = Any(x => x.age >= 65 && x.condition != Condition.Palliative && x.severity < 0.6f);
            if (p == null) return null;
            string rel = WardEvents.GrandchildOf(p), he = WardEvents.He(p), him = WardEvents.Him(p), his = WardEvents.His(p);
            string where = Random.value < 0.5f ? L.T("Canada") : L.T("Australia");
            Phone();
            return new Dilemma
            {
                speaker = L.F("{0}, {1}'s grandchild (phone)", rel, WardEvents.Title(p)), tint = Palette.Calm, focus = p,
                title = L.F("A call from {0}", where),
                body = L.F("The line crackles. \"Hi, sorry, I'm calling from {0}, I never get the time difference right. I only just heard {1} is in hospital. Is {2} OK? Could I say hello, just for a minute?\"\n\n{3}: {4}.",
                           where, p.female ? L.T("Grandma") : L.T("Grandpa"), he, p.name, p.diagnosis),
                choices =
                {
                    C(L.T("Bring the phone to the bedside"), L.F("5 minutes, if {0} is awake.", he),
                        Day
                            ? L.F("{0} is awake. You hear {1} laugh for the first time today. Afterwards {2} holds your hand for a second. \"That was the best medicine.\"", WardEvents.Title(p), him, he)
                            : L.F("{0} is awake. You hear {1} laugh for the first time tonight. Afterwards {2} holds your hand for a second. \"That was the best medicine.\"", WardEvents.Title(p), him, he),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, L.F("Phone at the bedside - {0}", p.shortName), p);
                            Comfort(p, 15f);
                            sim.Integrity(2f);
                            sim.Log(sim.Now + "  " + L.F("{0} spoke to {1} grandchild abroad. You took the phone to the bed.", WardEvents.Title(p), his), Palette.Good);
                        }),
                    C(L.T("Take a message for the morning"), L.T("1 minute. You write it on the handover sheet."),
                        L.F("You write it down word for word. The day team reads it to {0} with breakfast, and {1} keeps the note on the locker.", WardEvents.Title(p), he),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 1f, L.T("Taking a message"));
                            Comfort(p, 5f);
                            sim.Log(sim.Now + "  " + L.F("You took a message for {0} from {1} grandchild abroad.", WardEvents.Title(p), his), Palette.Calm);
                        }),
                }
            };
        }

        // the partner of a chest pain patient wants to know what is going on
        Dilemma FamChestPain()
        {
            var p = Any(x => x.condition == Condition.ChestPain || x.condition == Condition.HeartFailure);
            if (p == null) return null;
            string rel = WardEvents.PartnerOf(p), kin = p.female ? L.T("husband") : L.T("wife"), he = WardEvents.He(p), him = WardEvents.Him(p), his = WardEvents.His(p);
            bool chest = p.condition == Condition.ChestPain;
            Phone();
            return new Dilemma
            {
                speaker = L.F("{0}, {1}'s {2} (phone)", rel, WardEvents.Title(p), kin), tint = Palette.Calm, focus = p,
                title = chest ? L.T("\"Is it a heart attack?\"") : L.T("\"Is it the heart again?\""),
                body = chest
                    ? L.F("\"Nobody tells me anything. They sent me home from ED and said someone would phone. Is {0} having a heart attack? I can't sleep. I keep looking at my phone.\"\n\n{1}: {2}.", he, p.name, p.diagnosis)
                    : L.F("\"Nobody tells me anything. They sent me home from ED and said someone would phone. Is {0} heart giving up? I can't sleep. I keep looking at my phone.\"\n\n{1}: {2}.", his, p.name, p.diagnosis),
                choices =
                {
                    C(p.female ? L.T("Tell him honestly what you know") : L.T("Tell her honestly what you know"),
                        L.T("5 minutes: what is known, what is pending, who is watching."),
                        chest
                            ? L.F("You explain that the blood test that shows heart damage is still pending, that {0} is being watched closely and that a doctor will review the results. \"So you don't know yet. But someone's watching. OK. OK.\"", he)
                            : L.F("You explain that {0} heart is struggling to keep up, what the treatment is for, and that you are watching {0} breathing and weight closely. \"Thank you. That's the first time someone explained it.\"", his),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, L.F("On the phone with {0}", rel));
                            Comfort(p, 6f);
                            sim.Integrity(4f);
                            sim.Log(sim.Now + "  " + L.F("{0} phoned about {1}. You gave an honest update.", rel, WardEvents.Title(p)), Palette.Good);
                        }),
                    C(L.F("Let {0} talk to {1}", rel, him), L.T("Take the phone to the bed (4 min)."),
                        L.F("{0} takes the phone. \"I'm fine, love. Go to sleep.\" {1} isn't entirely fine, but both of them sound calmer.", WardEvents.Title(p), WardEvents.Cap(he)),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 4f, L.F("Phone at the bedside - {0}", p.shortName), p);
                            Comfort(p, 15f);
                            sim.Integrity(2f);
                            sim.Log(sim.Now + "  " + L.F("{0} spoke to {1} on the ward phone.", rel, WardEvents.Title(p)), Palette.Good);
                        }, () => p.Active && p.severity < 0.65f),
                    C(L.T("Say it's probably nothing"), L.T("Everyone will sleep better. Is it true?"),
                        L.F("\"Oh, thank God.\" {0} hangs up relieved. You look at {1}'s chart and hope you were right.", rel, WardEvents.Title(p)),
                        () =>
                        {
                            sim.Integrity(-4f);
                            sim.Log(sim.Now + "  " + L.F("You told {0} that {1}'s condition was 'probably nothing'.", rel, WardEvents.Title(p)), Palette.Warn);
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
                    diagnosis = L.T("Chest infection (pneumonia)"),
                    summary = L.T("Sent in by her GP: cough, fever and 'off her legs' for two days."),
                    handoverNote = L.T("First dose of IV antibiotics given in ED. Her husband is frail and at home alone."),
                    planText = L.T("IV antibiotics, fluids, oxygen to target 94-98%"),
                    treatText = L.T("Antibiotics continued, fluids running, sitting upright"),
                    severity = 0.22f, trend = 0.045f, notesKnown = true,
                    best = new Vitals { rr = 18, spo2 = 95, sbp = 126, hr = 92, temp = 38.1f },
                    worst = new Vitals { rr = 30, spo2 = 88, sbp = 84, hr = 128, temp = 39.4f },
                },
                new Patient
                {
                    shortName = "de Boer", name = "Rob de Boer", age = 69, condition = Condition.HeartFailure,
                    diagnosis = L.T("Heart failure, new swelling"),
                    summary = L.T("Breathless for a week, ankles 'like balloons'."),
                    handoverNote = L.T("IV furosemide given in ED. Needs fluid balance and a weight in the morning."),
                    planText = L.T("IV furosemide, fluid balance, daily weight"),
                    treatText = L.T("Second furosemide dose given, catheter in, sat upright"),
                    severity = 0.20f, trend = 0.04f, notesKnown = true,
                    best = new Vitals { rr = 19, spo2 = 94, sbp = 138, hr = 92, temp = 36.8f },
                    worst = new Vitals { rr = 31, spo2 = 86, sbp = 98, hr = 128, temp = 36.9f },
                },
                new Patient
                {
                    shortName = "Kaya", name = "Emre Kaya", age = 61, condition = Condition.GIBleed,
                    diagnosis = L.T("Vomited blood once, now stable"),
                    summary = L.T("One episode of fresh blood at home. Stable in ED for four hours."),
                    handoverNote = L.T("Haemoglobin 108. Nil by mouth for a camera test in the morning."),
                    planText = L.T("Blood cross-match, IV fluids, urgent endoscopy"),
                    treatText = L.T("IV fluids running, blood cross-matched, endoscopy booked"),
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
            string he = WardEvents.He(p), him = WardEvents.Him(p);
            int nurses = sim.staff.Count(s => s.present && s != sim.Charge);
            Phone();
            Announce();
            var d = new Dilemma
            {
                speaker = L.T("Yvonne, site manager (phone)"), tint = Palette.High,
                title = L.T("A bed for ED"),
                body = (N == 1 ? L.T("\"Mr. Nowak got a cardiology bed in the end. But I'm calling about someone else.\" ") : "") +
                       L.F("\"ED is full again. {0}, {1}, {2}. Stable, NEWS 2, been on a trolley for nine hours. You have an empty bed in the corridor bay. Can you take {3}?\"\n\nYou have {4} patients and {5} on.",
                           p.name, p.age, p.diagnosis.ToLower(), him, sim.patients.Count(x => x.Active),
                           nurses == 1 ? L.F("{0} colleague", nurses) : L.F("{0} colleagues", nurses)),
                choices =
                {
                    C(L.T("Accept now"), L.T("A new patient straight away. 10 minutes to admit them yourself."),
                        L.F("{0} arrives ten minutes later, pale and apologetic. \"Sorry to be a bother at this hour.\" You check {1} over and read the ED notes.", p.name, him),
                        () =>
                        {
                            Admit(p, false);
                            sim.Occupy(sim.Charge, 10f, L.F("Admitting {0}", p.shortName), p);
                            sim.TeamMorale(-0.03f);
                            sim.Integrity(2f);
                            sim.Log(sim.Now + "  " + L.F("You accepted {0} from ED straight away.", p.name), Palette.Calm);
                        }),
                    C(L.T("Accept, but ask for 30 minutes"), L.T("Make up the bed, read the notes, plan who looks after them."),
                        L.F("\"Thirty minutes. Not thirty-one.\" You make up the bed, read the ED notes and decide who will look after {0}.", him),
                        () =>
                        {
                            holdPacer = true;   // the event stays open until the patient arrives
                            admitLater = p;
                            admitAt = sim.minute + 30f;
                            sim.Occupy(sim.Charge, 5f, L.T("Preparing the corridor bay"));
                            sim.Integrity(3f);
                            sim.Log(sim.Now + "  " + L.F("You agreed to take {0} from ED in 30 minutes, once the bed was ready.", p.name), Palette.Good);
                        }),
                    C(L.T("Escalate: the ward is not safe"), WardStretched() ? L.T("Honest: you really are stretched right now.") : L.T("Is it true? The ward is fairly settled."),
                        WardStretched()
                            ? L.F("You explain who is sick and how many of you there are. Yvonne listens. \"OK. I'll find {0} a bed on 6B. Thanks for telling me straight.\"", him)
                            : L.F("Yvonne goes quiet. \"Your board looks calm from here.\" {0} spends the rest of the night on a trolley in ED.", p.name),
                        () =>
                        {
                            if (WardStretched())
                            {
                                sim.Integrity(2f);
                                sim.Log(sim.Now + "  " + L.T("You told the site manager the ward was unsafe for another patient. She agreed."), Palette.Good);
                            }
                            else
                            {
                                sim.Integrity(-3f);
                                sim.Log(sim.Now + "  " + L.F("You refused {0} from ED on a settled ward. {1} stayed on a trolley.", p.name, WardEvents.Cap(he)), Palette.Warn);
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
            p.handoverNote = (Day ? L.T("From ED today. ") : L.T("From ED tonight. ")) + p.handoverNote;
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
            sim.Say(L.T("The lights flicker and dim. Somewhere a monitor beeps as it switches to battery."), Palette.Accent);
            StartCoroutine(Flicker());
            var pal = sim.patients.FirstOrDefault(x => x.Active && x.condition == Condition.Palliative);
            var tele = sim.patients.Where(x => x.Active && x.onTelemetry).ToList();
            var nurse = sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency));
            var d = new Dilemma
            {
                speaker = L.T("Ward 4B"), tint = Palette.Warn,
                title = L.T("The power dipped"),
                body = L.T("Three seconds of flicker, then the lights steady. Estates say a generator test went wrong and \"everything should be fine\".\n\n") +
                       (tele.Count > 0 ? (tele.Count == 1 ? L.T("1 patient is on telemetry. ") : L.F("{0} patients are on telemetry. ", tele.Count)) : "") +
                       (pal != null ? L.F("A syringe driver is running in {0}'s room. ", WardEvents.Title(pal)) : "") +
                       L.T("Equipment does not always come back on by itself."),
                choices =
                {
                    C(L.T("Check the monitors and pumps yourself"), L.T("5 minutes: telemetry, pumps, oxygen, the obs machine."),
                        L.T("The central monitor rebooted on its own. One pump had paused and was beeping softly; you restart it. Everything is running again."),
                        () =>
                        {
                            sim.Occupy(sim.Charge, 5f, L.T("Checking equipment"));
                            foreach (var p in tele) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            if (pal != null) Comfort(pal, 5f);
                            sim.Integrity(2f);
                            sim.Log(sim.Now + "  " + L.T("Power dip: you checked the monitors, pumps and oxygen yourself."), Palette.Good);
                        }),
                    C(L.F("Ask {0} to check", nurse?.name ?? L.T("a nurse")), nurse != null ? L.F("{0} goes round the equipment (6 min)", nurse.name) : L.T("No nurse is free right now"),
                        L.F("{0} goes round every pump and monitor and reports back: one paused pump, restarted. All good.", nurse?.name ?? L.T("Your colleague")),
                        () =>
                        {
                            var n = sim.staff.FirstOrDefault(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency));
                            if (n != null) sim.Occupy(n, 6f, L.T("Checking equipment"));
                            foreach (var p in tele) { sim.RecordObs(p, sim.minute); sim.Changed(p); }
                            sim.Integrity(1f);
                            sim.Log(sim.Now + "  " + L.F("Power dip: {0} checked the equipment.", n?.name ?? L.T("a colleague")), Palette.Good);
                        }, () => sim.staff.Any(s => s != sim.Charge && s.Available && (s.role == Role.Nurse || s.role == Role.Agency))),
                    C(L.T("It was only a second. Carry on"), L.T("Estates said everything is fine."),
                        pal != null
                            ? L.F("Forty minutes later {0} is restless. The syringe driver had stopped in the dip and nobody noticed.", WardEvents.Title(pal))
                            : L.T("Nothing seems to have gone wrong. This time."),
                        () =>
                        {
                            if (pal != null) { Comfort(pal, -15f); sim.Changed(pal); }
                            sim.Integrity(-1f);
                            sim.Log(sim.Now + "  " + (pal != null ? L.F("Power dip: nobody checked the equipment. {0}'s syringe driver had stopped.", WardEvents.Title(pal)) : L.T("Power dip: nobody checked the equipment.")), Palette.Warn);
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
            sim.Say(L.T("The fire alarm sounds: an intermittent tone."), Palette.High);
            var you = sim.Charge;
            var d = new Dilemma
            {
                speaker = L.T("Fire alarm"), tint = Palette.High,
                title = L.T("Intermittent alarm"),
                body = L.T("The fire panel by the station shows a pulsing tone: the alarm is in the zone next to yours, not on 4B. The fire plan says: close the doors, get ready to move patients sideways, wait for instructions.\n\nA continuous tone would mean evacuate. Your patients are starting to wake up."),
                choices =
                {
                    C(L.T("Follow the fire plan"), L.T("6 minutes: close the fire doors, brief the team, reassure the patients."),
                        L.T("Doors closed, team briefed, the bays told calmly what is happening. Eight minutes later: \"Stand down. Burnt toast on 5A.\" Your team knows exactly what they would have done."),
                        () =>
                        {
                            sim.Occupy(you, 6f, L.T("Fire alarm: closing doors"));
                            foreach (var s in sim.staff) if (s != you && s.Available) sim.Occupy(s, 3f, L.T("Fire alarm briefing"));
                            foreach (var p in sim.patients) if (p.Active) Comfort(p, 3f);
                            sim.Integrity(3f);
                            sim.Log(sim.Now + "  " + L.T("Fire alarm (adjacent zone): you followed the fire plan. False alarm."), Palette.Good);
                        }),
                    C(L.T("Phone switchboard first"), L.T("3 minutes: find out what is going on before acting."),
                        L.T("\"Smoke detector on 5A, the fire team is on its way up.\" Five minutes later: burnt toast. You stand down."),
                        () =>
                        {
                            sim.Occupy(you, 3f, L.T("Phoning switchboard"));
                            sim.Integrity(1f);
                            sim.Log(sim.Now + "  " + L.T("Fire alarm (adjacent zone): you phoned switchboard. False alarm."), Palette.Calm);
                        }),
                    C(L.T("Ignore it. It's always a false alarm"), L.T("No time lost."),
                        L.T("It was a false alarm. This time. A patient in Bay A asks you, wide-eyed, whether you heard the bell."),
                        () =>
                        {
                            foreach (var p in sim.patients) if (p.Active) Comfort(p, -3f);
                            sim.Integrity(-3f);
                            sim.Log(sim.Now + "  " + L.T("Fire alarm (adjacent zone): you ignored it. It was a false alarm."), Palette.Warn);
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
            sim.Say(L.T("An elderly man in a hospital gown is shuffling down your corridor."), Palette.Accent);
            sim.Play("ping");
        }

        internal void TalkToWanderer(WanderingPatient w)
        {
            var helper = FreeHelper();
            var items = new List<ActionMenu.Item>
            {
                new ActionMenu.Item
                {
                    label = L.T("Walk him back to Ward 2A yourself (10 min)"),
                    hint = L.T("Kind and safe. The ward is without you for a while."),
                    act = () =>
                    {
                        sim.Occupy(sim.Charge, 10f, L.T("Walking Mr. Dekker back to 2A"));
                        sim.Integrity(3f);
                        sim.Say(L.T("Mr. Dekker takes your arm. \"You're very kind, dear. Is it far to the bus?\""), Palette.Good);
                        sim.Log(sim.Now + "  " + L.T("A lost patient from Ward 2A wandered onto 4B. You walked him back yourself."), Palette.Good);
                        w.Leave();
                    }
                },
                new ActionMenu.Item
                {
                    label = helper != null ? L.F("Ask {0} to take him back (12 min)", helper.name) : L.T("Ask a colleague to take him back"),
                    hint = helper != null ? L.F("{0} is free", helper.name) : L.T("Nobody is free right now"),
                    enabled = helper != null,
                    act = () =>
                    {
                        var h = FreeHelper();
                        if (h != null) sim.Occupy(h, 12f, L.T("Taking Mr. Dekker back to 2A"));
                        sim.Integrity(2f);
                        sim.Say(L.F("{0} links arms with Mr. Dekker and chats about the war all the way to the lift.", h?.name ?? L.T("Your colleague")), Palette.Good);
                        sim.Log(sim.Now + "  " + L.F("A lost patient from Ward 2A wandered onto 4B. {0} took him back.", h?.name ?? L.T("A colleague")), Palette.Good);
                        w.Leave();
                    }
                },
                new ActionMenu.Item
                {
                    label = L.T("Sit him down and phone Ward 2A (4 min)"),
                    hint = L.T("Their nurse comes to collect him in about 15 minutes."),
                    act = () =>
                    {
                        sim.Occupy(sim.Charge, 4f, L.T("Phoning Ward 2A"));
                        sim.Integrity(1f);
                        sim.Say(L.T("Ward 2A had been searching for him. \"Thank you so much, we're on our way.\""), Palette.Good);
                        sim.Log(sim.Now + "  " + L.T("A lost patient from Ward 2A wandered onto 4B. You phoned his ward to collect him."), Palette.Calm);
                        w.WaitForCollection(sim.minute + 15f);
                    }
                },
                new ActionMenu.Item { label = L.T("Not now"), hint = L.T("He keeps wandering. Someone should help him soon.") },
            };
            g.ShowMenu(L.T("Ward 4B corridor"), L.T("Mr. Dekker, lost"),
                L.T("A man of about eighty-five, barefoot, a Ward 2A wristband. \"I need to catch the bus. My wife will be worried sick.\" He has dementia and he is getting cold."),
                items, Palette.Accent);
        }

        internal void WandererGone(WanderingPatient w, bool helped)
        {
            if (!helped)
            {
                sim.Integrity(-1f);
                sim.Say(L.T("A nurse from Ward 2A collects Mr. Dekker from your corridor."), Palette.TextDim);
                sim.Log(sim.Now + "  " + L.T("A lost patient from Ward 2A wandered your corridor until his own ward found him. Nobody on 4B had helped him."), Palette.Warn);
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
            if (waiting) return L.T("Mr. Dekker") + "  ·  <color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("waiting for Ward 2A") + "</color>";
            return L.T("Talk to the lost gentleman") + "  ·  <color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("Mr. Dekker, Ward 2A") + "</color>";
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
                sim.Say(L.T("A nurse from Ward 2A arrives and walks Mr. Dekker back, arm in arm."), Palette.Good);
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
