using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    public enum AmbientKind { Cleaner, Porter, SiteManager, Physio, Pharmacist, Doctor, SitNurse, IcDoctor, Colleague }

    /// <summary>
    /// Ambient hospital life: a cleaner with a trolley, a porter, the night site manager (or a physio and
    /// pharmacist by day) drop in on a schedule tied to the shift clock. Never more than two on the ward at once.
    /// They enter and leave through the "outside" NavGraph node, wait for the player and can be talked to.
    /// </summary>
    public static class AmbientNpcs
    {
        /// <summary>Daytime cast and schedule (physio, pharmacist) instead of the night one (site manager). Set before or after Install.</summary>
        public static bool DayMode;
        public const int MaxVisible = 2;
        static AmbientDirector director;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DayMode = false;
            director = null;
        }

        /// <summary>Creates the director under the ward root. Call after WardView.Init (needs the NavGraph).</summary>
        public static void Install(Transform wardRoot, ShiftSim sim, System.Action<string, Color> toast)
        {
            if (director) Object.Destroy(director.gameObject);
            var go = new GameObject("Ambient NPCs");
            go.transform.SetParent(wardRoot, false);
            director = go.AddComponent<AmbientDirector>();
            director.Init(wardRoot, sim, toast);
        }

        /// <summary>How many ambient NPCs are on the ward right now.</summary>
        public static int VisibleCount => director ? director.VisibleCount : 0;
    }

    /// <summary>Runs the visit schedule, owns the NPCs and the drying wet-floor patches.</summary>
    public class AmbientDirector : MonoBehaviour
    {
        public Transform root;
        public ShiftSim sim;
        public System.Action<string, Color> toast;

        struct Visit { public float minute; public AmbientKind kind; public bool done; }
        readonly List<Visit> visits = new List<Visit>();
        readonly Dictionary<string, AmbientNpc> npcs = new Dictionary<string, AmbientNpc>();
        bool builtDay;

        class Wet { public Transform t; public Material m; public float age, peak; }
        readonly List<Wet> wet = new List<Wet>();
        Texture2D dot;

        public void Init(Transform wardRoot, ShiftSim s, System.Action<string, Color> t)
        {
            root = wardRoot;
            sim = s;
            toast = t;
            BuildSchedule();
        }

        public int VisibleCount
        {
            get
            {
                int n = 0;
                foreach (var kv in npcs) if (kv.Value && kv.Value.gameObject.activeSelf) n++;
                return n;
            }
        }

        /// <summary>Game-time pace multiplier: 0 while paused, faster while time is skipping.</summary>
        public float Pace => sim == null || sim.paused || sim.modalOpen ? 0f : Mathf.Clamp(sim.speed * 3f, 1f, 3f);

        void BuildSchedule()
        {
            visits.Clear();
            builtDay = AmbientNpcs.DayMode;
            float[] mins;
            AmbientKind[] kinds;
            if (builtDay)
            {
                mins = new float[] { 5, 25, 60, 95, 140, 180, 220, 260, 300, 350, 400, 440 };
                kinds = new[] { AmbientKind.Cleaner, AmbientKind.Physio, AmbientKind.Porter, AmbientKind.Pharmacist, AmbientKind.Porter, AmbientKind.Physio,
                                AmbientKind.Cleaner, AmbientKind.Pharmacist, AmbientKind.Porter, AmbientKind.Physio, AmbientKind.Cleaner, AmbientKind.Porter };
            }
            else
            {
                mins = new float[] { 6, 55, 100, 190, 235, 300, 360, 420 };
                kinds = new[] { AmbientKind.Cleaner, AmbientKind.Porter, AmbientKind.SiteManager, AmbientKind.Porter,
                                AmbientKind.Cleaner, AmbientKind.SiteManager, AmbientKind.Porter, AmbientKind.Cleaner };
            }
            float now = sim != null ? sim.minute : 0f;
            for (int i = 0; i < mins.Length; i++)
                visits.Add(new Visit { minute = mins[i], kind = kinds[i], done = now > mins[i] + 2f });
        }

        /// <summary>The patient the doctor is next going to see (called and not yet reviewed), or null.</summary>
        public Patient NextDoctorPatient(Patient except = null)
        {
            Patient best = null;
            foreach (var p in sim.patients)
            {
                if (p == except || !p.Active || !p.doctorRequested || p.doctorArrivesAt >= float.MaxValue * 0.5f) continue;
                if (p.planPrescribed && !(p.rapidResponse && !p.treated)) continue;
                if (best == null || p.doctorArrivesAt < best.doctorArrivesAt) best = p;
            }
            return best;
        }

        AmbientNpc doctor;
        public Patient DoctorWith => doctor && doctor.gameObject.activeSelf ? doctor.atPatient : null;

        void Update()
        {
            UpdateWet();
            if (sim == null) return;
            if (builtDay != AmbientNpcs.DayMode) BuildSchedule();
            if (sim.ended || NavGraph.Nodes.Count == 0) return;
            if (sim.DoctorAtBed == null) sim.DoctorAtBed = p => DoctorWith == p;
            // the on-call doctor walks in for every review that is due (not counted against the quiet-ward cap)
            var due = NextDoctorPatient();
            if (due != null && sim.minute >= due.doctorArrivesAt - (due.rapidResponse ? 6f : 8f))
            {
                if (!doctor) doctor = Get(AmbientKind.Doctor);
                if (!doctor.gameObject.activeSelf) doctor.BeginVisit();
            }
            Emergencies();
            for (int i = 0; i < visits.Count; i++)
            {
                var v = visits[i];
                if (v.done || sim.minute < v.minute) continue;
                if (sim.minute > v.minute + 45f) { v.done = true; visits[i] = v; continue; }   // skipped past while time flew
                if (VisibleCount >= AmbientNpcs.MaxVisible) break;
                var npc = Get(v.kind);
                if (npc.gameObject.activeSelf) continue;   // still busy with an earlier visit; try again shortly
                v.done = true; visits[i] = v;
                npc.BeginVisit();
            }
        }

        // ------------------------------------------------------------------ emergencies: people really come

        readonly Dictionary<int, float> colleagueCalled = new Dictionary<int, float>();

        /// <summary>
        /// A rapid response call brings the SIT (nurse + IC doctor) to the bedside, a cardiac arrest brings the
        /// resuscitation team (three people, one doing compressions), and a red monitor alarm that nobody answers
        /// brings a colleague from the ward next door to stand with the patient until someone from your team arrives.
        /// </summary>
        void Emergencies()
        {
            foreach (var p in sim.patients)
            {
                if (!p.Active || p.bedIndex < 0) continue;
                if (p.inArrest && !p.dnacpr)
                {
                    Dispatch(AmbientKind.SitNurse, p, 0, true);
                    Dispatch(AmbientKind.IcDoctor, p, 1, true);
                    Dispatch(AmbientKind.Colleague, p, 2, true);
                }
                else if (p.rapidResponse && p.doctorRequested && !p.treated && sim.minute >= p.doctorArrivesAt - 6f)
                {
                    Dispatch(AmbientKind.SitNurse, p, 0, false);
                    Dispatch(AmbientKind.IcDoctor, p, 1, false);
                }
                else if (p.onTelemetry && p.teleLevel == 2 && !p.teleAcked && sim.minute - p.teleAlarmSince >= 3f
                         && (!colleagueCalled.TryGetValue(p.id, out var last) || sim.minute - last > 60f))
                {
                    if (Dispatch(AmbientKind.Colleague, p, 2, false)) colleagueCalled[p.id] = sim.minute;
                }
            }
        }

        bool Dispatch(AmbientKind kind, Patient p, int spot, bool arrest)
        {
            var n = Get(kind);
            if (n.gameObject.activeSelf)
            {
                // already with this patient: an arrest upgrades the call
                if (n.emergencyPatient == p && arrest && !n.arrestCall) n.arrestCall = true;
                return false;
            }
            n.BeginEmergency(p, spot, arrest);
            return true;
        }

        AmbientNpc Get(AmbientKind kind)
        {
            bool day = AmbientNpcs.DayMode;
            string key = kind == AmbientKind.Doctor ? "Doctor" : kind + (day ? "-day" : "-night");
            if (npcs.TryGetValue(key, out var n) && n) return n;
            var go = new GameObject("Ambient " + key);
            go.transform.SetParent(root, false);
            go.transform.localPosition = WardLayout.Outside;
            n = go.AddComponent<AmbientNpc>();
            n.Setup(this, kind, day);
            npcs[key] = n;
            return n;
        }

        // ------------------------------------------------------------------ wet floor patches

        public void AddWet(Vector3 local, float yaw)
        {
            if (!dot) dot = Tex.SoftDot();
            var m = Mats.Additive(dot, new Color(0.75f, 0.88f, 1f, 0f));
            var q = Build.Quad(root, new Vector3(local.x, 0.012f, local.z), new Vector2(1.0f, 0.75f), m, new Vector3(90f, yaw, 0f));
            q.name = "Wet floor";
            wet.Add(new Wet { t = q.transform, m = m, age = 0f, peak = AmbientNpcs.DayMode ? 0.22f : 0.16f });
        }

        void UpdateWet()
        {
            float dt = Time.deltaTime * Mathf.Max(0.0f, Pace);
            for (int i = wet.Count - 1; i >= 0; i--)
            {
                var w = wet[i];
                if (!w.t) { wet.RemoveAt(i); continue; }
                w.age += dt;
                float a = w.age < 0.6f ? w.age / 0.6f : w.age < 35f ? 1f : 1f - (w.age - 35f) / 20f;
                if (a <= 0f)
                {
                    Destroy(w.t.gameObject);
                    Destroy(w.m);
                    wet.RemoveAt(i);
                    continue;
                }
                w.m.SetColor("_BaseColor", new Color(0.75f, 0.88f, 1f, w.peak * a));
            }
        }

        void OnDestroy()
        {
            foreach (var w in wet) { if (w.t) Destroy(w.t.gameObject); if (w.m) Destroy(w.m); }
            wet.Clear();
            if (dot) Destroy(dot);
        }
    }

    /// <summary>One ambient person: walks the NavGraph via coroutines, pushes or carries a prop, talks to the player.</summary>
    public class AmbientNpc : MonoBehaviour
    {
        public AmbientKind kind;
        public string npcName, role;

        AmbientDirector dir;
        ShiftSim sim;
        CharacterAnimator anim;
        Transform body, shoulderL, shoulderR, elbowL, elbowR, handL, handR;
        Transform front;           // door sensor at the front of a pushed prop
        int node;                  // NavGraph node of the last route
        bool moving, talkingAnim;
        float walkSpeed, talkTimer, blockedFor, seed;
        bool saidExcuse;
        int lineIdx, hintIdx;
        float lastHintMinute = -999f;
        Vector3? faceTarget;       // ward-local point to face while standing

        enum Pose { Free, Push, PushLow, Mop, Clipboard }
        Pose pose;
        float reach;               // how far ahead the prop extends (for waiting on the player)

        // props
        Transform trolley, trolleyMop, binBag, mop, sign, wheelchair, coolBox, clipboard, zimmer, basket;

        // ------------------------------------------------------------------ build

        public void Setup(AmbientDirector d, AmbientKind k, bool day)
        {
            dir = d;
            sim = d.sim;
            kind = k;
            seed = Random.value * 10f;
            bool female; Color skin, cloth, hairCol; string hair; float height; CharacterFactory.Outfit outfit;
            switch (k)
            {
                case AmbientKind.Cleaner:
                    npcName = day ? "Gerda" : "Ria"; role = L.T("cleaner"); female = true;
                    skin = day ? Palette.Skin[4] : Palette.Skin[1]; outfit = CharacterFactory.Outfit.Cleaner;
                    cloth = new Color(0.88f, 0.48f, 0.42f); hair = day ? "Hair_SimpleParted" : "Hair_Long";
                    hairCol = day ? Palette.HairGrey : Palette.Hair; height = 1.6f;
                    break;
                case AmbientKind.Porter:
                    npcName = day ? "Kofi" : "Dennis"; role = L.T("porter"); female = false;
                    skin = day ? Palette.Skin[2] : Palette.Skin[0]; outfit = CharacterFactory.Outfit.Porter;
                    cloth = new Color(0.48f, 0.18f, 0.24f); hair = "Hair_Buzzed";
                    hairCol = day ? Palette.Hair : Palette.HairGrey; height = 1.8f;
                    break;
                case AmbientKind.SiteManager:
                    npcName = "Yvonne"; role = L.T("night site manager"); female = true;
                    skin = Palette.Skin[2]; outfit = CharacterFactory.Outfit.Physio;
                    cloth = new Color(0.14f, 0.2f, 0.36f); hair = "Hair_Buns"; hairCol = Palette.Hair; height = 1.68f;
                    break;
                case AmbientKind.Physio:
                    npcName = "Tom"; role = L.T("physiotherapist"); female = false;
                    skin = Palette.Skin[3]; outfit = CharacterFactory.Outfit.Physio;
                    cloth = new Color(0.18f, 0.56f, 0.74f); hair = "Hair_SimpleParted"; hairCol = new Color(0.45f, 0.3f, 0.18f); height = 1.8f;
                    break;
                case AmbientKind.Doctor:
                    npcName = "Dr. Kemal"; role = L.T("doctor on call"); female = false;
                    skin = Palette.Skin[2]; outfit = CharacterFactory.Outfit.Doctor;
                    cloth = new Color(0.93f, 0.95f, 0.97f); hair = "Hair_SimpleParted"; hairCol = Palette.Hair; height = 1.8f;
                    break;
                case AmbientKind.SitNurse:
                    npcName = "Ilse"; role = L.T("rapid response nurse"); female = true;
                    skin = Palette.Skin[0]; outfit = CharacterFactory.Outfit.Scrubs;
                    cloth = new Color(0.13f, 0.2f, 0.42f); hair = "Hair_Buns"; hairCol = new Color(0.62f, 0.42f, 0.2f); height = 1.7f;
                    break;
                case AmbientKind.IcDoctor:
                    npcName = "Dr. Visser"; role = L.T("ICU doctor"); female = false;
                    skin = Palette.Skin[1]; outfit = CharacterFactory.Outfit.Scrubs;
                    cloth = new Color(0.24f, 0.5f, 0.42f); hair = "Hair_Buzzed"; hairCol = Palette.HairGrey; height = 1.85f;
                    break;
                case AmbientKind.Colleague:
                    npcName = "Ruben"; role = L.T("nurse from ward 4A"); female = false;
                    skin = Palette.Skin[3]; outfit = CharacterFactory.Outfit.Scrubs;
                    cloth = new Color(0.5f, 0.36f, 0.66f); hair = "Hair_SimpleParted"; hairCol = Palette.Hair; height = 1.78f;
                    break;
                default:
                    npcName = "Noor"; role = L.T("pharmacist"); female = true;
                    skin = Palette.Skin[1]; outfit = CharacterFactory.Outfit.Doctor;
                    cloth = new Color(0.74f, 0.83f, 0.94f); hair = "Hair_Long"; hairCol = Palette.Hair; height = 1.64f;
                    break;
            }
            var ch = CharacterFactory.Create(transform, female, skin, outfit, cloth, hair, hairCol, height);
            body = ch.transform;
            anim = CharacterAnimator.Attach(ch);
            anim?.Play("Idle_Loop", 0.01f, seed);
            shoulderL = FindDeep(body, "ShoulderL"); shoulderR = FindDeep(body, "ShoulderR");
            elbowL = FindDeep(body, "ElbowL"); elbowR = FindDeep(body, "ElbowR");
            handL = elbowL ? elbowL.Find("Hand") : null;
            handR = elbowR ? elbowR.Find("Hand") : null;

            front = new GameObject("Front").transform;
            front.SetParent(transform, false);

            switch (k)
            {
                case AmbientKind.Cleaner: BuildTrolley(); BuildMop(); BuildSign(); break;
                case AmbientKind.Porter: BuildWheelchair(); BuildCoolBox(); break;
                case AmbientKind.SiteManager: BuildClipboard(); break;
                case AmbientKind.Physio: BuildZimmer(); BuildClipboard(); break;
                case AmbientKind.Pharmacist: BuildBasket(); break;
                case AmbientKind.Doctor: BuildClipboard(); break;
            }

            var talk = SimpleInteractable.Make(transform, "Talk", transform.position + Vector3.up * 1.3f, Prompt, OnTalk, 1.9f);
            talk.transform.localPosition = new Vector3(0, 1.3f, 0);
            gameObject.SetActive(false);
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r) return r;
            }
            return null;
        }

        static void NoShadow(GameObject go) { var r = go.GetComponent<Renderer>(); if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        void BuildTrolley()
        {
            trolley = new GameObject("Cleaning trolley").transform;
            trolley.SetParent(transform, false);
            trolley.localPosition = new Vector3(0, 0, 0.42f);
            var t = trolley;
            Color frame = new Color(0.35f, 0.45f, 0.62f), plastic = new Color(0.26f, 0.32f, 0.44f);
            Build.Cyl(t, new Vector3(0, 0.95f, 0), new Vector3(0.03f, 0.25f, 0.03f), Palette.Metal, new Vector3(0, 0, 90));    // handle bar
            Build.Box(t, new Vector3(-0.24f, 0.55f, 0.03f), new Vector3(0.035f, 0.82f, 0.035f), frame);
            Build.Box(t, new Vector3(0.24f, 0.55f, 0.03f), new Vector3(0.035f, 0.82f, 0.035f), frame);
            Build.Box(t, new Vector3(0, 0.15f, 0.42f), new Vector3(0.56f, 0.06f, 0.82f), plastic, default, 0.4f);              // deck
            Build.Box(t, new Vector3(0, 0.7f, 0.2f), new Vector3(0.52f, 0.03f, 0.36f), frame, default, 0.4f);                  // top shelf
            foreach (var x in new[] { -0.24f, 0.24f })
            foreach (var z in new[] { 0.08f, 0.78f })
                Build.Cyl(t, new Vector3(x, 0.055f, z), new Vector3(0.1f, 0.025f, 0.1f), Palette.Shadow, new Vector3(0, 0, 90));
            // mop bucket with wringer, two small buckets, spray bottles and cloths
            Build.Cyl(t, new Vector3(0.02f, 0.33f, 0.6f), new Vector3(0.36f, 0.14f, 0.36f), new Color(1f, 0.82f, 0.2f));
            Build.Cyl(t, new Vector3(0.02f, 0.47f, 0.6f), new Vector3(0.32f, 0.005f, 0.32f), new Color(0.55f, 0.7f, 0.85f));   // water
            Build.Box(t, new Vector3(0.02f, 0.53f, 0.5f), new Vector3(0.2f, 0.12f, 0.12f), new Color(0.3f, 0.32f, 0.36f));
            Build.Cyl(t, new Vector3(-0.13f, 0.27f, 0.2f), new Vector3(0.2f, 0.09f, 0.2f), Palette.Critical);
            Build.Cyl(t, new Vector3(0.13f, 0.27f, 0.2f), new Vector3(0.2f, 0.09f, 0.2f), new Color(0.3f, 0.55f, 0.95f));
            Build.Pill(t, new Vector3(-0.16f, 0.8f, 0.2f), new Vector3(0.07f, 0.09f, 0.07f), new Color(0.35f, 0.8f, 0.5f));
            Build.Pill(t, new Vector3(-0.06f, 0.8f, 0.24f), new Vector3(0.07f, 0.09f, 0.07f), new Color(0.4f, 0.7f, 0.95f));
            Build.Box(t, new Vector3(0.12f, 0.74f, 0.18f), new Vector3(0.18f, 0.05f, 0.14f), new Color(0.95f, 0.6f, 0.7f));
            // bin bag on a hoop at the side
            Build.Cyl(t, new Vector3(0.36f, 0.75f, 0.42f), new Vector3(0.3f, 0.008f, 0.3f), frame);
            binBag = Build.Ball(t, new Vector3(0.36f, 0.5f, 0.42f), new Vector3(0.28f, 0.52f, 0.28f), new Color(0.08f, 0.08f, 0.1f), 0.8f).transform;
            // mop standing in the bucket
            trolleyMop = new GameObject("Mop (stowed)").transform;
            trolleyMop.SetParent(t, false);
            trolleyMop.localPosition = new Vector3(0.05f, 0.45f, 0.62f);
            trolleyMop.localEulerAngles = new Vector3(-8f, 0, 6f);
            Build.Cyl(trolleyMop, new Vector3(0, 0.55f, 0), new Vector3(0.025f, 0.55f, 0.025f), new Color(0.3f, 0.55f, 0.95f));
        }

        void BuildMop()
        {
            mop = new GameObject("Mop").transform;
            mop.SetParent(transform, false);
            mop.localPosition = new Vector3(0.05f, 0.9f, 0.3f);
            mop.localEulerAngles = new Vector3(-35f, 0, 0);
            Build.Cyl(mop, new Vector3(0, -0.55f, 0), new Vector3(0.025f, 0.55f, 0.025f), new Color(0.3f, 0.55f, 0.95f));
            var head = new GameObject("Head").transform;
            head.SetParent(mop, false);
            head.localPosition = new Vector3(0, -1.09f, 0);
            head.localEulerAngles = new Vector3(35f, 0, 0);
            Build.Box(head, new Vector3(0, 0.02f, 0), new Vector3(0.44f, 0.03f, 0.1f), new Color(0.3f, 0.55f, 0.95f));
            for (int i = 0; i < 6; i++)
                Build.Box(head, new Vector3(-0.19f + i * 0.076f, -0.005f, 0), new Vector3(0.06f, 0.025f, 0.14f), new Color(0.92f, 0.93f, 0.95f));
            foreach (Transform c in mop.GetComponentsInChildren<Transform>()) NoShadow(c.gameObject);
            mop.gameObject.SetActive(false);
        }

        void BuildSign()
        {
            sign = new GameObject("Wet floor sign").transform;
            sign.SetParent(dir.root, false);
            var yellow = new Color(1f, 0.83f, 0.12f);
            foreach (var s in new[] { -1f, 1f })
            {
                var leaf = new GameObject("Leaf").transform;
                leaf.SetParent(sign, false);
                leaf.localPosition = new Vector3(0, 0.62f, 0);
                leaf.localEulerAngles = new Vector3(s * 13f, 0, 0);
                Build.Box(leaf, new Vector3(0, -0.31f, 0), new Vector3(0.32f, 0.62f, 0.02f), yellow, default, 0.55f);
                float z = s * -0.013f;
                Build.Box(leaf, new Vector3(0, -0.06f, z), new Vector3(0.3f, 0.04f, 0.01f), Palette.Black);
                Build.Box(leaf, new Vector3(0, -0.3f, z), new Vector3(0.13f, 0.13f, 0.01f), Palette.Black, new Vector3(0, 0, 45));
                Build.Box(leaf, new Vector3(0, -0.3f, z * 1.4f), new Vector3(0.1f, 0.1f, 0.01f), yellow, new Vector3(0, 0, 45));
                Build.Box(leaf, new Vector3(0, -0.29f, z * 1.8f), new Vector3(0.018f, 0.05f, 0.01f), Palette.Black);
                Build.Box(leaf, new Vector3(0, -0.335f, z * 1.8f), new Vector3(0.018f, 0.018f, 0.01f), Palette.Black);
            }
            Build.Cyl(sign, new Vector3(0, 0.63f, 0), new Vector3(0.05f, 0.02f, 0.05f), yellow);
            sign.gameObject.SetActive(false);
        }

        void BuildWheelchair()
        {
            wheelchair = new GameObject("Wheelchair").transform;
            wheelchair.SetParent(transform, false);
            wheelchair.localPosition = new Vector3(0, 0, 0.42f);
            var t = wheelchair;
            Color frame = new Color(0.62f, 0.66f, 0.72f), seat = new Color(0.12f, 0.32f, 0.55f), tyre = new Color(0.1f, 0.1f, 0.12f);
            foreach (var x in new[] { -0.22f, 0.22f })
            {
                Build.Cyl(t, new Vector3(x, 0.95f, 0.02f), new Vector3(0.035f, 0.05f, 0.035f), tyre, new Vector3(90, 0, 0));      // grips
                Build.Cyl(t, new Vector3(x, 0.68f, 0.1f), new Vector3(0.025f, 0.3f, 0.025f), frame, new Vector3(-10, 0, 0));       // back posts
                Build.Cyl(t, new Vector3(x * 1.18f, 0.3f, 0.32f), new Vector3(0.56f, 0.02f, 0.56f), tyre, new Vector3(0, 0, 90));  // big wheels
                Build.Cyl(t, new Vector3(x * 1.22f, 0.3f, 0.32f), new Vector3(0.46f, 0.005f, 0.46f), frame, new Vector3(0, 0, 90)); // push rims
                Build.Cyl(t, new Vector3(x * 0.95f, 0.07f, 0.72f), new Vector3(0.12f, 0.02f, 0.12f), tyre, new Vector3(0, 0, 90));  // casters
                Build.Box(t, new Vector3(x * 0.95f, 0.3f, 0.6f), new Vector3(0.025f, 0.45f, 0.025f), frame, new Vector3(25, 0, 0));
                Build.Box(t, new Vector3(x * 0.7f, 0.12f, 0.78f), new Vector3(0.14f, 0.015f, 0.1f), frame);                       // foot plates
                Build.Box(t, new Vector3(x * 1.05f, 0.62f, 0.38f), new Vector3(0.04f, 0.03f, 0.3f), seat);                        // arm rests
            }
            Build.Box(t, new Vector3(0, 0.5f, 0.38f), new Vector3(0.44f, 0.05f, 0.42f), seat, default, 0.35f);
            Build.Box(t, new Vector3(0, 0.74f, 0.13f), new Vector3(0.44f, 0.4f, 0.04f), seat, new Vector3(-10, 0, 0), 0.35f);
            Build.Box(t, new Vector3(0, 0.56f, 0.45f), new Vector3(0.36f, 0.05f, 0.25f), Palette.Linen);                          // folded blanket
            t.gameObject.SetActive(false);
        }

        void BuildCoolBox()
        {
            coolBox = new GameObject("Specimen box").transform;
            if (handR) { coolBox.SetParent(handR, false); coolBox.localPosition = new Vector3(0, -0.16f, 0.02f); }
            else { coolBox.SetParent(transform, false); coolBox.localPosition = new Vector3(0.3f, 0.55f, 0); }
            coolBox.localRotation = Quaternion.identity;
            var parentScale = coolBox.lossyScale.x > 0.01f ? 1f / coolBox.lossyScale.x : 1f;
            coolBox.localScale = Vector3.one * parentScale;
            Build.Box(coolBox, new Vector3(0, -0.12f, 0), new Vector3(0.18f, 0.22f, 0.34f), new Color(0.2f, 0.45f, 0.85f), default, 0.5f);
            Build.Box(coolBox, new Vector3(0, -0.005f, 0), new Vector3(0.19f, 0.03f, 0.35f), Palette.Linen);
            Build.Box(coolBox, new Vector3(0, 0.03f, 0), new Vector3(0.03f, 0.05f, 0.16f), Palette.Shadow);
            Build.Box(coolBox, new Vector3(0.092f, -0.12f, 0), new Vector3(0.01f, 0.08f, 0.12f), Palette.Critical);                 // biohazard label
            coolBox.gameObject.SetActive(false);
        }

        void BuildClipboard()
        {
            clipboard = new GameObject("Clipboard").transform;
            if (handL) { clipboard.SetParent(handL, false); clipboard.localPosition = new Vector3(0.06f, -0.05f, 0.06f); }
            else { clipboard.SetParent(transform, false); clipboard.localPosition = new Vector3(-0.2f, 1.0f, 0.3f); }
            clipboard.localRotation = Quaternion.Euler(35f, 0, 0);
            var parentScale = clipboard.lossyScale.x > 0.01f ? 1f / clipboard.lossyScale.x : 1f;
            clipboard.localScale = Vector3.one * parentScale;
            Build.Box(clipboard, Vector3.zero, new Vector3(0.22f, 0.012f, 0.3f), new Color(0.55f, 0.38f, 0.22f), default, 0.4f);
            Build.Box(clipboard, new Vector3(0, 0.008f, -0.01f), new Vector3(0.19f, 0.005f, 0.25f), Palette.Linen);
            Build.Box(clipboard, new Vector3(0, 0.014f, 0.13f), new Vector3(0.08f, 0.012f, 0.03f), Palette.Metal);
            clipboard.gameObject.SetActive(false);
        }

        void BuildZimmer()
        {
            zimmer = new GameObject("Walking frame").transform;
            zimmer.SetParent(transform, false);
            zimmer.localPosition = new Vector3(0, 0, 0.36f);
            var t = zimmer;
            Color al = new Color(0.78f, 0.8f, 0.85f), grip = new Color(0.25f, 0.27f, 0.3f);
            foreach (var x in new[] { -0.25f, 0.25f })
            {
                Build.Cyl(t, new Vector3(x, 0.4f, 0.02f), new Vector3(0.025f, 0.4f, 0.025f), al);
                Build.Cyl(t, new Vector3(x, 0.4f, 0.4f), new Vector3(0.025f, 0.4f, 0.025f), al);
                Build.Cyl(t, new Vector3(x, 0.8f, 0.2f), new Vector3(0.026f, 0.2f, 0.026f), al, new Vector3(90, 0, 0));
                Build.Cyl(t, new Vector3(x, 0.81f, 0.08f), new Vector3(0.04f, 0.07f, 0.04f), grip, new Vector3(90, 0, 0));
                Build.Cyl(t, new Vector3(x, 0.02f, 0.02f), new Vector3(0.05f, 0.02f, 0.05f), grip);
                Build.Cyl(t, new Vector3(x, 0.02f, 0.4f), new Vector3(0.05f, 0.02f, 0.05f), grip);
            }
            Build.Cyl(t, new Vector3(0, 0.62f, 0.4f), new Vector3(0.025f, 0.25f, 0.025f), al, new Vector3(0, 0, 90));
            t.gameObject.SetActive(false);
        }

        void BuildBasket()
        {
            basket = new GameObject("Pharmacy basket").transform;
            if (handR) { basket.SetParent(handR, false); basket.localPosition = new Vector3(0, -0.1f, 0.02f); }
            else { basket.SetParent(transform, false); basket.localPosition = new Vector3(0.3f, 0.55f, 0); }
            basket.localRotation = Quaternion.identity;
            var parentScale = basket.lossyScale.x > 0.01f ? 1f / basket.lossyScale.x : 1f;
            basket.localScale = Vector3.one * parentScale;
            var green = new Color(0.3f, 0.7f, 0.45f);
            Build.Box(basket, new Vector3(0, -0.12f, 0), new Vector3(0.2f, 0.14f, 0.32f), green, default, 0.4f);
            Build.Cyl(basket, new Vector3(0, 0.0f, 0), new Vector3(0.02f, 0.12f, 0.02f), green, new Vector3(90, 0, 0));
            Build.Box(basket, new Vector3(0.03f, -0.04f, 0.06f), new Vector3(0.08f, 0.06f, 0.1f), Palette.Linen);
            Build.Box(basket, new Vector3(-0.04f, -0.035f, -0.07f), new Vector3(0.07f, 0.08f, 0.07f), new Color(0.95f, 0.7f, 0.35f));
            basket.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ lifecycle

        void OnEnable()
        {
            if (!Door.Movers.Contains(transform)) Door.Movers.Add(transform);
            if (front && !Door.Movers.Contains(front)) Door.Movers.Add(front);
        }

        void OnDisable()
        {
            Door.Movers.Remove(transform);
            if (front) Door.Movers.Remove(front);
        }

        void OnDestroy()
        {
            if (sign) Destroy(sign.gameObject);
            if (trolley && trolley.parent != transform) Destroy(trolley.gameObject);
        }

        public void BeginVisit()
        {
            gameObject.SetActive(true);
            transform.localPosition = WardLayout.Outside;
            transform.localRotation = Quaternion.LookRotation(Vector3.left);
            node = NavGraph.N("outside");
            saidExcuse = false;
            blockedFor = 0f;
            talkTimer = 0f;
            faceTarget = null;
            StopAllCoroutines();
            HideCarried();
            StartCoroutine(VisitRoutine());
        }

        IEnumerator VisitRoutine()
        {
            switch (kind)
            {
                case AmbientKind.Cleaner: yield return CleanerVisit(); break;
                case AmbientKind.Porter: yield return PorterVisit(); break;
                case AmbientKind.SiteManager: yield return ManagerVisit(); break;
                case AmbientKind.Physio: yield return PhysioVisit(); break;
                case AmbientKind.Doctor: yield return DoctorVisit(); break;
                case AmbientKind.SitNurse:
                case AmbientKind.IcDoctor:
                case AmbientKind.Colleague: yield return EmergencyVisit(); break;
                default: yield return PharmacistVisit(); break;
            }
            yield return Route("outside", WardLayout.Outside);
            SetProps(Pose.Free, 0f);
            HideCarried();
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ visits

        IEnumerator CleanerVisit()
        {
            ResetTrolley();
            SetProps(Pose.Push, 1.3f);
            yield return Route("c12", new Vector3(8.7f, 0, 2.95f));
            yield return Face(new Vector3(0, 0, 2.95f));
            // park the trolley where it stands
            trolley.SetParent(dir.root, true);
            SetProps(Pose.Free, 0f);
            // wet floor sign at the far side of the stretch to be mopped
            yield return WalkTo(new Vector3(5.4f, 0, 2.95f));
            yield return Face(new Vector3(5.4f, 0, 4f));
            yield return Wait(0.5f);
            sign.localPosition = new Vector3(5.4f, 0, 3.45f);
            sign.localRotation = Quaternion.Euler(0, 20f, 0);
            sign.gameObject.SetActive(true);
            yield return Pop(sign, true);
            // mop two lanes: west along the south side, back east along the north side
            trolleyMop.gameObject.SetActive(false);
            mop.gameObject.SetActive(true);
            yield return WalkTo(new Vector3(6.4f, 0, 2.15f));
            SetProps(Pose.Mop, 1.0f);
            yield return WalkTo(new Vector3(1.4f, 0, 2.15f), 0.42f, true);
            yield return WalkTo(new Vector3(1.4f, 0, 2.95f), 0.42f, true);
            yield return WalkTo(new Vector3(6.2f, 0, 2.95f), 0.42f, true);
            SetProps(Pose.Free, 0f);
            mop.gameObject.SetActive(false);
            trolleyMop.gameObject.SetActive(true);
            // the sign stays a while for the floor to dry; she takes it on her way out
            yield return Wait(2.5f);
            yield return WalkTo(new Vector3(5.4f, 0, 2.95f));
            yield return Face(new Vector3(5.4f, 0, 4f));
            yield return Pop(sign, false);
            sign.gameObject.SetActive(false);
            // back to the trolley handle
            var handle = trolley.localPosition - trolley.localRotation * Vector3.forward * 0.42f;
            yield return WalkTo(new Vector3(handle.x, 0, handle.z));
            yield return Face(handle + trolley.localRotation * Vector3.forward * 2f);
            transform.localRotation = Quaternion.LookRotation(trolley.localRotation * Vector3.forward);
            ResetTrolley();
            SetProps(Pose.Push, 1.3f);
            node = NearestNode(transform.localPosition);
            // sluice: empty the bins
            yield return Route("sluIn", new Vector3(7.8f, 0, 7.0f));
            yield return Face(new Vector3(9.5f, 0, 7.0f));
            yield return Wait(1.2f);
            binBag.localScale = new Vector3(0.28f, 0.2f, 0.28f);
            yield return Wait(2.5f);
            binBag.GetComponent<Renderer>().sharedMaterial = Mats.Get(new Color(0.9f, 0.92f, 0.95f), 0.7f);
            binBag.localScale = new Vector3(0.28f, 0.45f, 0.28f);
            yield return Wait(1f);
        }

        void ResetTrolley()
        {
            if (!trolley) return;
            trolley.SetParent(transform, false);
            trolley.localPosition = new Vector3(0, 0, 0.42f);
            trolley.localRotation = Quaternion.identity;
            trolleyMop.gameObject.SetActive(true);
            if (binBag)
            {
                binBag.GetComponent<Renderer>().sharedMaterial = Mats.Get(new Color(0.08f, 0.08f, 0.1f), 0.8f);
                binBag.localScale = new Vector3(0.28f, 0.52f, 0.28f);
            }
        }

        IEnumerator PorterVisit()
        {
            bool chair = Random.value < 0.55f;
            wheelchair.gameObject.SetActive(chair);
            coolBox.gameObject.SetActive(!chair);
            SetProps(chair ? Pose.Push : Pose.Free, chair ? 1.15f : 0f);
            yield return Route("c8", new Vector3(1.0f, 0, 2.45f));
            yield return Face(new Vector3(0.6f, 0, 0f));
            yield return TalkFor(4.5f);
            yield return Wait(0.6f);
        }

        IEnumerator ManagerVisit()
        {
            clipboard.gameObject.SetActive(true);
            SetProps(Pose.Clipboard, 0f);
            yield return Route("c7", new Vector3(-0.5f, 0, 1.75f));
            yield return Face(new Vector3(-0.5f, 0, 0f));
            yield return TalkFor(6f);
            yield return Route("arch", new Vector3(-4.6f, 0, 4.3f));
            yield return Face(new Vector3(-6.4f, 0, 7.2f));
            yield return Wait(3f);
        }

        IEnumerator PhysioVisit()
        {
            zimmer.gameObject.SetActive(true);
            clipboard.gameObject.SetActive(false);
            SetProps(Pose.PushLow, 0.75f);
            var p = PickPhysioPatient();
            if (p != null)
            {
                var slot = WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, WardLayout.Beds.Length - 1)];
                yield return Route(slot.approach, NavGraph.Nodes[NavGraph.N(slot.approach)]);
                yield return Face(slot.pos);
                yield return TalkFor(8f);
                yield return Wait(1f);
            }
            else yield return Route("c4", new Vector3(-6f, 0, 2.4f));
        }

        Patient PickPhysioPatient()
        {
            Patient best = null;
            foreach (var p in sim.patients)
            {
                if (!p.Active || p.bedIndex < 0) continue;
                if (p.condition == Condition.HipDelirium) return p;
                if (best == null && (p.condition == Condition.COPD || p.condition == Condition.HeartFailure)) best = p;
            }
            return best;
        }

        /// <summary>The patient Dr. Kemal is standing with right now (ShiftSim waits for this before the review lands).</summary>
        public Patient atPatient;

        IEnumerator DoctorVisit()
        {
            clipboard.gameObject.SetActive(true);
            SetProps(Pose.Clipboard, 0f);
            Patient last = null;
            for (int guard = 0; guard < 8; guard++)
            {
                var p = dir.NextDoctorPatient();
                if (p == null || (last != null && p.doctorArrivesAt - sim.minute > 15f)) break;
                last = p;
                var slot = WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, WardLayout.Beds.Length - 1)];
                bool rush = p.rapidResponse;
                if (rush) Say(L.F("Rapid response! Which bed - {0}?", Title(p)), Palette.Critical);
                yield return RouteFast(slot.approach, NavGraph.Nodes[NavGraph.N(slot.approach)], rush ? 2.7f : 0f);
                yield return Face(slot.pos);
                atPatient = p;
                Say(rush ? L.T("I'm here. Oxygen on, let's get a line in.") : L.F("Hello {0}, I'm Dr. Kemal. Let's have a look at you.", Title(p)), rush ? Palette.Critical : Palette.Cyan);
                talkingAnim = true;
                // examine until the sim has the review (it waits for him), with a safety cap
                float t = 0f;
                while (p.Active && !(p.planPrescribed && (!p.rapidResponse || p.treated)) && t < 60f)
                {
                    if (Pace > 0f) t += Time.deltaTime;
                    yield return null;
                }
                yield return Wait(2.5f);
                talkingAnim = false;
                atPatient = null;
            }
            atPatient = null;
            // write it up at the station, then on to the next ward
            yield return Route("c7", new Vector3(-0.9f, 0, 1.75f));
            yield return Face(new Vector3(-0.9f, 0, 0f));
            yield return TalkFor(3f);
            Say(NextLine(), Palette.Calm);
        }

        // ------------------------------------------------------------------ emergency call to a bed

        [System.NonSerialized] public Patient emergencyPatient;
        [System.NonSerialized] public bool arrestCall;
        int emergencySpot;
        bool cpr;

        public void BeginEmergency(Patient p, int spot, bool arrest)
        {
            emergencyPatient = p;
            emergencySpot = spot;
            arrestCall = arrest;
            cpr = false;
            BeginVisit();
        }

        bool EmergencyGoesOn(Patient p, float since)
        {
            if (p == null) return false;
            if (arrestCall) return p.inArrest || sim.minute - since < 4f;   // a short aftermath, then back to their own wards
            if (!p.Active) return false;
            if (kind == AmbientKind.Colleague) return p.teleLevel == 2 && !p.teleAcked && sim.minute - since < 25f;
            return (p.rapidResponse && !p.treated) || sim.minute - since < 12f;
        }

        IEnumerator EmergencyVisit()
        {
            var p = emergencyPatient;
            if (p == null || p.bedIndex < 0) yield break;
            int bi = Mathf.Clamp(p.bedIndex, 0, WardLayout.Beds.Length - 1);
            var slot = WardLayout.Beds[bi];
            var head = WardLayout.BedPanels[Mathf.Clamp(bi, 0, WardLayout.BedPanels.Length - 1)].pos;
            head.y = 0f;
            var axis = head - slot.pos; axis.y = 0f; axis.Normalize();        // towards the head of the bed
            var side = new Vector3(axis.z, 0f, -axis.x);
            float sgn = emergencySpot == 1 ? -1f : 1f;
            var foot = slot.pos - axis * 1.45f;
            var corner = foot + side * sgn * 0.95f;
            var spot = emergencySpot == 2 ? foot + side * 0.15f : slot.pos + side * sgn * 0.95f + axis * 0.2f;
            var chest = slot.pos + axis * 0.35f;

            bool colleagueAlarm = kind == AmbientKind.Colleague && !arrestCall;
            if (arrestCall && p.inArrest)
            {
                // the arrest call plays out behind the dilemma: when it closes, the team is already working at the bed
                transform.localPosition = spot;
                var look = chest - spot; look.y = 0f;
                if (look.sqrMagnitude > 0.001f) transform.localRotation = Quaternion.LookRotation(look.normalized);
                node = NavGraph.N(slot.approach);
                faceTarget = chest;
            }
            else
            {
                yield return RouteFast(slot.approach, NavGraph.Nodes[NavGraph.N(slot.approach)], colleagueAlarm ? 2.0f : 2.8f);
                if (!arrestCall && !p.Active) { emergencyPatient = null; yield break; }
                if (emergencySpot != 2) yield return WalkTo(corner, 1.8f);
                yield return WalkTo(spot, 1.5f);
                yield return Face(chest);
            }
            float since = sim.minute;

            if (arrestCall) Say(ArrestLine(), Palette.Critical);
            else if (colleagueAlarm) Say(L.F("Bed {0} was alarming red - I'll stay with {1} until one of you gets here.", p.bedIndex + 1, Title(p)), Palette.High);
            else if (kind == AmbientKind.SitNurse) Say(L.F("Rapid response team. What's going on with {0}?", Title(p)), Palette.Critical);
            else Say(L.T("Let's get a blood gas and a second line. Can someone grab the notes?"), Palette.Critical);

            float t = 0f;
            while (EmergencyGoesOn(p, since) && t < 300f)
            {
                if (arrestCall && !colleagueAlarm && emergencySpot == 0 && p.inArrest) cpr = true; else cpr = false;
                if (arrestCall && kind == AmbientKind.Colleague) since = Mathf.Min(since, sim.minute);   // stays for the whole call
                talkingAnim = !cpr && (Mathf.Repeat(t, 9f) < 3.5f);
                if (Pace > 0f) t += Time.deltaTime;
                yield return null;
            }
            cpr = false;
            talkingAnim = false;
            yield return Wait(2f);
            if (p.dead) { if (emergencySpot == 0) Say(L.T("We stop here. Thank you, everyone."), Palette.TextDim); }
            else if (colleagueAlarm) Say(p.teleAcked ? L.T("Your colleague's here. Back to 4A - shout if you need me.") : L.T("I have to get back to 4A. Someone from your team needs to look at this."), Palette.TextDim);
            else if (emergencySpot == 0) Say(arrestCall ? L.T("Okay. We'll debrief later - you did well.") : L.T("Stable for now. Call us again if the score climbs."), Palette.Good);
            emergencyPatient = null;
            arrestCall = false;
            if (emergencySpot != 2) yield return WalkTo(corner);
            yield return WalkTo(foot);
            yield return WalkTo(NavGraph.Nodes[NavGraph.N(slot.approach)]);
        }

        string ArrestLine()
        {
            switch (kind)
            {
                case AmbientKind.SitNurse: return L.T("Starting compressions! Get the crash trolley!");
                case AmbientKind.IcDoctor: return L.T("Pads on, rhythm check. Everyone clear!");
                default: return L.T("I'll take the airway. Bag and mask!");
            }
        }

        IEnumerator RouteFast(string toNode, Vector3 final, float speed)
        {
            int to = NavGraph.N(toNode);
            var pts = NavGraph.Path(node, to);
            pts.Add(final);
            node = to;
            for (int i = 0; i < pts.Count; i++) yield return WalkTo(pts[i], speed);
        }

        IEnumerator PharmacistVisit()
        {
            basket.gameObject.SetActive(true);
            SetProps(Pose.Free, 0f);
            yield return Route("medIn", new Vector3(3.9f, 0, 7.6f));
            yield return Face(new Vector3(3.9f, 0, 10f));
            yield return Wait(6f);
            yield return Route("c7", new Vector3(1.4f, 0, 1.75f));
            yield return Face(new Vector3(1.4f, 0, 0f));
            yield return TalkFor(4f);
        }

        void SetProps(Pose p, float r)
        {
            pose = p;
            reach = r;
            if (front) front.localPosition = new Vector3(0, 0, r);
        }

        void HideCarried()
        {
            foreach (var t in new[] { wheelchair, coolBox, clipboard, zimmer, basket })
                if (t) t.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ movement helpers

        float Pace => dir ? dir.Pace : 0f;

        static int NearestNode(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < NavGraph.Nodes.Count; i++)
            {
                var d = NavGraph.Nodes[i] - p; d.y = 0;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = i; }
            }
            return best;
        }

        IEnumerator Route(string toNode, Vector3 final)
        {
            int to = NavGraph.N(toNode);
            var pts = NavGraph.Path(node, to);
            pts.Add(final);
            node = to;
            for (int i = 0; i < pts.Count; i++) yield return WalkTo(pts[i]);
        }

        IEnumerator WalkTo(Vector3 target, float speedOverride = 0f, bool mopping = false)
        {
            faceTarget = null;
            float stamp = 0f;
            float walked = 0f;
            int guard = 0;
            while (true)
            {
                var pos = transform.localPosition;
                var to = target - pos; to.y = 0;
                float dist = to.magnitude;
                if (dist < 0.05f) break;
                float pace = Pace;
                var fwd = to / dist;
                if (talkTimer > 0f || pace <= 0f) { moving = false; yield return null; continue; }
                if (PlayerAhead(fwd))
                {
                    blockedFor += Time.deltaTime;
                    if (blockedFor > 2.5f && !saidExcuse)
                    {
                        saidExcuse = true;
                        Say(Excuse(), Palette.TextDim);
                    }
                    if (blockedFor < 9f) { moving = false; FaceDir(fwd, 6f); yield return null; continue; }
                }
                else blockedFor = 0f;

                float speed = (speedOverride > 0f ? speedOverride : (reach > 0.5f ? 1.15f : 1.35f)) * pace;
                walkSpeed = speed;
                var step = Vector3.ClampMagnitude(to, speed * Time.deltaTime);
                transform.localPosition = pos + step;
                walked += step.magnitude;
                FaceDir(fwd, 7f);
                moving = true;
                if (mopping && mop)
                {
                    stamp += step.magnitude;
                    if (stamp > 0.55f)
                    {
                        stamp = 0f;
                        var head = mop.TransformPoint(new Vector3(0, -1.09f, 0));
                        var local = dir.root.InverseTransformPoint(head);
                        dir.AddWet(local, transform.localEulerAngles.y + Random.Range(-20f, 20f));
                    }
                }
                if (++guard > 100000) break;
                yield return null;
            }
            moving = false;
        }

        void FaceDir(Vector3 d, float rate)
        {
            d.y = 0;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * rate);
        }

        IEnumerator Face(Vector3 localPoint)
        {
            faceTarget = localPoint;
            float t = 0f;
            while (t < 0.6f)
            {
                if (Pace > 0f) t += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (talkTimer <= 0f) t += Time.deltaTime * Pace;
                yield return null;
            }
        }

        IEnumerator TalkFor(float seconds)
        {
            talkingAnim = true;
            yield return Wait(seconds);
            talkingAnim = false;
        }

        IEnumerator Pop(Transform t, bool show)
        {
            float u = 0f;
            while (u < 1f)
            {
                u += Time.deltaTime * 3f * Mathf.Max(0.3f, Pace);
                float e = show ? UIKit.Ease(Mathf.Clamp01(u)) : 1f - UIKit.Ease(Mathf.Clamp01(u));
                t.localScale = Vector3.one * Mathf.Max(0.001f, e);
                yield return null;
            }
            t.localScale = show ? Vector3.one : Vector3.one * 0.001f;
        }

        bool PlayerAhead(Vector3 fwd)
        {
            var pl = PlayerTransform();
            if (!pl) return false;
            var rel = dir.root.InverseTransformPoint(pl.position) - transform.localPosition;
            rel.y = 0;
            float along = Vector3.Dot(rel, fwd);
            if (along < 0f || along > reach + 0.8f) return false;
            return (rel - fwd * along).magnitude < 0.55f;
        }

        static Transform PlayerTransform()
        {
            var gb = GameBootstrap.Instance;
            return gb && gb.Player ? gb.Player.transform : null;
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (talkTimer > 0f) talkTimer -= Time.deltaTime;
            var pl = PlayerTransform();
            bool standing = !moving;
            if (standing)
            {
                Vector3? look = faceTarget;
                if (talkTimer > 0f && pl) look = dir.root.InverseTransformPoint(pl.position);
                if (look.HasValue) FaceDir(look.Value - transform.localPosition, 5f);
            }
            if (!anim) return;
            float pace = Pace;
            Vector3 eye = pl ? pl.position + Vector3.up * 1.45f : Vector3.zero;
            anim.lookAt = pl && (eye - transform.position).sqrMagnitude < 7f && (standing || (eye - transform.position).sqrMagnitude < 3f) ? eye : (Vector3?)null;
            if (moving) { anim.Play("Walk_Loop"); anim.speed = walkSpeed / 1.35f; }
            else if (talkTimer > 0f || (talkingAnim && pace > 0f)) { anim.Play("Idle_Talking_Loop"); anim.speed = 1f; }
            else { anim.Play("Idle_Loop"); anim.speed = pace > 0f ? 1f : 0.3f; }
        }

        void LateUpdate()
        {
            if (!shoulderL || !shoulderR || !elbowL || !elbowR) return;
            float t = Time.time + seed;
            bool talkingNow = talkTimer > 0f || (talkingAnim && !moving);
            if (body)
            {
                if (cpr && !moving)
                {
                    // chest compressions, about 110 a minute
                    float c = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 1.83f));
                    body.localPosition = new Vector3(0f, -0.06f * c, 0f);
                    body.localRotation = Quaternion.Euler(28f + 6f * c, 0f, 0f);
                    shoulderL.localRotation = Quaternion.Euler(-62f, 0, 10f);
                    shoulderR.localRotation = Quaternion.Euler(-62f, 0, -10f);
                    elbowL.localRotation = Quaternion.Euler(-4f, 0, 0);
                    elbowR.localRotation = Quaternion.Euler(-4f, 0, 0);
                    return;
                }
                if (body.localPosition != Vector3.zero || body.localRotation != Quaternion.identity)
                {
                    body.localPosition = Vector3.zero;
                    body.localRotation = Quaternion.identity;
                }
            }
            switch (pose)
            {
                case Pose.Push:
                    shoulderL.localRotation = Quaternion.Euler(-68f, 0, 3f);
                    shoulderR.localRotation = Quaternion.Euler(-68f, 0, -3f);
                    elbowL.localRotation = Quaternion.Euler(-24f, 0, 0);
                    elbowR.localRotation = Quaternion.Euler(-24f, 0, 0);
                    break;
                case Pose.PushLow:
                    if (talkingNow) break;
                    shoulderL.localRotation = Quaternion.Euler(-44f, 0, 2f);
                    shoulderR.localRotation = Quaternion.Euler(-44f, 0, -2f);
                    elbowL.localRotation = Quaternion.Euler(-28f, 0, 0);
                    elbowR.localRotation = Quaternion.Euler(-28f, 0, 0);
                    break;
                case Pose.Mop:
                {
                    float sway = Mathf.Sin(t * 2.6f);
                    shoulderL.localRotation = Quaternion.Euler(-58f + sway * 6f, 10f, 8f);
                    shoulderR.localRotation = Quaternion.Euler(-36f - sway * 6f, -10f, -6f);
                    elbowL.localRotation = Quaternion.Euler(-30f, 0, 0);
                    elbowR.localRotation = Quaternion.Euler(-38f, 0, 0);
                    if (mop) mop.localRotation = Quaternion.Euler(-35f, sway * 28f, 0);
                    break;
                }
                case Pose.Clipboard:
                    if (talkingNow) break;
                    shoulderL.localRotation = Quaternion.Euler(-18f, 8f, -4f);
                    elbowL.localRotation = Quaternion.Euler(-78f, 0, 0);
                    break;
            }
            if (kind == AmbientKind.Physio && zimmer && zimmer.gameObject.activeSelf)
                zimmer.localPosition = new Vector3(0, 0, moving ? 0.36f + Mathf.Max(0f, Mathf.Sin(t * 3f)) * 0.04f : 0.36f);
        }

        // ------------------------------------------------------------------ talking

        string Prompt() => L.F("Talk to {0} ({1})", npcName, role);

        void OnTalk()
        {
            talkTimer = 3.5f;
            string hint = null;
            // hints are not every time, and not twice in quick succession
            if (sim != null && sim.minute - lastHintMinute > 20f && Random.value < 0.6f) hint = Hint();
            if (hint != null)
            {
                lastHintMinute = sim.minute;
                Say(hint, Palette.Cyan);
            }
            else Say(NextLine(), Palette.Calm);
        }

        void Say(string line, Color c)
        {
            dir.toast?.Invoke($"{npcName}: \"{line}\"", c);
        }

        string NextLine()
        {
            var lines = Lines();
            if (lines.Length == 0) return L.T("Evening!");
            string s = lines[lineIdx % lines.Length];
            lineIdx++;
            return L.T(s);
        }

        string[] Lines()
        {
            bool day = AmbientNpcs.DayMode;
            switch (kind)
            {
                case AmbientKind.Cleaner:
                    return day ? new[]
                    {
                        "Morning rush, eh? I'll keep out from under your feet.",
                        "Mind the wet floor, love. I've just done that bit.",
                        "Visitors walk in half the car park. I'll be mopping till lunch.",
                        "Your sluice is the tidiest on this floor. Don't tell the others.",
                        "Bins first, then the floors. Same as every day for twenty years.",
                    } : new[]
                    {
                        "Quiet tonight? Don't say the Q word.",
                        "Mind the wet floor, love. I've just done that bit.",
                        "Third ward tonight. Your sluice is the tidiest, don't tell the others.",
                        "If there's a coffee cup on the station, it's not mine.",
                        "I'll do the bins and be out of your way.",
                        "Nights are when you hear the building breathe. Spooky, but nice.",
                    };
                case AmbientKind.Porter:
                    return new[]
                    {
                        "Wheelchair number six. The others have gone walkabout again.",
                        "ED is heaving. Brace yourselves.",
                        "Anything for the lab? I'm heading that way.",
                        "Fourteen thousand steps already and the shift's not half done.",
                        "Lifts are slow again, so I took the stairs. Twice.",
                        "If you need a patient moved, bleep me. I'm quick.",
                    };
                case AmbientKind.SiteManager:
                    return new[]
                    {
                        "How's 4B holding up? I've got two waiting in ED for beds.",
                        "Shout if you're drowning. I can't promise a float nurse, but I'll try.",
                        "Make sure everyone takes their break. I mean it.",
                        "The whole hospital is full tonight. You're doing fine.",
                        "If you need a doctor and the bleep is silent, call me.",
                    };
                case AmbientKind.Physio:
                    return new[]
                    {
                        "Little and often. A few steps a day make all the difference.",
                        "I'll leave an exercise sheet by the bed.",
                        "Getting people moving is the best medicine we have.",
                        "Chair for meals if they can. Lungs love sitting up.",
                    };
                case AmbientKind.Doctor:
                    return new[]
                    {
                        "Nine wards and one of me. Call me early, not late.",
                        "Good SBAR. That makes my life so much easier.",
                        "Fresh obs before you bleep me, please. It saves us both time.",
                        "If anything changes, ring me straight away.",
                        "I've written it all in the notes. Off to 6A now.",
                    };
                case AmbientKind.SitNurse:
                case AmbientKind.IcDoctor:
                    return new[]
                    {
                        "Call us early. We'd rather come for nothing than come too late.",
                        "A good SBAR on the phone saves us minutes.",
                        "Fresh obs every 15 minutes for now, please.",
                    };
                case AmbientKind.Colleague:
                    return new[]
                    {
                        "4A is quiet for once, so I came over.",
                        "Your monitor was screaming. I couldn't just walk past.",
                    };
                default:
                    return new[]
                    {
                        "I'm going through the drug charts. Any queries, shout.",
                        "Right patient, right drug, right dose, right route, right time.",
                        "Your controlled drugs book looks spotless.",
                        "Antibiotic doses are all on time today. Nice work.",
                    };
            }
        }

        static string Title(Patient p) => (p.female ? L.T("Mrs. ") : L.T("Mr. ")) + p.shortName;

        /// <summary>A small, useful observation built from the real sim state (null if nothing to say).</summary>
        string Hint()
        {
            if (sim == null) return null;
            var found = new List<string>();
            foreach (var p in sim.patients)
            {
                if (!p.Active) continue;
                string room = WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, WardLayout.Beds.Length - 1)].room;
                bool restless = p.condition == Condition.HipDelirium && (p.comfort < 40f || p.callBell) && !p.sitter && !p.sedated;
                bool lay = kind == AmbientKind.Cleaner || kind == AmbientKind.Porter || kind == AmbientKind.SiteManager;
                if (lay && restless)
                    found.Add(p.female ? L.F("{0} asked me twice where her husband is. She keeps trying to get out of bed.", Title(p)) : L.F("{0} asked me twice where his wife is. He keeps trying to get out of bed.", Title(p)));
                if (lay && p.callBell && sim.minute - p.callBellSince > 6f)
                    found.Add(L.F("The bell in {0} has been going a while. I think it's {1}.", L.T(room), Title(p)));
                if ((kind == AmbientKind.Cleaner || kind == AmbientKind.Porter) && p.severity > 0.62f && p.ObsAge(sim.minute) > 90f)
                    found.Add(L.F("{0} looked ever so grey when I went past. Breathing fast, too.", Title(p)));
                if (lay && p.condition == Condition.Palliative && p.comfort < 40f)
                    found.Add(p.female ? L.F("{0} seemed uncomfortable. Moaning a bit, poor love.", Title(p)) : L.F("{0} seemed uncomfortable. Moaning a bit, poor man.", Title(p)));
                if (kind == AmbientKind.SiteManager)
                {
                    if (p.hasObs && p.observedNews >= 5 && !p.doctorRequested)
                        found.Add(L.F("My dashboard says {0} scored NEWS {1}. Has a doctor been called?", Title(p), p.observedNews));
                    if (p.ObsStale(sim.minute) && p.severity > 0.4f)
                        found.Add(L.F("{0}'s obs are overdue on my screen. Worth a look.", Title(p)));
                }
                if (kind == AmbientKind.Physio)
                {
                    if (p.condition == Condition.HipDelirium)
                        found.Add(p.female ? L.F("{0} must not stand up alone yet. Keep her frame in reach and the bed low.", Title(p)) : L.F("{0} must not stand up alone yet. Keep his frame in reach and the bed low.", Title(p)));
                    if (p.condition == Condition.COPD)
                        found.Add(p.female ? L.F("{0} breathes easier sitting right up. Pillows behind her, please.", Title(p)) : L.F("{0} breathes easier sitting right up. Pillows behind him, please.", Title(p)));
                    if (p.condition == Condition.HeartFailure)
                        found.Add(p.female ? L.F("{0} gets breathless lying flat. Prop her up.", Title(p)) : L.F("{0} gets breathless lying flat. Prop him up.", Title(p)));
                }
                if (kind == AmbientKind.Pharmacist)
                {
                    if (p.condition == Condition.GIBleed && !p.treated)
                        found.Add(L.F("{0}'s enoxaparin is still on the chart. If it's on hold, please cross it off.", Title(p)));
                    if (p.condition == Condition.HeartFailure && !p.treated)
                        found.Add(L.F("{0}'s furosemide isn't signed for. Was it given?", Title(p)));
                    if (p.condition == Condition.COPD && !p.onHighFlow)
                        found.Add(L.F("{0} is a CO2 retainer. Target sats 88 to 92, not higher.", Title(p)));
                }
            }
            if (kind == AmbientKind.SiteManager)
            {
                int stale = 0;
                foreach (var p in sim.patients) if (p.Active && p.ObsStale(sim.minute)) stale++;
                if (stale >= 2) found.Add(L.F("{0} sets of obs are overdue on my dashboard for 4B.", stale));
            }
            if (found.Count == 0) return null;
            var s = found[hintIdx % found.Count];
            hintIdx++;
            return s;
        }

        string Excuse()
        {
            switch (kind)
            {
                case AmbientKind.Cleaner: return L.T("Mind your toes, love, coming through!");
                case AmbientKind.Porter: return L.T("Beep beep! Wheels coming through.");
                case AmbientKind.Doctor: return L.T("Excuse me, I need to get to my patient!");
                default: return L.T("Sorry, can I just squeeze past?");
            }
        }
    }
}
