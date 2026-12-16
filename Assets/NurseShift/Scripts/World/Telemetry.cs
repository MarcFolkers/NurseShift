using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace NurseShift
{
    /// <summary>
    /// Cardiac telemetry: the central monitor wall above the station desk, the 2D close-up (TelemetryOverlay)
    /// and the little transmitter boxes on monitored beds. The rules live in ShiftSim (telemetry section).
    /// </summary>
    public static class Telemetry
    {
        /// <summary>Centre of the monitor bank on the station's back wall (wall face at z = -3.45), facing +z.</summary>
        public static readonly Vector3 WallCentre = new Vector3(-1.55f, 2.17f, -3.45f);
        public static readonly Vector2 WallSize = new Vector2(2.86f, 1.0f);

        public static TelemetryWall Install(WardView ward, ShiftSim sim, Transform canvas)
        {
            var go = new GameObject("Central monitor");
            go.transform.SetParent(ward.root, false);
            var wall = go.AddComponent<TelemetryWall>();
            wall.Build(ward, sim);
            var overlay = canvas.gameObject.AddComponent<TelemetryOverlay>();
            overlay.Init(sim, wall, canvas);
            wall.overlay = overlay;
            return wall;
        }
    }

    /// <summary>Scrolling waveform for one patient (ECG-like, artefact, VF or a flat line).</summary>
    public class TeleWave
    {
        public enum Mode { Flat, Sinus, Motion, VF }
        public const int N = 160;
        public const float Rate = 64f;   // samples per second: N / Rate = 2.5 s on screen

        public readonly float[] v = new float[N];
        public int head;                 // next write index = oldest sample
        public float hr = 75f;
        public float beatFlash;          // 1 on the R wave, decays
        float acc, phase, t;
        readonly int seed;

        public TeleWave(int seed) { this.seed = seed; phase = (seed * 0.37f) % 1f; }

        /// <summary>i = 0 is the oldest sample, N-1 the newest.</summary>
        public float At(int i) => v[(head + i) % N];

        static float G(float x, float mu, float w) { float d = (x - mu) / w; return Mathf.Exp(-d * d); }

        static float Ecg(float x)
            => 0.10f * G(x, 0.16f, 0.035f) - 0.12f * G(x, 0.27f, 0.014f) + 1.0f * G(x, 0.30f, 0.016f)
             - 0.28f * G(x, 0.33f, 0.016f) + 0.25f * G(x, 0.56f, 0.055f);

        public void Step(float dt, Mode mode)
        {
            beatFlash = Mathf.Max(0f, beatFlash - dt * 4f);
            acc += dt * Rate;
            int n = (int)acc;
            acc -= n;
            if (n > N) n = N;
            float step = Mathf.Clamp(hr, 20f, 220f) / 60f / Rate;
            for (int i = 0; i < n; i++)
            {
                t += 1f / Rate;
                float s;
                switch (mode)
                {
                    case Mode.Sinus:
                    case Mode.Motion:
                    {
                        float np = phase + step;
                        if (phase < 0.3f && np >= 0.3f) beatFlash = 1f;
                        float a = Ecg(np % 1f), b = Ecg((phase + step * 0.5f) % 1f);
                        s = Mathf.Abs(a) >= Mathf.Abs(b) ? a : b;
                        phase = np % 1f;
                        s += (Mathf.PerlinNoise(seed * 7.1f, t * 3f) - 0.5f) * 0.04f;
                        if (mode == Mode.Motion)
                            s += (Mathf.PerlinNoise(seed * 1.3f, t * 9f) - 0.5f) * 1.5f + (Mathf.PerlinNoise(seed * 2.9f + 3f, t * 23f) - 0.5f) * 0.6f;
                        break;
                    }
                    case Mode.VF:
                        s = 0.42f * Mathf.Sin(t * 2f * Mathf.PI * 5.2f + 1.3f * Mathf.Sin(t * 1.7f)) * (0.55f + 0.45f * Mathf.PerlinNoise(seed, t * 0.8f))
                          + 0.12f * Mathf.Sin(t * 37f) + 0.1f;
                        if (s > 0.3f) beatFlash = 1f;
                        break;
                    default:
                        s = (Mathf.PerlinNoise(seed * 4.7f, t * 2f) - 0.5f) * 0.02f;
                        break;
                }
                v[head] = s;
                head = (head + 1) % N;
            }
        }
    }

    /// <summary>What one monitor tile shows. Shared by the wall and the 2D overlay so they never disagree.</summary>
    public struct TeleView
    {
        public bool empty, inactive, monitored, live, flash, bell, summary;
        public Color accent;
        public string title, status, sub;
        public string hr, spo2, rr;          // monitored: numbers; not monitored: NEWS / last obs / age
        public string hrLabel, spo2Label, rrLabel;
        public Color hrColor, spo2Color, rrColor;
        public TeleWave.Mode mode;
    }

    public class TelemetryWall : MonoBehaviour
    {
        public static TelemetryWall Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        public const int TileCount = 8;   // seven beds and a summary tile

        [System.NonSerialized] public ShiftSim sim;
        [System.NonSerialized] public WardView ward;
        [System.NonSerialized] public TelemetryOverlay overlay;

        readonly Dictionary<Patient, TeleWave> waves = new Dictionary<Patient, TeleWave>();
        readonly Dictionary<Patient, BedTag> tags = new Dictionary<Patient, BedTag>();
        public readonly TeleView[] views = new TeleView[TileCount];

        class Tile
        {
            public Material bg, stripe, line, bell;
            public GameObject bellGo;
            public LineRenderer lr;
            public Vector3[] pts;
            public TextMeshPro title, status, hr, spo2, rr;
            public Patient patient;
        }

        class BedTag
        {
            public GameObject go;
            public Material led;
        }

        Tile[] tiles;
        TextMeshPro headLeft, headRight;
        Light glow;
        float refresh;

        static readonly Color ScreenDark = new Color(0.035f, 0.06f, 0.1f);

        // ================================================================== build

        public void Build(WardView w, ShiftSim s)
        {
            Instance = this;
            ward = w;
            sim = s;
            var root = transform;
            root.localPosition = Telemetry.WallCentre;
            root.localEulerAngles = new Vector3(0, 180f, 0); // local -z faces the station; local +x is the viewer's right

            // housing, bezel, glass
            NurseShift.Build.Box(root, new Vector3(0, 0, 0.03f - 0.06f), new Vector3(Telemetry.WallSize.x, Telemetry.WallSize.y, 0.06f), Palette.Shadow, default, 0.6f);
            NurseShift.Build.Box(root, new Vector3(0, 0, -0.063f), new Vector3(2.8f, 0.94f, 0.006f), Palette.MetalDark, default, 0.7f);
            NurseShift.Build.Quad(root, new Vector3(0, 0, -0.067f), new Vector2(2.74f, 0.88f), Mats.Get(Palette.Black, 0.92f));
            // wall bracket and a soft light strip underneath
            NurseShift.Build.Box(root, new Vector3(0, 0.53f, -0.02f), new Vector3(1.2f, 0.06f, 0.04f), Palette.MetalDark);
            var strip = NurseShift.Build.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.505f, -0.05f), new Vector3(2.7f, 0.012f, 0.02f), Mats.Glow(Palette.Cyan, 1.6f));
            strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            glow = NurseShift.Build.PointLight(root, new Vector3(0, -0.25f, -0.6f), Palette.Screen, 0.35f, 2.8f);

            // header line
            headLeft = Txt(root, new Vector3(-0.7f, 0.385f, -0.076f), new Vector2(1.3f, 0.08f), 0.42f, Palette.Cyan, TextAlignmentOptions.MidlineLeft);
            headLeft.text = "<b>" + L.T("CENTRAL MONITORING") + "</b>  ·  " + L.T("WARD 4B");
            headLeft.characterSpacing = 4;
            headRight = Txt(root, new Vector3(0.7f, 0.385f, -0.076f), new Vector2(1.3f, 0.08f), 0.42f, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            var line = NurseShift.Build.Quad(root, new Vector3(0, 0.335f, -0.072f), new Vector2(2.66f, 0.004f), Mats.Glow(Palette.PanelLine, 1.2f));

            tiles = new Tile[TileCount];
            for (int i = 0; i < TileCount; i++)
            {
                int c = i % 4, r = i / 4;
                var pos = new Vector3(-1.005f + 0.67f * c, 0.14f - 0.38f * r, 0);
                tiles[i] = BuildTile(root, pos, i);
            }
            for (int i = 0; i < TileCount; i++) views[i] = Describe(sim, PatientInBed(sim, i), i);
            RefreshTiles();

            // E: open the close-up
            var focus = root.parent ? root.parent.TransformPoint(new Vector3(-1.9f, 1.2f, 0.1f)) : new Vector3(-1.9f, 1.2f, 0.1f);   // read from the front of the desk
            SimpleInteractable.Make(root.parent, "Central monitor (use)", focus,
                () =>
                {
                    bool alarm = false;
                    foreach (var p in sim.patients) if (p.onTelemetry && p.Active && p.teleLevel == 2 && !p.teleAcked) alarm = true;
                    return alarm
                        ? $"<color={UIKit.Hex(Palette.Critical)}>" + L.T("Central monitor is alarming") + $"</color>  ·  <color={UIKit.Hex(Palette.TextDim)}>" + L.T("read it") + "</color>"
                        : L.T("Central monitor") + $"  ·  <color={UIKit.Hex(Palette.TextDim)}>" + L.F("telemetry, {0} of {1} boxes in use", sim.TelemetryInUse, sim.telemetrySlots) + "</color>";
                },
                () =>
                {
                    if (TelemetryOverlay.IsOpen || TelemetryOverlay.closedFrame == Time.frameCount) return;
                    if (overlay) overlay.Show();
                }, 2.1f);
        }

        Tile BuildTile(Transform root, Vector3 pos, int index)
        {
            var t = new Tile();
            var tr = new GameObject("Tile " + (index + 1)).transform;
            tr.SetParent(root, false);
            tr.localPosition = pos;

            t.bg = Mats.Glow(ScreenDark, 1f);
            NurseShift.Build.Quad(tr, new Vector3(0, 0, -0.07f), new Vector2(0.65f, 0.36f), t.bg);
            t.stripe = Mats.Glow(Palette.Stale, 1f);
            NurseShift.Build.Quad(tr, new Vector3(-0.316f, 0, -0.073f), new Vector2(0.014f, 0.34f), t.stripe);

            t.title = Txt(tr, new Vector3(-0.02f, 0.135f, -0.076f), new Vector2(0.55f, 0.07f), 0.5f, Palette.Text, TextAlignmentOptions.MidlineLeft);
            t.title.enableAutoSizing = true; t.title.fontSizeMin = 0.3f; t.title.fontSizeMax = 0.5f;
            t.status = Txt(tr, new Vector3(-0.02f, 0.08f, -0.076f), new Vector2(0.55f, 0.05f), 0.3f, Palette.TextDim, TextAlignmentOptions.MidlineLeft);
            t.status.characterSpacing = 2;

            t.hr = Txt(tr, new Vector3(0.19f, -0.005f, -0.076f), new Vector2(0.24f, 0.1f), 0.9f, Palette.Good, TextAlignmentOptions.MidlineRight);
            t.hr.fontStyle = FontStyles.Bold;
            t.spo2 = Txt(tr, new Vector3(0.19f, -0.09f, -0.076f), new Vector2(0.24f, 0.06f), 0.52f, Palette.Cyan, TextAlignmentOptions.MidlineRight);
            t.spo2.fontStyle = FontStyles.Bold;
            t.rr = Txt(tr, new Vector3(0.19f, -0.145f, -0.076f), new Vector2(0.24f, 0.05f), 0.42f, Palette.Text, TextAlignmentOptions.MidlineRight);
            t.rr.fontStyle = FontStyles.Bold;

            t.bell = Mats.Glow(Palette.Accent, 3f);
            t.bellGo = NurseShift.Build.Prim(PrimitiveType.Sphere, tr, new Vector3(0.29f, 0.14f, -0.08f), Vector3.one * 0.03f, t.bell);
            t.bellGo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            t.bellGo.SetActive(false);

            var lgo = new GameObject("Wave");
            lgo.transform.SetParent(tr, false);
            lgo.transform.localPosition = new Vector3(0, 0, -0.077f);
            t.lr = lgo.AddComponent<LineRenderer>();
            t.lr.useWorldSpace = false;
            t.lr.alignment = LineAlignment.TransformZ;
            t.lr.positionCount = TeleWave.N;
            t.lr.widthMultiplier = 0.0065f;
            t.lr.numCapVertices = 0;
            t.lr.numCornerVertices = 0;
            t.lr.shadowCastingMode = ShadowCastingMode.Off;
            t.lr.receiveShadows = false;
            t.line = Mats.Glow(Palette.Good, 2.2f);
            t.line.SetFloat("_Cull", 0f);
            t.lr.sharedMaterial = t.line;
            t.pts = new Vector3[TeleWave.N];
            for (int i = 0; i < TeleWave.N; i++) t.pts[i] = new Vector3(Mathf.Lerp(-0.3f, 0.06f, i / (float)(TeleWave.N - 1)), -0.06f, 0);
            t.lr.SetPositions(t.pts);
            t.lr.enabled = false;
            return t;
        }

        static TextMeshPro Txt(Transform parent, Vector3 pos, Vector2 size, float fontSize, Color c, TextAlignmentOptions align)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            if (UIKit.Font) tmp.font = UIKit.Font;
            tmp.fontSize = fontSize;
            tmp.color = c;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.rectTransform.sizeDelta = size;
            tmp.text = "";
            return tmp;
        }

        // ================================================================== state

        public static Patient PatientInBed(ShiftSim sim, int bed)
        {
            Patient found = null;
            foreach (var p in sim.patients) if (p.bedIndex == bed) found = p;
            return found;
        }

        public TeleWave WaveOf(Patient p)
        {
            if (p == null) return null;
            if (!waves.TryGetValue(p, out var w)) { w = new TeleWave(p.id + 1); waves[p] = w; }
            return w;
        }

        public static TeleWave.Mode ModeOf(ShiftSim sim, Patient p)
        {
            if (p == null || !p.TeleLive(sim.minute)) return TeleWave.Mode.Flat;
            if (p.inArrest) return TeleWave.Mode.VF;
            if (p.teleArtefact == TeleArtefact.Motion) return TeleWave.Mode.Motion;
            return TeleWave.Mode.Sinus;
        }

        static string Hex(Color c) => UIKit.Hex(c);

        /// <summary>Everything a tile needs to show for a bed (index 7 is the summary tile).</summary>
        public static TeleView Describe(ShiftSim sim, Patient p, int bed)
        {
            var v = new TeleView { hr = "", spo2 = "", rr = "", hrLabel = "", spo2Label = "", rrLabel = "", sub = "", status = "", hrColor = Palette.Good, spo2Color = Palette.Cyan, rrColor = Palette.Text, mode = TeleWave.Mode.Flat };
            if (bed == TileCount - 1 && p == null)
            {
                var t = sim.telemetry;
                v.summary = true;
                v.title = L.T("Telemetry");
                int used = sim.TelemetryInUse;
                v.status = used == 0 ? L.T("ALL BOXES IN THE DOCK") : L.F("{0} OF {1} BOXES IN USE", used, sim.telemetrySlots);
                v.sub = L.T("Put a patient on from the bedside (E)");
                v.accent = used > 0 ? Palette.Cyan : Palette.Stale;
                v.hrLabel = L.T("BOXES"); v.hr = $"{sim.TelemetryFree}"; v.hrColor = Palette.Cyan;
                v.spo2Label = L.T("ALARMS"); v.spo2 = $"{t.alarms}"; v.spo2Color = Palette.High;
                v.rrLabel = L.T("FALSE"); v.rr = $"{t.falseAlarms}"; v.rrColor = Palette.TextDim;
                return v;
            }
            v.title = p == null ? $"<b>{bed + 1}</b>" : $"<b>{bed + 1}</b>  {p.name}";
            if (p == null)
            {
                v.empty = true;
                v.status = L.T("EMPTY BED");
                v.accent = Palette.A(Palette.Stale, 0.5f);
                return v;
            }
            v.sub = p.diagnosis;
            v.bell = p.Active && p.callBell;
            if (p.dead)
            {
                v.inactive = true;
                v.status = L.F("DIED {0}", ShiftSim.Clock(p.deathMinute));
                v.accent = Palette.Stale;
                return v;
            }
            if (p.icu)
            {
                v.inactive = true;
                v.status = L.T("TRANSFERRED TO ICU");
                v.accent = Palette.Calm;
                return v;
            }
            if (p.onTelemetry)
            {
                v.monitored = true;
                v.hrLabel = L.T("HR"); v.spo2Label = "SpO2"; v.rrLabel = L.T("RR");
                if (p.leadsOff)
                {
                    v.status = L.T("LEADS OFF  ·  NO SIGNAL");
                    v.accent = Palette.Warn;
                    v.flash = true;
                    v.hr = "---"; v.spo2 = "---"; v.rr = "---";
                    v.hrColor = v.spo2Color = v.rrColor = Palette.Stale;
                    return v;
                }
                if (p.TelePairing(sim.minute))
                {
                    v.status = L.T("CONNECTING...");
                    v.accent = Palette.Cyan;
                    v.hr = "--"; v.spo2 = "--"; v.rr = "--";
                    v.hrColor = v.spo2Color = v.rrColor = Palette.Stale;
                    return v;
                }
                v.live = true;
                v.mode = ModeOf(sim, p);
                sim.TeleReading(p, out var hr, out var spo2, out var rr);
                if (p.inArrest)
                {
                    v.status = p.dnacpr ? L.T("NO OUTPUT  ·  DNACPR") : L.T("VF  ·  CARDIAC ARREST");
                    v.accent = Palette.Critical;
                    v.flash = !p.dnacpr;
                    v.hr = "VF"; v.spo2 = "--"; v.rr = "--";
                    v.hrColor = Palette.Critical; v.spo2Color = v.rrColor = Palette.Stale;
                    return v;
                }
                v.hr = Mathf.RoundToInt(hr).ToString();
                v.spo2 = Mathf.RoundToInt(spo2) + "%";
                v.rr = Mathf.RoundToInt(rr).ToString();
                string what = ShiftSim.TeleWhat(p, hr, spo2, rr);
                if (p.teleLevel == 2)
                {
                    v.accent = Palette.Critical;
                    v.flash = !p.teleAcked;
                    v.status = p.teleAcked ? L.T("ALARM  ·  ANSWERED") : L.F("ALARM  ·  {0}", what);
                }
                else if (p.teleLevel == 1)
                {
                    v.accent = Palette.Warn;
                    v.status = L.F("ADVISORY  ·  {0}", what);
                }
                else
                {
                    v.accent = Palette.Good;
                    v.status = L.T("TELEMETRY  ·  MONITORING");
                }
                // colour each number by its own limits
                v.hrColor = (hr >= 125f || hr <= 42f) ? Palette.Critical : (hr >= 108f || hr <= 50f) ? Palette.Warn : Palette.Good;
                v.spo2Color = spo2 <= (p.scale2 ? 84f : 90f) ? Palette.Critical : spo2 <= (p.scale2 ? 86f : 93f) ? Palette.Warn : Palette.Cyan;
                v.rrColor = (rr >= (p.scale2 ? 28f : 25f) || rr <= 8f) ? Palette.Critical : rr >= (p.scale2 ? 25f : 22f) ? Palette.Warn : Palette.Text;
                return v;
            }

            // not monitored: the last NEWS2 the team knows about
            bool stale = p.ObsStale(sim.minute);
            v.accent = Palette.ForNews(p.observedNews, stale || !p.hasObs);
            v.status = p.inArrest ? L.T("NOT MONITORED  ·  EMERGENCY") : L.T("NOT MONITORED");
            if (p.inArrest) { v.accent = Palette.Critical; v.flash = true; }
            v.hrLabel = "NEWS2"; v.spo2Label = L.T("LAST OBS"); v.rrLabel = L.T("AGE");
            v.hr = p.hasObs ? (stale ? "?" : p.observedNews.ToString()) : "-";
            v.hrColor = v.accent;
            v.spo2 = p.hasObs ? ShiftSim.Clock(p.lastObsMin) : L.T("none");
            v.spo2Color = Palette.Text;
            v.rr = p.hasObs ? $"{Mathf.RoundToInt(p.ObsAge(sim.minute))}m" : "-";
            v.rrColor = stale ? Palette.High : Palette.TextDim;
            return v;
        }

        /// <summary>Flashing colour for a tile this frame.</summary>
        public static float FlashAmount(TeleView v)
        {
            if (!v.flash) return 0f;
            float speed = v.accent == Palette.Warn ? 1.5f : 3f;
            return Mathf.Sin(Time.unscaledTime * speed * Mathf.PI * 2f) > 0f ? 1f : 0f;
        }

        // ================================================================== update

        void Update()
        {
            if (sim == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            // waveforms (they keep running while time is paused, like a real monitor)
            foreach (var p in sim.patients)
            {
                var w = WaveOf(p);
                w.Step(dt, ModeOf(sim, p));
            }

            refresh -= dt;
            if (refresh <= 0f)
            {
                refresh = 0.25f;
                for (int i = 0; i < TileCount; i++) views[i] = Describe(sim, PatientInBed(sim, i), i);
                foreach (var p in sim.patients)
                    if (sim.TeleReading(p, out var hr, out _, out _)) WaveOf(p).hr = p.inArrest ? 0f : hr;
                RefreshTiles();
            }

            bool anyAlarm = false;
            for (int i = 0; i < TileCount; i++)
            {
                var t = tiles[i];
                var v = views[i];
                float f = FlashAmount(v);
                if (v.flash && v.accent == Palette.Critical) anyAlarm = true;
                Color bg = Color.Lerp(ScreenDark, v.accent * 0.5f, v.flash ? 0.15f + 0.45f * f : v.live && v.accent != Palette.Good ? 0.12f : 0.03f);
                Mats.SetGlow(t.bg, bg, 1.2f);
                Mats.SetGlow(t.stripe, v.accent, v.empty ? 0.4f : 1.4f + f * 1.5f);
                t.bellGo.SetActive(v.bell && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f);

                bool showWave = t.patient != null && v.monitored && !v.inactive;
                t.lr.enabled = showWave;
                if (showWave)
                {
                    var w = WaveOf(t.patient);
                    for (int k = 0; k < TeleWave.N; k++)
                        t.pts[k].y = -0.065f + Mathf.Clamp(w.At(k), -0.6f, 1.1f) * 0.085f;
                    t.lr.SetPositions(t.pts);
                    Color lc = v.mode == TeleWave.Mode.VF ? Palette.Critical : v.live ? Palette.Good : Palette.Stale;
                    Mats.SetGlow(t.line, lc, v.live ? 2.4f : 0.8f);
                }
            }
            if (glow)
            {
                bool on = anyAlarm && Mathf.Sin(Time.unscaledTime * 6f * Mathf.PI) > 0f;
                glow.color = on ? Palette.Critical : Palette.Screen;
                glow.intensity = on ? 0.9f : 0.35f;
            }

            UpdateBedTags();
        }

        void RefreshTiles()
        {
            headRight.text = L.F("TELE {0}/{1}", sim.TelemetryInUse, sim.telemetrySlots) + $"   <color={Hex(Palette.Text)}><b>{sim.Now}</b></color>";
            for (int i = 0; i < TileCount; i++)
            {
                var t = tiles[i];
                var v = views[i];
                t.patient = PatientInBed(sim, i);
                t.title.text = v.title ?? "";
                t.title.color = v.empty || v.inactive ? Palette.TextDim : Palette.Text;
                t.status.text = v.status;
                t.status.color = v.empty ? Palette.A(Palette.TextDim, 0.6f) : v.accent;
                t.hr.text = Num(v.hrLabel, v.hr);
                t.hr.color = v.hrColor;
                t.spo2.text = Num(v.spo2Label, v.spo2);
                t.spo2.color = v.spo2Color;
                t.rr.text = Num(v.rrLabel, v.rr);
                t.rr.color = v.rrColor;
                // smaller text for clock-like values on unmonitored tiles
                t.spo2.fontSize = v.monitored ? 0.52f : 0.4f;
            }
        }

        static string Num(string label, string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return string.IsNullOrEmpty(label) ? value : $"<size=45%><color=#8C9BB8>{label}</color></size> {value}";
        }

        // ================================================================== bedside boxes

        void UpdateBedTags()
        {
            foreach (var p in sim.patients)
            {
                bool on = p.onTelemetry && p.Active;
                tags.TryGetValue(p, out var tag);
                if (!on)
                {
                    if (tag != null && tag.go && tag.go.activeSelf) tag.go.SetActive(false);
                    continue;
                }
                if (tag == null || !tag.go)
                {
                    var bed = ward ? ward.BedOf(p) : null;
                    if (!bed) continue;
                    tag = BuildTag(bed);
                    tags[p] = tag;
                }
                if (!tag.go.activeSelf) tag.go.SetActive(true);

                Color c; float k;
                float tt = Time.unscaledTime;
                if (p.TelePairing(sim.minute)) { c = Palette.Cyan; k = Mathf.Repeat(tt * 4f, 1f) < 0.5f ? 3f : 0.4f; }
                else if (p.leadsOff) { c = Palette.Warn; k = Mathf.Repeat(tt * 1.5f, 1f) < 0.5f ? 3.5f : 0.3f; }
                else if (p.teleLevel == 2) { c = Palette.Critical; k = Mathf.Repeat(tt * 3f, 1f) < 0.5f ? 4f : 0.5f; }
                else
                {
                    c = p.teleLevel == 1 ? Palette.Warn : Palette.Good;
                    k = 1.2f + 3f * WaveOf(p).beatFlash;
                }
                Mats.SetGlow(tag.led, c, k);
            }
        }

        static BedTag BuildTag(BedView bed)
        {
            var tag = new BedTag();
            var root = new GameObject("Telemetry box").transform;
            root.SetParent(bed.transform, false);
            tag.go = root.gameObject;
            // transmitter clipped to the mattress edge on the nurse's side, three leads under the blanket
            var a = new Vector3(0.545f, 0.9f, 0.45f);
            Shadowless(NurseShift.Build.Box(root, a, new Vector3(0.05f, 0.14f, 0.09f), Palette.Linen, default, 0.6f));
            Shadowless(NurseShift.Build.Box(root, a + new Vector3(-0.02f, 0.08f, 0), new Vector3(0.05f, 0.015f, 0.04f), Palette.MetalDark));
            Shadowless(NurseShift.Build.Prim(PrimitiveType.Cube, root, a + new Vector3(0.026f, -0.02f, 0), new Vector3(0.004f, 0.035f, 0.06f), Mats.Glow(Palette.Screen, 1.2f)));
            tag.led = Mats.Glow(Palette.Good, 2f);
            Shadowless(NurseShift.Build.Prim(PrimitiveType.Sphere, root, a + new Vector3(0.026f, 0.04f, 0), Vector3.one * 0.024f, tag.led));
            var top = a + new Vector3(0, 0.07f, 0);
            Lead(root, top, new Vector3(0.38f, 1.1f, 0.5f), Palette.Linen);
            Lead(root, top, new Vector3(0.36f, 1.1f, 0.36f), Palette.Critical * 0.9f);
            Lead(root, top, new Vector3(0.4f, 1.08f, 0.26f), Palette.Good * 0.85f);
            root.gameObject.SetActive(false);
            return tag;
        }

        static void Lead(Transform root, Vector3 a, Vector3 b, Color c)
        {
            var d = b - a;
            var go = NurseShift.Build.Box(root, (a + b) * 0.5f, new Vector3(0.006f, 0.006f, d.magnitude), c, Quaternion.LookRotation(d).eulerAngles);
            Shadowless(go);
        }

        static void Shadowless(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
