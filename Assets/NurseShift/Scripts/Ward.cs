using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>Builds the 3D night-ward diorama and keeps beds and staff in sync with the simulation.</summary>
    public class WardView : MonoBehaviour
    {
        [System.NonSerialized] public ShiftSim sim;
        public readonly List<BedView> beds = new List<BedView>();
        public readonly Dictionary<Staff, NurseView> nurses = new Dictionary<Staff, NurseView>();
        public Transform root;
        Light moon;

        public static readonly float[] BayX = { -8.75f, -5.25f, -1.75f, 1.75f, 5.25f, 8.75f };
        public static readonly Vector3[] StationSlots =
        {
            new Vector3(0.2f, 0, -3.15f), new Vector3(-1.6f, 0, -3.1f), new Vector3(-0.7f, 0, -3.35f),
            new Vector3(1.3f, 0, -3.3f), new Vector3(2.4f, 0, -3.1f), new Vector3(-2.5f, 0, -3.3f)
        };
        public static readonly Vector3 Exit = new Vector3(10.2f, 0, -5.8f);

        public void Init(ShiftSim s)
        {
            sim = s;
            root = new GameObject("Ward").transform;
            root.SetParent(transform, false);
            BuildRoom();
            BuildStation();
            BuildLighting();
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
            var go = new GameObject($"Bed {p.bedIndex + 1} - {p.name}");
            go.transform.SetParent(root, false);
            if (p.bedIndex < BayX.Length)
            {
                go.transform.localPosition = new Vector3(BayX[p.bedIndex], 0, 4.45f);
            }
            else
            {
                // corridor bay by the fire door
                go.transform.localPosition = new Vector3(-8.55f, 0, -3.4f);
                go.transform.localEulerAngles = new Vector3(0, -90f, 0);
                Build.Box(root, new Vector3(-10.48f, 1.2f, -3.4f), new Vector3(0.05f, 2.2f, 1.3f), Palette.High * 0.8f); // fire door
                Build.Box(root, new Vector3(-10.45f, 2.45f, -3.4f), new Vector3(0.05f, 0.16f, 0.6f), Palette.Good);   // exit sign
            }
            var b = go.AddComponent<BedView>();
            b.Build(p, sim);
            beds.Add(b);
        }

        void AddNurse(Staff s)
        {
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

        // ------------------------------------------------------------------ room

        void BuildRoom()
        {
            var floorTex = Tex.FloorTiles();
            var floor = Build.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.1f, -0.6f), new Vector3(21.3f, 0.2f, 13.4f), Mats.Textured(floorTex, new Vector2(10.6f, 6.7f), 0.55f));
            floor.name = "Floor";
            // plinth under the diorama
            Build.Box(root, new Vector3(0, -0.6f, -0.6f), new Vector3(21.6f, 0.8f, 13.7f), Palette.Shadow);

            // back wall with wainscot, rail and skirting
            Build.Box(root, new Vector3(0, 1.8f, 6.15f), new Vector3(21.3f, 3.6f, 0.3f), Palette.Wall);
            Build.Box(root, new Vector3(0, 0.55f, 5.98f), new Vector3(21.3f, 1.1f, 0.06f), Palette.WallLow);
            Build.Box(root, new Vector3(0, 1.12f, 5.95f), new Vector3(21.3f, 0.07f, 0.1f), Palette.Trim);
            Build.Box(root, new Vector3(0, 0.06f, 5.95f), new Vector3(21.3f, 0.12f, 0.1f), Palette.Trim);
            Build.Box(root, new Vector3(0, 3.62f, 6.1f), new Vector3(21.5f, 0.1f, 0.42f), Palette.Trim);

            // side walls (low at the front so the camera can look in)
            foreach (float sx in new[] { -10.8f, 10.8f })
            {
                Build.Box(root, new Vector3(sx, 1.8f, 2.6f), new Vector3(0.3f, 3.6f, 7.4f), Palette.Wall);
                Build.Box(root, new Vector3(sx, 0.6f, -3.9f), new Vector3(0.3f, 1.2f, 5.6f), Palette.WallLow);
                Build.Box(root, new Vector3(sx, 3.62f, 2.6f), new Vector3(0.42f, 0.1f, 7.5f), Palette.Trim);
                Build.Box(root, new Vector3(sx, 1.22f, -3.9f), new Vector3(0.42f, 0.06f, 5.7f), Palette.Trim);
            }

            // windows between the bays
            var skyMat = Mats.UnlitTex(Tex.NightSky(), Color.white * 1.15f);
            var shaftMat = Mats.Additive(Tex.Shaft(), Palette.A(Palette.MoonLight, 0.16f));
            foreach (float wx in new[] { -7f, -3.5f, 0f, 3.5f, 7f })
            {
                Build.Quad(root, new Vector3(wx, 2.25f, 5.99f), new Vector2(1.5f, 1.9f), skyMat);
                Build.Box(root, new Vector3(wx, 3.24f, 5.97f), new Vector3(1.72f, 0.1f, 0.12f), Palette.Trim);
                Build.Box(root, new Vector3(wx, 1.27f, 5.9f), new Vector3(1.8f, 0.08f, 0.3f), Palette.Trim);
                Build.Box(root, new Vector3(wx - 0.8f, 2.25f, 5.97f), new Vector3(0.08f, 2.0f, 0.12f), Palette.Trim);
                Build.Box(root, new Vector3(wx + 0.8f, 2.25f, 5.97f), new Vector3(0.08f, 2.0f, 0.12f), Palette.Trim);
                Build.Box(root, new Vector3(wx, 2.25f, 5.975f), new Vector3(0.05f, 1.9f, 0.06f), Palette.Trim);
                // moonlight shaft falling into the ward
                Build.Quad(root, new Vector3(wx + 0.25f, 1.15f, 4.65f), new Vector2(1.6f, 3.4f), shaftMat, new Vector3(48f, 8f, 0));
            }
            // the moon itself, in the middle window
            var moonMat = Mats.Additive(Tex.MoonDisc(), Palette.Moon * 1.6f);
            Build.Quad(root, new Vector3(3.75f, 2.75f, 5.985f), new Vector2(0.55f, 0.55f), moonMat);

            // ward sign
            var sign = new GameObject("Sign");
            sign.transform.SetParent(root, false);
            sign.transform.localPosition = new Vector3(-5.25f, 3.35f, 5.93f);
            var tmp = sign.AddComponent<TMPro.TextMeshPro>();
            if (UIKit.Font) tmp.font = UIKit.Font;
            tmp.text = "WARD 4B  -  ACUTE MEDICINE";
            tmp.fontSize = 2.2f;
            tmp.color = Palette.Trim;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(8f, 0.6f);
            tmp.characterSpacing = 8f;

            // curtain rails and bunched curtains between bays
            for (int i = 0; i < 7; i++)
            {
                float cx = -10.5f + i * 3.5f;
                if (Mathf.Abs(cx) > 10.4f) continue;
                Build.Box(root, new Vector3(cx, 2.65f, 4.3f), new Vector3(0.05f, 0.05f, 3.3f), Palette.Metal);
                var cc = i % 2 == 0 ? Palette.Curtain : Palette.CurtainAlt;
                for (int k = 0; k < 4; k++)
                    Build.Pill(root, new Vector3(cx + (k % 2 == 0 ? 0.04f : -0.04f), 1.55f, 5.55f - k * 0.17f), new Vector3(0.16f, 1.1f, 0.16f), cc);
            }
        }

        void BuildStation()
        {
            var st = new GameObject("Nurses station").transform;
            st.SetParent(root, false);
            st.localPosition = new Vector3(0, 0, -2.3f);
            Build.Box(st, new Vector3(0, 0.45f, 0), new Vector3(5.2f, 0.9f, 1.0f), Palette.WallLow);
            Build.Box(st, new Vector3(0, 0.93f, -0.05f), new Vector3(5.4f, 0.07f, 1.2f), Palette.Wood, default, 0.5f);
            Build.Box(st, new Vector3(0, 0.62f, 0.52f), new Vector3(5.3f, 1.24f, 0.12f), Palette.Trim);
            Build.Box(st, new Vector3(0, 1.27f, 0.55f), new Vector3(5.5f, 0.06f, 0.32f), Palette.Wood, default, 0.5f);
            // stripe of light under the counter lip
            var stripe = Build.Prim(PrimitiveType.Cube, st, new Vector3(0, 1.2f, 0.62f), new Vector3(5.2f, 0.03f, 0.02f), Mats.Glow(Palette.Cyan, 2.2f));
            stripe.name = "Counter glow";
            // computers
            for (int i = 0; i < 3; i++)
            {
                float x = -1.6f + i * 1.6f;
                Build.Box(st, new Vector3(x, 1.3f, -0.05f), new Vector3(0.62f, 0.4f, 0.05f), Palette.MetalDark);
                var screen = Build.Prim(PrimitiveType.Cube, st, new Vector3(x, 1.3f, -0.08f), new Vector3(0.56f, 0.34f, 0.01f), Mats.Glow(i == 1 ? Palette.Calm : Palette.Screen, 1.3f));
                screen.name = "Screen";
                Build.Box(st, new Vector3(x, 1.03f, -0.05f), new Vector3(0.08f, 0.15f, 0.08f), Palette.MetalDark);
                Build.Box(st, new Vector3(x, 0.98f, -0.35f), new Vector3(0.45f, 0.02f, 0.16f), Palette.MetalDark);
            }
            // folders, mugs, phone
            Build.Box(st, new Vector3(2.3f, 1.05f, 0.1f), new Vector3(0.3f, 0.18f, 0.24f), Palette.Accent * 0.9f);
            Build.Box(st, new Vector3(2.3f, 1.19f, 0.1f), new Vector3(0.3f, 0.1f, 0.24f), Palette.Calm);
            Build.Cyl(st, new Vector3(-2.3f, 1.03f, -0.2f), new Vector3(0.09f, 0.06f, 0.09f), Palette.Critical * 0.85f);
            Build.Cyl(st, new Vector3(-2.1f, 1.03f, -0.1f), new Vector3(0.09f, 0.06f, 0.09f), Palette.Linen);
            Build.Box(st, new Vector3(0.8f, 1.0f, -0.3f), new Vector3(0.22f, 0.06f, 0.18f), Palette.Shadow);
            // chairs
            for (int i = 0; i < 3; i++)
            {
                float x = -1.6f + i * 1.6f;
                Build.Cyl(st, new Vector3(x + 0.3f, 0.5f, -1.4f), new Vector3(0.5f, 0.05f, 0.5f), Palette.Shadow);
                Build.Cyl(st, new Vector3(x + 0.3f, 0.25f, -1.4f), new Vector3(0.06f, 0.25f, 0.06f), Palette.MetalDark);
            }
            // desk lamp: the warm heart of the ward at night
            Build.Cyl(st, new Vector3(-1.0f, 1.0f, 0.2f), new Vector3(0.18f, 0.02f, 0.18f), Palette.MetalDark);
            Build.Cyl(st, new Vector3(-1.0f, 1.25f, 0.2f), new Vector3(0.03f, 0.25f, 0.03f), Palette.MetalDark);
            Build.Prim(PrimitiveType.Sphere, st, new Vector3(-1.0f, 1.5f, 0.15f), new Vector3(0.22f, 0.14f, 0.22f), Mats.Glow(Palette.LampWarm, 3f));
            Build.PointLight(st, new Vector3(-0.6f, 2.0f, -0.6f), Palette.LampWarm, 3.2f, 6.5f, false);

            // plants
            foreach (var px in new[] { -3.3f, 3.3f })
            {
                Build.Cyl(st, new Vector3(px, 0.3f, 0.1f), new Vector3(0.5f, 0.3f, 0.5f), Palette.Trim);
                Build.Ball(st, new Vector3(px, 0.9f, 0.1f), new Vector3(0.7f, 0.75f, 0.7f), Palette.Plant);
                Build.Ball(st, new Vector3(px + 0.2f, 1.25f, 0.0f), new Vector3(0.45f, 0.5f, 0.45f), Palette.PlantDark);
                Build.Ball(st, new Vector3(px - 0.18f, 1.2f, 0.2f), new Vector3(0.4f, 0.45f, 0.4f), Palette.Plant);
            }

            // medicine trolley and linen trolley
            var trolley = new GameObject("Med trolley").transform;
            trolley.SetParent(root, false);
            trolley.localPosition = new Vector3(5.2f, 0, -2.0f);
            Build.Box(trolley, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.9f, 0.55f), Palette.Calm);
            Build.Box(trolley, new Vector3(0, 1.08f, 0), new Vector3(0.95f, 0.05f, 0.6f), Palette.Linen);
            for (int d = 0; d < 3; d++) Build.Box(trolley, new Vector3(0, 0.35f + d * 0.25f, -0.28f), new Vector3(0.8f, 0.04f, 0.02f), Palette.Linen);
            Build.Cyl(trolley, new Vector3(0.3f, 0.08f, 0.2f), new Vector3(0.1f, 0.03f, 0.1f), Palette.Shadow, new Vector3(0, 0, 90));
            Build.Cyl(trolley, new Vector3(-0.3f, 0.08f, 0.2f), new Vector3(0.1f, 0.03f, 0.1f), Palette.Shadow, new Vector3(0, 0, 90));

            var linen = new GameObject("Linen").transform;
            linen.SetParent(root, false);
            linen.localPosition = new Vector3(-5.3f, 0, -1.6f);
            Build.Box(linen, new Vector3(0, 0.55f, 0), new Vector3(0.8f, 0.9f, 0.5f), Palette.MetalDark);
            for (int k = 0; k < 4; k++) Build.Box(linen, new Vector3(0, 1.05f + k * 0.07f, 0), new Vector3(0.7f - k * 0.04f, 0.06f, 0.45f), k % 2 == 0 ? Palette.Linen : Palette.Blankets[2]);

            // wheelchair-ish chair and a hand gel station near the exit
            Build.Box(root, new Vector3(10.6f, 1.2f, -2.0f), new Vector3(0.1f, 0.35f, 0.2f), Palette.Linen);
            Build.Box(root, new Vector3(10.55f, 1.4f, -2.0f), new Vector3(0.1f, 0.05f, 0.12f), Palette.Cyan);
        }

        void BuildLighting()
        {
            var moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(transform, false);
            moonGo.transform.rotation = Quaternion.Euler(38f, 162f, 0f);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Palette.MoonLight;
            moon.intensity = 0.85f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;

            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(transform, false);
            fill.transform.rotation = Quaternion.Euler(55f, -20f, 0f);
            fill.type = LightType.Directional;
            fill.color = Palette.Calm;
            fill.intensity = 0.25f;
            fill.shadows = LightShadows.None;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.NightHorizon, Palette.Calm, 0.25f);
            RenderSettings.ambientEquatorColor = Palette.NightHorizon;
            RenderSettings.ambientGroundColor = Palette.Shadow;
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Night;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 60f;
        }

        void BuildDust()
        {
            var go = new GameObject("Dust motes");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 1.6f, 3.5f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 0.05f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = Palette.A(Palette.Moon, 0.55f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 22f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(19f, 2.8f, 4f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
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

        void Update()
        {
            if (moon) moon.intensity = Mathf.Lerp(0.85f, 0.55f, Mathf.Clamp01((sim.minute - 360f) / 120f));
        }
    }

    // ====================================================================== BED

    public class BedView : MonoBehaviour
    {
        [System.NonSerialized] public Patient patient;
        ShiftSim sim;
        Transform chest, head, patientRoot, orb, sheetOver;
        Material screenMat, orbMat, ringMat;
        GameObject ring;
        Light lamp, orbLight;
        float hover;
        public bool selected;

        public Vector3 NurseSpot => transform.TransformPoint(new Vector3(0.95f, 0, -0.35f));
        public Vector3 FocusPoint => transform.TransformPoint(new Vector3(0, 0.8f, 0));

        public void Build(Patient p, ShiftSim s)
        {
            patient = p;
            sim = s;
            var t = transform;
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1f, 0);
            bc.size = new Vector3(2.6f, 2.2f, 3.2f);

            // floor glow under the bed (selection)
            ringMat = Mats.Additive(Tex.RingGlow(), Palette.A(Palette.Cyan, 0f));
            ring = global::NurseShift.Build.Quad(t, new Vector3(0, 0.02f, 0), new Vector2(2.3f, 3.0f), ringMat, new Vector3(90, 0, 0));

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
            NurseShift.Build.Ball(patientRoot, new Vector3(0, 0.86f, 0.72f), new Vector3(0.72f, 0.2f, 0.4f), Palette.Linen, 0.1f); // pillow
            head = NurseShift.Build.Ball(patientRoot, new Vector3(0, 1.05f, 0.7f), new Vector3(0.3f, 0.3f, 0.32f), p.skin, 0.2f).transform;
            var hairCol = p.age > 70 ? Palette.HairGrey : Palette.Hair;
            NurseShift.Build.Ball(patientRoot, new Vector3(0, 1.08f, 0.79f), new Vector3(0.32f, 0.28f, 0.28f), hairCol, 0.1f);
            NurseShift.Build.Box(patientRoot, new Vector3(0, 0.84f, -0.25f), new Vector3(1.02f, 0.14f, 1.5f), p.blanket, default, 0.05f); // blanket
            NurseShift.Build.Box(patientRoot, new Vector3(0, 0.92f, 0.44f), new Vector3(1.03f, 0.06f, 0.22f), Palette.Linen, default, 0.05f); // fold
            chest = NurseShift.Build.Ball(patientRoot, new Vector3(0, 0.92f, 0.1f), new Vector3(0.62f, 0.26f, 0.6f), p.blanket, 0.05f).transform;
            NurseShift.Build.Ball(patientRoot, new Vector3(0.14f, 0.9f, -0.75f), new Vector3(0.22f, 0.2f, 0.25f), p.blanket, 0.05f); // feet bumps
            NurseShift.Build.Ball(patientRoot, new Vector3(-0.14f, 0.9f, -0.75f), new Vector3(0.22f, 0.2f, 0.25f), p.blanket, 0.05f);

            sheetOver = NurseShift.Build.Box(t, new Vector3(0, 0.98f, 0.1f), new Vector3(1.0f, 0.28f, 1.95f), Palette.Linen, default, 0.05f).transform;
            sheetOver.gameObject.SetActive(false);

            // bedside cabinet, jug, cards
            NurseShift.Build.Box(t, new Vector3(-0.95f, 0.45f, 0.75f), new Vector3(0.5f, 0.9f, 0.5f), Palette.Wood, default, 0.4f);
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
            NurseShift.Build.Box(t, new Vector3(0, 2.25f, 1.47f), new Vector3(0.78f, 0.52f, 0.06f), Palette.MetalDark);
            screenMat = Mats.Glow(Palette.Stale, 1.4f);
            NurseShift.Build.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.25f, 1.43f), new Vector3(0.68f, 0.42f, 0.02f), screenMat);
            NurseShift.Build.Box(t, new Vector3(0, 1.55f, 1.48f), new Vector3(0.9f, 0.1f, 0.05f), Palette.Trim); // bed-head trunking
            NurseShift.Build.Cyl(t, new Vector3(0.3f, 1.55f, 1.45f), new Vector3(0.06f, 0.02f, 0.06f), Palette.Good, new Vector3(90, 0, 0));

            // status orb floating above the bed
            orbMat = Mats.Glow(Palette.Stale, 2.5f);
            orb = NurseShift.Build.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.95f, 0.2f), Vector3.one * 0.2f, orbMat).transform;
            orbLight = NurseShift.Build.PointLight(t, new Vector3(0, 2.6f, 0.2f), Palette.Accent, 0f, 3f);

            // reading lamp
            lamp = NurseShift.Build.PointLight(t, new Vector3(0, 2.3f, 0.6f), Palette.LampWarm, 0.5f, 3.6f);
            NurseShift.Build.Box(t, new Vector3(0, 2.68f, 1.3f), new Vector3(0.5f, 0.06f, 0.3f), Palette.Trim);
        }

        public void SetHover(bool on) => hover = on ? 1f : 0f;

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
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 0.3f + patient.id) * 6f, 0);
                if (patient.condition == Condition.HipDelirium && (patient.comfort < 40 || patient.callBell) && !patient.sitter && !patient.sedated)
                    head.localRotation = Quaternion.Euler(Mathf.Sin(time * 3f) * 8f, Mathf.Sin(time * 2.3f) * 30f, 0);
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
            orb.localPosition = new Vector3(0, 2.95f + Mathf.Sin(time * 1.6f + patient.id) * 0.06f + (patient.callBell ? Mathf.Abs(Mathf.Sin(time * 5f)) * 0.15f : 0f), 0.2f);
            orb.gameObject.SetActive(!gone);
            orb.localScale = Vector3.one * (patient.callBell ? 0.27f : 0.2f);
            orbLight.intensity = gone ? 0 : (patient.callBell ? 1.6f * orbPulse : (patient.inArrest ? 2.5f * pulse : 0.35f));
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

    // ====================================================================== NURSE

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

        public void Build(Staff s, WardView w)
        {
            staff = s;
            ward = w;
            seed = Random.value * 10f;
            var t = transform;
            t.localPosition = s.present ? Slot() : WardView.Exit;

            ringMat = Mats.Additive(Tex.SoftDot(), Palette.A(Palette.Accent, 0f));
            NurseShift.Build.Quad(t, new Vector3(0, 0.03f, 0), new Vector2(1.2f, 1.2f), ringMat, new Vector3(90, 0, 0));

            body = new GameObject("Body").transform;
            body.SetParent(t, false);
            var dark = Color.Lerp(s.scrub, Palette.Shadow, 0.35f);
            NurseShift.Build.Pill(body, new Vector3(-0.1f, 0.38f, 0), new Vector3(0.17f, 0.38f, 0.17f), dark);
            NurseShift.Build.Pill(body, new Vector3(0.1f, 0.38f, 0), new Vector3(0.17f, 0.38f, 0.17f), dark);
            NurseShift.Build.Ball(body, new Vector3(-0.1f, 0.05f, 0.05f), new Vector3(0.16f, 0.1f, 0.24f), Palette.Linen);
            NurseShift.Build.Ball(body, new Vector3(0.1f, 0.05f, 0.05f), new Vector3(0.16f, 0.1f, 0.24f), Palette.Linen);
            NurseShift.Build.Pill(body, new Vector3(0, 1.05f, 0), new Vector3(0.5f, 0.38f, 0.36f), s.scrub);
            NurseShift.Build.Pill(body, new Vector3(-0.3f, 1.02f, 0.02f), new Vector3(0.13f, 0.27f, 0.13f), s.scrub, new Vector3(0, 0, -8));
            NurseShift.Build.Pill(body, new Vector3(0.3f, 1.02f, 0.02f), new Vector3(0.13f, 0.27f, 0.13f), s.scrub, new Vector3(0, 0, 8));
            NurseShift.Build.Ball(body, new Vector3(-0.33f, 0.74f, 0.04f), Vector3.one * 0.11f, s.skin);
            NurseShift.Build.Ball(body, new Vector3(0.33f, 0.74f, 0.04f), Vector3.one * 0.11f, s.skin);
            NurseShift.Build.Box(body, new Vector3(0.12f, 1.22f, 0.17f), new Vector3(0.1f, 0.06f, 0.02f), Palette.Linen); // badge
            NurseShift.Build.Ball(body, new Vector3(0, 1.62f, 0), new Vector3(0.36f, 0.38f, 0.36f), s.skin);
            NurseShift.Build.Ball(body, new Vector3(0, 1.7f, -0.04f), new Vector3(0.39f, 0.33f, 0.38f), Palette.Hair);
            if (s.femaleHair) NurseShift.Build.Ball(body, new Vector3(0, 1.72f, -0.22f), Vector3.one * 0.18f, Palette.Hair);
            if (s.role == Role.Charge) NurseShift.Build.Cyl(body, new Vector3(0, 1.3f, 0), new Vector3(0.42f, 0.015f, 0.42f), Palette.Accent); // charge nurse lanyard band

            orbMat = Mats.Glow(Palette.Cyan, 2.5f);
            taskOrb = NurseShift.Build.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.15f, 0), Vector3.one * 0.12f, orbMat).transform;
            taskOrb.gameObject.SetActive(false);

            faceTarget = t.position + Vector3.forward;
            gameObject.SetActive(s.present);
        }

        public void OnStaffChanged()
        {
            if (staff.present && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                transform.localPosition = WardView.Exit;
                ReturnToStation();
            }
        }

        Vector3 Slot() => WardView.StationSlots[Mathf.Clamp(staff.stationSlot, 0, WardView.StationSlots.Length - 1)];

        public void GoTo(StaffTask task)
        {
            path.Clear();
            working = false;
            if (task.patient == null)
            {
                // a non-bedside task (talking with family, phone): stay near the station
                path.Enqueue(Slot() + new Vector3(0, 0, 0.0f));
                return;
            }
            var bed = ward.BedOf(task.patient);
            if (bed == null) return;
            var spot = bed.NurseSpot;
            var pos = transform.localPosition;
            float side = spot.x < 0 ? -3.3f : 3.3f;
            if (pos.z < -1f)
            {
                path.Enqueue(new Vector3(side, 0, pos.z));
                if (spot.z > 0) path.Enqueue(new Vector3(side, 0, 1.6f));
            }
            if (spot.z > 0) path.Enqueue(new Vector3(spot.x, 0, 1.6f));
            path.Enqueue(spot);
            faceTarget = bed.FocusPoint;
        }

        public void ReturnToStation()
        {
            path.Clear();
            working = false;
            var pos = transform.localPosition;
            float side = pos.x < 0 ? -3.3f : 3.3f;
            if (pos.z > 0) { path.Enqueue(new Vector3(pos.x, 0, 1.6f)); path.Enqueue(new Vector3(side, 0, 1.6f)); }
            path.Enqueue(new Vector3(side, 0, Slot().z));
            path.Enqueue(Slot());
            faceTarget = transform.parent.TransformPoint(Slot() + Vector3.forward * 3f);
        }

        void Update()
        {
            var sim = ward.sim;
            if (!staff.present)
            {
                if (gameObject.activeSelf && path.Count == 0 && Vector3.Distance(transform.localPosition, WardView.Exit) < 0.2f) gameObject.SetActive(false);
                else if (gameObject.activeSelf && path.Count == 0) { path.Enqueue(new Vector3(transform.localPosition.x, 0, -5.0f)); path.Enqueue(WardView.Exit); }
            }
            float speed = 2.4f * Mathf.Clamp(sim.speed, 1f, 3f) * (sim.paused || sim.modalOpen ? 0f : 1f);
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
                    if (step.sqrMagnitude > 0.00001f)
                        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 10f);
                }
            }
            else
            {
                working = staff.task != null;
                var dir = transform.parent.InverseTransformPoint(faceTarget) - transform.localPosition;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
            }

            float t = Time.time + seed;
            if (moving) body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(t * 9f)) * 0.06f, 0);
            else if (working) body.localPosition = new Vector3(0, Mathf.Sin(t * 2.5f) * 0.02f, 0);
            else body.localPosition = new Vector3(0, Mathf.Sin(t * 1.2f) * 0.012f, 0);
            body.localRotation = Quaternion.Euler(working && !moving ? 12f : 0f, 0, moving ? Mathf.Sin(t * 9f) * 3f : 0f);

            bool busy = staff.task != null;
            taskOrb.gameObject.SetActive(busy);
            if (busy)
            {
                Color c = TaskColor(staff.task.kind);
                Mats.SetGlow(orbMat, c, 2.5f + Mathf.Sin(t * 4f));
                taskOrb.localPosition = new Vector3(0, 2.15f + Mathf.Sin(t * 2f) * 0.05f, 0);
            }
            var rc = ringMat.GetColor("_BaseColor");
            ringMat.SetColor("_BaseColor", Palette.A(Palette.Accent, Mathf.Lerp(rc.a, selected ? 0.8f : 0f, Time.deltaTime * 8f)));

            // fatigue shows in posture
            body.localScale = new Vector3(1, 1f - staff.fatigue * 0.05f, 1);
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

    // ====================================================================== CAMERA

    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public Vector3 target = new Vector3(0, 0.6f, 1.2f);
        public Vector3 focus;
        public bool hasFocus;
        public float distance = 21f, yaw = 0f, pitch = 40f;
        public bool attract = true; // slow cinematic drift for the title screen
        float zoom = 21f;

        void LateUpdate()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            float scroll = 0f;
            if (mouse != null && !attract && !UIKit.PointerOverUI()) scroll = mouse.scroll.ReadValue().y;
            zoom = Mathf.Clamp(zoom - scroll * 0.01f, 13f, 25f);
            distance = Mathf.Lerp(distance, attract ? 17.5f : zoom, Time.deltaTime * 4f);

            var goal = hasFocus && !attract ? Vector3.Lerp(new Vector3(0, 0.6f, 1.2f), focus, 0.35f) : new Vector3(0, 0.6f, 1.2f);
            target = Vector3.Lerp(target, goal, Time.deltaTime * 2.5f);

            float y = attract ? Mathf.Sin(Time.time * 0.08f) * 18f : 0f;
            float p = attract ? 30f : 40f;
            if (mouse != null && !attract)
            {
                var mp = mouse.position.ReadValue();
                y += ((mp.x / Mathf.Max(1, Screen.width)) - 0.5f) * 4f;
                p += ((mp.y / Mathf.Max(1, Screen.height)) - 0.5f) * -2f;
            }
            yaw = Mathf.Lerp(yaw, y, Time.deltaTime * 2f);
            pitch = Mathf.Lerp(pitch, p, Time.deltaTime * 2f);
            var rot = Quaternion.Euler(pitch, yaw, 0);
            transform.position = target - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
