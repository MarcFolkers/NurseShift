using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>The walkable ward: builds Ward 4B, places the beds and colleagues, and keeps lights in sync with the sim.</summary>
    public class WardView : MonoBehaviour
    {
        [System.NonSerialized] public ShiftSim sim;
        public readonly List<BedView> beds = new List<BedView>();
        public readonly Dictionary<Staff, NurseView> nurses = new Dictionary<Staff, NurseView>();
        public Transform root;
        public WardBuilder builder;

        public void Init(ShiftSim s)
        {
            sim = s;
            NavGraph.Init();
            builder = new WardBuilder();
            builder.BuildAll(transform);
            root = builder.root;
            BuildDust();
            foreach (var p in sim.patients) AddBed(p);
            foreach (var st in sim.staff) AddNurse(st);
            sim.PatientAdded += AddBed;
            sim.StaffAdded += AddNurse;
            sim.TaskStarted += st => { if (nurses.TryGetValue(st, out var n)) n.GoTo(st.task); };
            sim.TaskFinished += st => { if (nurses.TryGetValue(st, out var n)) n.ReturnToStation(); };
            sim.StaffChanged += st => { if (nurses.TryGetValue(st, out var n)) n.OnStaffChanged(); };
        }

        void AddBed(Patient p)
        {
            var slot = WardLayout.Beds[Mathf.Clamp(p.bedIndex, 0, WardLayout.Beds.Length - 1)];
            var go = new GameObject($"Bed {p.bedIndex + 1} - {p.name}");
            go.transform.SetParent(root, false);
            go.transform.localPosition = slot.pos;
            go.transform.localEulerAngles = new Vector3(0, slot.yaw + 180f, 0);
            var b = go.AddComponent<BedView>();
            b.Build(p, sim);
            b.approach = slot.approach;
            b.room = slot.room;
            beds.Add(b);
            if (p.bedIndex == 6)
            {
                // folding screen and a small monitor for the corridor bay
                Build.Box(root, new Vector3(-4.4f, 0.9f, 0.6f), new Vector3(0.05f, 1.6f, 1.2f), Palette.Curtain * 0.85f, new Vector3(0, 20, 0));
                Build.PointLight(root, new Vector3(-6.6f, 1.4f, -0.9f), Palette.Screen, 0.3f, 1.5f);
            }
        }

        void AddNurse(Staff s)
        {
            if (s.role == Role.Charge) return; // that's you
            var go = new GameObject("Nurse " + s.name);
            go.transform.SetParent(root, false);
            var n = go.AddComponent<NurseView>();
            n.Build(s, this);
            nurses[s] = n;
        }

        public BedView BedOf(Patient p)
        {
            foreach (var b in beds) if (b.patient == p) return b;
            return null;
        }

        void BuildDust()
        {
            var go = new GameObject("Dust motes");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(-5f, 1.4f, 7.2f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 0.04f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
            main.startColor = Palette.A(Palette.Moon, 0.45f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 16f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(18f, 2.2f, 6f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.1f;
            noise.frequency = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var pm = new Material(Mats.Particle);
            pm.SetTexture("_BaseMap", Tex.SoftDot());
            pm.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = pm;
            ps.Play();
        }

        float annTimer;
        int annIndex;

        void Update()
        {
            if (sim == null) return;
            float t = Time.time;
            // over-door call lights: amber pulse for a bell, red flash for an emergency
            foreach (var kv in builder.callDomes)
            {
                bool bell = false, crash = false;
                foreach (var b in beds)
                {
                    if (b.room != kv.Key || !b.patient.Active) continue;
                    bell |= b.patient.callBell;
                    crash |= b.patient.inArrest || (b.patient.rapidResponse && !b.patient.treated && b.patient.doctorRequested && sim.minute < b.patient.doctorArrivesAt);
                }
                if (kv.Key == "Side room 2" && sim.P("Vos") is Patient vos && vos.fell && vos.Active && !vos.planPrescribed) crash = true;
                if (crash) Mats.SetGlow(kv.Value, Palette.Critical, Mathf.Sin(t * 10f) > 0 ? 6f : 0.3f);
                else if (bell) Mats.SetGlow(kv.Value, Palette.Accent, 2.5f + 2.5f * Mathf.Sin(t * 4f));
                else Mats.SetGlow(kv.Value, Palette.Accent, 0f);
            }
            // annunciator over the station cycles through calling beds
            annTimer -= Time.deltaTime;
            if (annTimer <= 0f && builder.annunciator)
            {
                annTimer = 1.6f;
                var calling = beds.FindAll(b => b.patient.Active && (b.patient.callBell || b.patient.inArrest));
                if (calling.Count == 0) { builder.annunciator.text = "<color=#5D6B85>- - -</color>"; }
                else
                {
                    annIndex = (annIndex + 1) % calling.Count;
                    var b = calling[annIndex];
                    string where = b.room == "Bay A" ? L.T("BAY A") : b.room == "Side room 1" ? L.T("SR 1") : b.room == "Side room 2" ? L.T("SR 2") : L.T("BAY 7");
                    builder.annunciator.text = b.patient.inArrest ? $"<color=#FF4D6A>2222  BED {b.patient.bedIndex + 1}</color>" : $"{where}  BED {b.patient.bedIndex + 1}";
                }
            }
            if (builder.moon) builder.moon.intensity = Mathf.Lerp(0.9f, 0.55f, Mathf.Clamp01((sim.minute - 360f) / 120f));
        }
    }

    // ====================================================================== BED

    public class BedView : MonoBehaviour
    {
        [System.NonSerialized] public Patient patient;
        ShiftSim sim;
        Transform chest, head, patientRoot, orb, sheetOver, lying;
        Material screenMat, orbMat, ringMat;
        GameObject ring;
        Light lamp, orbLight;
        TMPro.TextMeshPro nameLabel;
        CharacterAnimator patAnim;
        float breath;
        public Transform patientModelRoot => patientRoot;
        float hover;
        public bool selected;
        public string approach = "c7", room = "Bay A";

        public Vector3 NurseSpot => transform.TransformPoint(new Vector3(0.95f, 0, -0.35f));
        public Vector3 FocusPoint => transform.TransformPoint(new Vector3(0, 0.8f, 0));

        public void Build(Patient p, ShiftSim s)
        {
            patient = p;
            sim = s;
            var t = transform;
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.5f, 0);
            bc.size = new Vector3(1.1f, 1.0f, 2.25f);
            gameObject.layer = Layers.Interact;

            // floor glow under the bed (selection)
            ringMat = Mats.Additive(Tex.RingGlow(), Palette.A(Palette.Cyan, 0f));
            ring = global::NurseShift.Build.Quad(t, new Vector3(0, 0.02f, 0), new Vector2(1.9f, 2.8f), ringMat, new Vector3(90, 0, 0));

            // bed frame
            NurseShift.Build.Box(t, new Vector3(0, 0.5f, 0), new Vector3(1.05f, 0.14f, 2.15f), Palette.Metal, default, 0.6f);
            foreach (var lx in new[] { -0.45f, 0.45f })
            foreach (var lz in new[] { -0.95f, 0.95f })
            {
                NurseShift.Build.Cyl(t, new Vector3(lx, 0.27f, lz), new Vector3(0.05f, 0.24f, 0.05f), Palette.MetalDark);
                NurseShift.Build.Ball(t, new Vector3(lx, 0.06f, lz), new Vector3(0.11f, 0.11f, 0.11f), Palette.Shadow);
            }
            NurseShift.Build.Box(t, new Vector3(0, 0.88f, 1.05f), new Vector3(1.1f, 0.75f, 0.07f), Palette.Metal, default, 0.6f);
            NurseShift.Build.Box(t, new Vector3(0, 0.75f, -1.06f), new Vector3(1.1f, 0.48f, 0.07f), Palette.Metal, default, 0.6f);
            NurseShift.Build.Box(t, new Vector3(0, 0.78f, -1.11f), new Vector3(0.28f, 0.34f, 0.02f), Palette.Linen); // chart
            NurseShift.Build.Box(t, new Vector3(0, 0.67f, 0), new Vector3(0.98f, 0.2f, 2.02f), Palette.Linen, default, 0.1f); // mattress
            // rails
            NurseShift.Build.Box(t, new Vector3(-0.56f, 0.9f, 0.2f), new Vector3(0.03f, 0.18f, 1.1f), Palette.Metal, default, 0.6f);

            // patient
            patientRoot = new GameObject("Patient").transform;
            patientRoot.SetParent(t, false);
            NurseShift.Build.Ball(patientRoot, CharacterFactory.Available ? new Vector3(0, 0.9f, 0.74f) : new Vector3(0, 0.86f, 0.72f), new Vector3(0.72f, 0.2f, 0.4f), Palette.Linen, 0.1f); // pillow
            head = NurseShift.Build.Ball(patientRoot, new Vector3(0, 1.05f, 0.7f), new Vector3(0.3f, 0.3f, 0.32f), p.skin, 0.2f).transform;
            var hairCol = p.age > 70 ? Palette.HairGrey : Palette.Hair;
            var hairBall = NurseShift.Build.Ball(patientRoot, new Vector3(0, 1.08f, 0.79f), new Vector3(0.32f, 0.28f, 0.28f), hairCol, 0.1f);
            bool model = CharacterFactory.Available;
            if (model)
            {
                // the patient lies in a slightly raised bed: everything lying is parented to a tilted frame at the feet
                lying = new GameObject("Lying").transform;
                lying.SetParent(patientRoot, false);
                lying.localPosition = new Vector3(0, 0.8f, p.female ? -0.7f : -0.76f);
                lying.localRotation = Quaternion.Euler(-6f, 0, 0);
                float chestZ = 0.93f * (p.female ? 1.6f : 1.72f) / CharacterFactory.RefHeight;
                NurseShift.Build.Box(lying, new Vector3(0, 0.14f, (chestZ - 0.3f) * 0.5f), new Vector3(1.0f, 0.46f, chestZ + 0.3f), p.blanket, default, 0.05f); // blanket
                NurseShift.Build.Box(lying, new Vector3(0, 0.37f, chestZ), new Vector3(1.01f, 0.05f, 0.16f), Palette.Linen, default, 0.05f); // fold
                NurseShift.Build.Ball(lying, new Vector3(0, 0.33f, chestZ * 0.45f), new Vector3(0.7f, 0.12f, chestZ * 0.9f), p.blanket, 0.05f); // soft body shape under the blanket
            }
            else
            {
                NurseShift.Build.Box(patientRoot, new Vector3(0, 0.84f, -0.25f), new Vector3(1.02f, 0.14f, 1.5f), p.blanket, default, 0.05f); // blanket
                NurseShift.Build.Box(patientRoot, new Vector3(0, 0.92f, 0.44f), new Vector3(1.03f, 0.06f, 0.22f), Palette.Linen, default, 0.05f); // fold
            }
            chest = NurseShift.Build.Ball(patientRoot, new Vector3(0, 0.92f, 0.1f), new Vector3(0.62f, 0.26f, 0.6f), p.blanket, 0.05f).transform;
            if (model)
            {
                string hair = p.female ? (p.age > 75 ? "Hair_Buns" : "Hair_Long") : (p.condition == Condition.Palliative ? "Hair_Buzzed" : "Hair_SimpleParted");
                var ch = CharacterFactory.Create(lying, p.female, p.skin, CharacterFactory.Outfit.Gown, new Color(0.62f, 0.74f, 0.86f), hair, hairCol, p.female ? 1.6f : 1.72f);
                if (ch)
                {
                    ch.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                    ch.transform.localPosition = new Vector3(0, 0.2f, 0);
                    patAnim = CharacterAnimator.Attach(ch);
                    if (patAnim) { patAnim.Play("Idle_Loop", 0.01f, p.id * 0.7f); patAnim.speed = 0.5f; }
                    head.gameObject.SetActive(false);
                    hairBall.SetActive(false);
                    chest.gameObject.SetActive(false);
                }
            }
            if (!model)
            {
                NurseShift.Build.Ball(patientRoot, new Vector3(0.14f, 0.9f, -0.75f), new Vector3(0.22f, 0.2f, 0.25f), p.blanket, 0.05f); // feet bumps
                NurseShift.Build.Ball(patientRoot, new Vector3(-0.14f, 0.9f, -0.75f), new Vector3(0.22f, 0.2f, 0.25f), p.blanket, 0.05f);
            }

            sheetOver = NurseShift.Build.Box(t, new Vector3(0, 0.98f, 0.1f), new Vector3(1.0f, 0.28f, 1.95f), Palette.Linen, default, 0.05f).transform;
            sheetOver.gameObject.SetActive(false);

            // bedside cabinet, jug, cards
            var cab = NurseShift.Build.Box(t, new Vector3(-0.95f, 0.45f, 0.75f), new Vector3(0.5f, 0.9f, 0.5f), Palette.Wood, default, 0.4f);
            cab.AddComponent<BoxCollider>(); cab.layer = Layers.Furniture;
            NurseShift.Build.Cyl(t, new Vector3(-0.85f, 1.02f, 0.8f), new Vector3(0.12f, 0.12f, 0.12f), Palette.Calm);
            NurseShift.Build.Box(t, new Vector3(-1.05f, 1.0f, 0.65f), new Vector3(0.12f, 0.16f, 0.02f), Palette.Blankets[(p.id + 3) % 7], new Vector3(0, 20, 0));
            if (p.condition == Condition.Palliative)
            {
                // flowers from the family
                NurseShift.Build.Cyl(t, new Vector3(-1.05f, 1.05f, 0.9f), new Vector3(0.1f, 0.14f, 0.1f), Palette.Trim);
                NurseShift.Build.Ball(t, new Vector3(-1.05f, 1.25f, 0.9f), new Vector3(0.22f, 0.18f, 0.22f), Palette.Blankets[1]);
                NurseShift.Build.Ball(t, new Vector3(-0.98f, 1.3f, 0.85f), new Vector3(0.12f, 0.12f, 0.12f), Palette.Accent);
            }
            // IV pole
            NurseShift.Build.Cyl(t, new Vector3(0.72f, 1.0f, 0.85f), new Vector3(0.03f, 1.0f, 0.03f), Palette.Metal);
            NurseShift.Build.Box(t, new Vector3(0.72f, 1.85f, 0.85f), new Vector3(0.16f, 0.24f, 0.05f), Palette.A(Palette.Calm, 1f));
            // visitor chair
            NurseShift.Build.Box(t, new Vector3(-1.05f, 0.42f, -0.4f), new Vector3(0.5f, 0.1f, 0.5f), Palette.CurtainAlt);
            NurseShift.Build.Box(t, new Vector3(-1.28f, 0.72f, -0.4f), new Vector3(0.08f, 0.55f, 0.5f), Palette.CurtainAlt);

            // wall monitor (shows the last *observed* status, not the truth)
            NurseShift.Build.Box(t, new Vector3(-0.55f, 1.95f, 1.1f), new Vector3(0.5f, 0.36f, 0.05f), Palette.MetalDark);
            screenMat = Mats.Glow(Palette.Stale, 1.4f);
            NurseShift.Build.Prim(PrimitiveType.Cube, t, new Vector3(-0.55f, 1.95f, 1.07f), new Vector3(0.44f, 0.3f, 0.02f), screenMat);
            NurseShift.Build.Box(t, new Vector3(0, 1.45f, 1.11f), new Vector3(1.6f, 0.3f, 0.06f), Palette.Trim); // bed-head panel
            NurseShift.Build.Cyl(t, new Vector3(0.45f, 1.45f, 1.07f), new Vector3(0.06f, 0.02f, 0.06f), Palette.Good, new Vector3(90, 0, 0));
            NurseShift.Build.Cyl(t, new Vector3(0.6f, 1.45f, 1.07f), new Vector3(0.06f, 0.02f, 0.06f), Palette.Calm, new Vector3(90, 0, 0));
            nameLabel = new GameObject("Name board").AddComponent<TMPro.TextMeshPro>();
            nameLabel.transform.SetParent(t, false);
            nameLabel.transform.localPosition = new Vector3(0.2f, 1.9f, 1.08f);
            nameLabel.transform.localEulerAngles = Vector3.zero;
            NurseShift.Build.Box(t, new Vector3(0.2f, 1.9f, 1.11f), new Vector3(0.55f, 0.16f, 0.03f), Palette.Linen);
            if (UIKit.Font) nameLabel.font = UIKit.Font;
            nameLabel.text = $"{p.bedIndex + 1}  {p.name}";
            nameLabel.fontSize = 0.7f;
            nameLabel.color = Palette.Panel;
            nameLabel.alignment = TMPro.TextAlignmentOptions.Center;
            nameLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            nameLabel.rectTransform.sizeDelta = new Vector2(0.52f, 0.14f);

            // status orb floating above the bed
            orbMat = Mats.Glow(Palette.Stale, 2.5f);
            orb = NurseShift.Build.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.3f, 0.2f), Vector3.one * 0.12f, orbMat).transform;
            orb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            orbLight = NurseShift.Build.PointLight(t, new Vector3(0, 2.0f, 0.2f), Palette.Accent, 0f, 3f);

            // reading lamp
            lamp = NurseShift.Build.PointLight(t, new Vector3(0, 2.1f, 0.6f), Palette.LampWarm, 0.5f, 3.2f);
            NurseShift.Build.Box(t, new Vector3(0, 2.2f, 1.0f), new Vector3(0.5f, 0.06f, 0.25f), Palette.Trim);
            NurseShift.Build.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.165f, 1.0f), new Vector3(0.44f, 0.01f, 0.2f), Mats.Glow(Palette.LampWarm, 1.2f));
        }

        public void SetHover(bool on) => hover = on ? 1f : 0f;

        void LateUpdate()
        {
            if (patAnim && patAnim.chest && patient != null && patient.Active)
                patAnim.chest.localScale = new Vector3(1f + breath * 0.8f, 1f, 1f + breath * 0.8f);
        }

        void Update()
        {
            if (patient == null) return;
            float time = Time.time;
            bool gone = !patient.Active;

            // breathing rate follows the TRUE respiratory rate: a sharp eye notices before the numbers do
            if (!gone)
            {
                var tv = patient.TrueVitals(sim.minute);
                float bpm = Mathf.Clamp(tv.rr, 6f, 40f);
                float depth = patient.condition == Condition.Palliative && patient.severity > 0.85f ? 0.12f : 0.06f;
                float br = Mathf.Sin(time * bpm / 60f * Mathf.PI * 2f) * depth;
                chest.localScale = new Vector3(0.62f, 0.26f + br * 0.6f, 0.6f);
                breath = br;
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 0.3f + patient.id) * 6f, 0);
                if (patient.condition == Condition.HipDelirium && (patient.comfort < 40 || patient.callBell) && !patient.sitter && !patient.sedated)
                    head.localRotation = Quaternion.Euler(Mathf.Sin(time * 3f) * 8f, Mathf.Sin(time * 2.3f) * 30f, 0);
            }

            if (patAnim && !gone)
            {
                var tv2 = patient.TrueVitals(sim.minute);
                bool delirious = patient.condition == Condition.HipDelirium && (patient.comfort < 40 || patient.callBell) && !patient.sitter && !patient.sedated;
                patAnim.restless = delirious;
                patAnim.mood = Mathf.Clamp01((patient.comfort < 40f ? 0.45f : 0f) + (patient.callBell ? 0.3f : 0f));
                // the face follows the TRUE state: a sharp eye sees deterioration before the numbers do
                patAnim.illness = Mathf.Clamp01((patient.severity - 0.22f) / 0.55f);
                patAnim.pallor = Mathf.Clamp01((115f - tv2.sbp) / 30f + (tv2.hr - 105f) / 40f * 0.5f);
                patAnim.cyanosis = Mathf.Clamp01((93f - tv2.spo2) / 8f);
                patAnim.fever = Mathf.Clamp01((tv2.temp - 37.9f) / 1.1f);
                patAnim.sleeping = !delirious && !patient.callBell && (tv2.avpu == Avpu.Voice || (patient.severity < 0.45f && patient.comfort >= 45f && sim.minute > 60f && Mathf.PerlinNoise(patient.id * 3.1f, sim.minute * 0.01f) > 0.45f));
                var pl = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null;
                Vector3 eye = pl ? pl.transform.position + Vector3.up * 1.45f : Vector3.zero;
                patAnim.lookAt = pl && (eye - transform.position).sqrMagnitude < 12f ? eye : (Vector3?)null;
            }

            patientRoot.gameObject.SetActive(!patient.icu && !patient.dead);
            sheetOver.gameObject.SetActive(patient.dead);

            // monitor and orb colour = what the team KNOWS
            bool stale = patient.ObsStale(sim.minute);
            Color status = gone ? Palette.Stale : Palette.ForNews(patient.observedNews, stale);
            if (patient.dead) status = Palette.Calm * 0.5f;
            float pulse = 1f;
            if (patient.inArrest) { status = Palette.Critical; pulse = 0.5f + 0.5f * Mathf.Sin(time * 14f); }
            else if (!stale && patient.observedNews >= 7) pulse = 0.6f + 0.4f * Mathf.Sin(time * 6f);
            Mats.SetGlow(screenMat, status, 1.6f * pulse);

            Color orbColor = patient.callBell ? Palette.Accent : status;
            float orbPulse = patient.callBell ? 0.6f + 0.4f * Mathf.Sin(time * 8f) : pulse;
            Mats.SetGlow(orbMat, orbColor, (patient.callBell ? 4f : 2.2f) * orbPulse);
            orb.localPosition = new Vector3(0, 2.3f + Mathf.Sin(time * 1.6f + patient.id) * 0.04f + (patient.callBell ? Mathf.Abs(Mathf.Sin(time * 5f)) * 0.08f : 0f), 0.2f);
            orb.gameObject.SetActive(!gone);
            orb.localScale = Vector3.one * (patient.callBell ? 0.17f : 0.12f);
            orbLight.intensity = gone ? 0 : (patient.callBell ? 1.2f * orbPulse : (patient.inArrest ? 2.5f * pulse : 0.15f));
            orbLight.color = orbColor;

            // lamp glows warmer when someone is working at the bedside
            bool attended = false;
            foreach (var s in sim.staff) if (s.task != null && s.task.patient == patient) attended = true;
            float targetLamp = patient.dead ? 0.15f : (attended || patient.familyPresent || patient.sitter ? 2.2f : 0.55f);
            lamp.intensity = Mathf.Lerp(lamp.intensity, targetLamp, Time.deltaTime * 3f);

            // selection ring
            float a = selected ? 0.55f + 0.15f * Mathf.Sin(time * 3f) : hover * 0.25f;
            var rc = ringMat.GetColor("_BaseColor");
            rc = Palette.A(selected ? Palette.Cyan : Palette.Trim, Mathf.Lerp(rc.a, a, Time.deltaTime * 10f));
            ringMat.SetColor("_BaseColor", rc);
        }
    }


    // ====================================================================== NURSE BODY

    /// <summary>Procedural stand-in body for nurses (used until the rigged models are imported).</summary>
    public static class NurseBody
    {
        public static Transform Build(Transform parent, Color scrub, Color skin, bool femaleHair, bool charge)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(parent, false);
            var dark = Color.Lerp(scrub, Palette.Shadow, 0.35f);
            NurseShift.Build.Pill(body, new Vector3(-0.1f, 0.38f, 0), new Vector3(0.17f, 0.38f, 0.17f), dark);
            NurseShift.Build.Pill(body, new Vector3(0.1f, 0.38f, 0), new Vector3(0.17f, 0.38f, 0.17f), dark);
            NurseShift.Build.Ball(body, new Vector3(-0.1f, 0.05f, 0.05f), new Vector3(0.16f, 0.1f, 0.24f), Palette.Linen);
            NurseShift.Build.Ball(body, new Vector3(0.1f, 0.05f, 0.05f), new Vector3(0.16f, 0.1f, 0.24f), Palette.Linen);
            NurseShift.Build.Pill(body, new Vector3(0, 1.05f, 0), new Vector3(0.46f, 0.38f, 0.3f), scrub);
            NurseShift.Build.Pill(body, new Vector3(-0.28f, 1.02f, 0.02f), new Vector3(0.12f, 0.27f, 0.12f), scrub, new Vector3(0, 0, -8));
            NurseShift.Build.Pill(body, new Vector3(0.28f, 1.02f, 0.02f), new Vector3(0.12f, 0.27f, 0.12f), scrub, new Vector3(0, 0, 8));
            NurseShift.Build.Ball(body, new Vector3(-0.31f, 0.74f, 0.04f), Vector3.one * 0.1f, skin);
            NurseShift.Build.Ball(body, new Vector3(0.31f, 0.74f, 0.04f), Vector3.one * 0.1f, skin);
            NurseShift.Build.Box(body, new Vector3(0.12f, 1.22f, 0.15f), new Vector3(0.1f, 0.06f, 0.02f), Palette.Linen);
            NurseShift.Build.Cyl(body, new Vector3(0, 1.42f, 0), new Vector3(0.12f, 0.06f, 0.12f), skin);
            NurseShift.Build.Ball(body, new Vector3(0, 1.62f, 0), new Vector3(0.3f, 0.34f, 0.31f), skin);
            NurseShift.Build.Ball(body, new Vector3(0, 1.69f, -0.04f), new Vector3(0.33f, 0.28f, 0.33f), Palette.Hair);
            if (femaleHair) NurseShift.Build.Ball(body, new Vector3(0, 1.7f, -0.2f), Vector3.one * 0.16f, Palette.Hair);
            if (charge) NurseShift.Build.Box(body, new Vector3(-0.12f, 1.25f, 0.15f), new Vector3(0.08f, 0.12f, 0.02f), Palette.Accent);
            return body;
        }
    }

    // ====================================================================== NURSE (NPC)

    public class NurseView : MonoBehaviour
    {
        [System.NonSerialized] public Staff staff;
        WardView ward;
        Transform body, taskOrb;
        Material orbMat, ringMat;
        readonly Queue<Vector3> path = new Queue<Vector3>();
        Vector3 faceTarget;
        bool working;
        public bool selected;
        float seed;
        string node = "outside";   // graph node of the current location
        CharacterAnimator anim;

        public void Build(Staff s, WardView w)
        {
            staff = s;
            ward = w;
            seed = Random.value * 10f;
            var t = transform;
            node = s.present ? "hub" : "outside";
            t.localPosition = s.present ? Slot() : WardLayout.Outside;

            ringMat = Mats.Additive(Tex.SoftDot(), Palette.A(Palette.Accent, 0f));
            NurseShift.Build.Quad(t, new Vector3(0, 0.03f, 0), new Vector2(1.0f, 1.0f), ringMat, new Vector3(90, 0, 0));
            var ch = CharacterFactory.Create(t, s.femaleHair, s.skin, CharacterFactory.Outfit.Scrubs, s.scrub, s.femaleHair ? "Hair_Buns" : "Hair_Buzzed", Palette.Hair, s.femaleHair ? 1.66f : 1.78f);
            if (ch) { body = ch.transform; anim = CharacterAnimator.Attach(ch); anim?.Play("Idle_Loop", 0.01f, seed); }
            else body = NurseBody.Build(t, s.scrub, s.skin, s.femaleHair, false);

            orbMat = Mats.Glow(Palette.Cyan, 2.5f);
            taskOrb = NurseShift.Build.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.05f, 0), Vector3.one * 0.09f, orbMat).transform;
            taskOrb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            taskOrb.gameObject.SetActive(false);

            faceTarget = t.parent ? t.parent.TransformPoint(Slot() + Vector3.forward * 3f) : t.position + Vector3.forward;
            Door.Movers.Add(t);
            gameObject.SetActive(s.present);
        }

        void OnDestroy() { Door.Movers.Remove(transform); }

        public void OnStaffChanged()
        {
            if (staff.present && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                transform.localPosition = WardLayout.Outside;
                node = "outside";
                ReturnToStation();
            }
        }

        Vector3 Slot() => WardLayout.StationSlots[Mathf.Clamp(staff.stationSlot, 0, WardLayout.StationSlots.Length - 1)];

        void Route(string toNode, Vector3 final)
        {
            path.Clear();
            var nodes = NavGraph.Path(NavGraph.N(node), NavGraph.N(toNode));
            foreach (var n in nodes) path.Enqueue(n);
            path.Enqueue(final);
            node = toNode;
        }

        public void GoTo(StaffTask task)
        {
            working = false;
            if (task.patient == null)
            {
                Route("hub", Slot());
                faceTarget = transform.parent.TransformPoint(Slot() + Vector3.forward * 3f);
                return;
            }
            var bed = ward.BedOf(task.patient);
            if (bed == null) return;
            Route(bed.approach, transform.parent.InverseTransformPoint(bed.NurseSpot));
            faceTarget = bed.FocusPoint;
        }

        public void ReturnToStation()
        {
            working = false;
            Route("hub", Slot());
            faceTarget = transform.parent.TransformPoint(Slot() + Vector3.forward * 3f);
        }

        void Update()
        {
            var sim = ward.sim;
            if (!staff.present && gameObject.activeSelf)
            {
                if (node != "outside") Route("outside", WardLayout.Outside);
                else if (path.Count == 0) { gameObject.SetActive(false); return; }
            }
            float pace = sim.paused || sim.modalOpen ? 0f : Mathf.Clamp(sim.speed * 3f, 1f, 4f);
            float speed = 1.7f * pace;
            bool moving = false;
            if (path.Count > 0)
            {
                var target = path.Peek();
                var pos = transform.localPosition;
                var to = target - pos;
                to.y = 0;
                if (to.magnitude < 0.05f) { path.Dequeue(); }
                else
                {
                    moving = speed > 0;
                    var step = Vector3.ClampMagnitude(to, speed * Time.deltaTime);
                    transform.localPosition = pos + step;
                    if (step.sqrMagnitude > 0.0000001f)
                        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 8f);
                }
            }
            else
            {
                working = staff.task != null;
                if (working && staff.task.patient != null && staff.task.patient.callBell && staff.task.kind != TaskKind.Escalate)
                    sim.AnswerBell(staff.task.patient, staff);
                var dir = transform.parent.InverseTransformPoint(faceTarget) - transform.localPosition;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
            }

            float t = Time.time + seed;
            if (anim)
            {
                bool seated = !moving && staff.stationSlot < 3 && (transform.localPosition - Slot()).sqrMagnitude < 0.05f;
                body.localPosition = seated ? new Vector3(0, 0, 0.12f) : Vector3.zero;
                var pl = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null;
                Vector3 eye = pl ? pl.transform.position + Vector3.up * 1.45f : Vector3.zero;
                anim.lookAt = pl && !moving && (eye - transform.position).sqrMagnitude < 6f ? eye : (Vector3?)null;
                if (moving) { anim.Play("Walk_Loop"); anim.speed = speed / 1.35f; }
                else if (seated) { anim.Play(working ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", 0.4f); anim.speed = 1f; }
                else if (working) { anim.Play("Idle_Talking_Loop"); anim.speed = pace > 0 ? 1f : 0.2f; }
                else { anim.Play("Idle_Loop"); anim.speed = 1f; }
            }
            else if (moving) body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(t * 8f * pace)) * 0.04f, 0);
            else if (working) body.localPosition = new Vector3(0, Mathf.Sin(t * 2.5f) * 0.015f, 0);
            else body.localPosition = new Vector3(0, Mathf.Sin(t * 1.2f) * 0.01f, 0);
            if (!anim) body.localRotation = Quaternion.Euler(working && !moving ? 10f : 0f, 0, moving ? Mathf.Sin(t * 8f * pace) * 3f : 0f);

            bool busy = staff.task != null;
            taskOrb.gameObject.SetActive(busy);
            if (busy)
            {
                Color c = TaskColor(staff.task.kind);
                Mats.SetGlow(orbMat, c, 2.5f + Mathf.Sin(t * 4f));
                taskOrb.localPosition = new Vector3(0, 2.05f + Mathf.Sin(t * 2f) * 0.04f, 0);
            }
            var rc = ringMat.GetColor("_BaseColor");
            ringMat.SetColor("_BaseColor", Palette.A(Palette.Accent, Mathf.Lerp(rc.a, selected ? 0.8f : 0f, Time.deltaTime * 8f)));
            if (!anim) body.localScale = new Vector3(1, 1f - staff.fatigue * 0.05f, 1);
        }

        public static Color TaskColor(TaskKind k)
        {
            switch (k)
            {
                case TaskKind.Observe: return Palette.Cyan;
                case TaskKind.Comfort: return Palette.Good;
                case TaskKind.Escalate: return Palette.Warn;
                case TaskKind.Treat: return Palette.High;
                case TaskKind.Sitter: return Palette.CurtainAlt;
                default: return Palette.Calm;
            }
        }
    }

    // ====================================================================== TITLE CAMERA

    /// <summary>Holds the main camera; on the title screen it dollies slowly down the night corridor.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public bool attract = true;
        float t;

        void LateUpdate()
        {
            if (!attract) return;
            t += Time.deltaTime;
            float u = Mathf.PingPong(t * 0.018f, 1f);
            float x = Mathf.Lerp(7.5f, -9.5f, Mathf.SmoothStep(0, 1, u));
            transform.position = new Vector3(x, 1.65f + Mathf.Sin(t * 0.4f) * 0.03f, 2.25f + Mathf.Sin(t * 0.13f) * 0.25f);
            transform.rotation = Quaternion.Euler(6f + Mathf.Sin(t * 0.21f) * 2f, -90f + Mathf.Sin(t * 0.09f) * 22f, 0);
        }
    }
}
