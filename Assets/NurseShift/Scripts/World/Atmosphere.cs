using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// Small things that make the night feel lived in: a radio on the station desk playing a soft lo-fi loop,
    /// rain on some nights, and a sunrise in the windows between 06:00 and 07:00.
    /// Everything is built under its own root next to the ward (not under ward.root), so DayNight's snapshot never
    /// sees it, and the ward's own lights and materials are only touched while the shift runs at night (after the
    /// title screen, where DayNight can still switch the look).
    /// </summary>
    public static class Atmosphere
    {
        const string RadioKey = "NurseShift.Radio";
        public const float RainChance = 0.4f;

        static AtmosphereRuntime current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { current = null; }

        /// <summary>Is it raining? Rolled once per scene (40%), only ever true with the night look.</summary>
        public static bool Raining => current && current.rainy && current.NightLook;

        /// <summary>The night look is on: a career night, or a free shift with DayNight set to Night.</summary>
        public static bool NightLook => Campaign.InCareerNight || DayNight.Mode == TimeOfDay.Night;

        public static bool RadioOn
        {
            get => PlayerPrefs.GetInt(RadioKey, 1) == 1;
            set { PlayerPrefs.SetInt(RadioKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Call once after WardView.Init (e.g. next to WorldInteractions.Create).</summary>
        public static void Install(WardView ward, ShiftSim sim)
        {
            if (!ward || ward.root == null || sim == null) return;
            var go = new GameObject("Atmosphere");
            go.transform.SetParent(ward.transform, false);
            go.transform.SetPositionAndRotation(ward.root.position, ward.root.rotation);
            current = go.AddComponent<AtmosphereRuntime>();
            current.Init(ward, sim);
        }
    }

    public class AtmosphereRuntime : MonoBehaviour
    {
        const int Rate = 22050;

        WardView ward;
        ShiftSim sim;
        Transform root;
        public bool rainy;

        public bool NightLook => Atmosphere.NightLook;

        // ---- radio
        AudioSource radio;
        Material dialMat;
        float radioLevel;

        // ---- rain
        AudioSource rainAudio;
        Material streakMat, dropMat;
        readonly List<Renderer> rainQuads = new List<Renderer>();
        float rainLevel;
        float streakScroll, dropScroll;

        // ---- dawn
        Material dawnMat;
        readonly List<Renderer> dawnQuads = new List<Renderer>();
        readonly Dictionary<Material, Color> skyBase = new Dictionary<Material, Color>();
        Light dawnSun;
        readonly List<Light> dawnFill = new List<Light>();
        bool touched;               // ward lights / sky colours currently modified by us
        float moonBase = -1f;
        Color ambSkyBase, ambEqBase;
        readonly List<Renderer> shafts = new List<Renderer>();
        readonly List<bool> shaftsBase = new List<bool>();

        public void Init(WardView w, ShiftSim s)
        {
            ward = w;
            sim = s;
            root = transform;
            rainy = Random.value < Atmosphere.RainChance;   // only shown while the night look is on

            BuildRadio();
            BuildWindows();
            BuildDawnLights();

            rainAudio = gameObject.AddComponent<AudioSource>();
            rainAudio.clip = RainClip();
            rainAudio.loop = true;
            rainAudio.playOnAwake = false;
            rainAudio.spatialBlend = 0f;
            rainAudio.volume = 0f;
            rainAudio.priority = 160;
            rainAudio.Play();
        }

        // ================================================================== radio

        void BuildRadio()
        {
            // station desk top is y = 1.045; the red mug sits at (-2.1, -0.2), the left monitor at x = -1.6
            var r = new GameObject("Radio").transform;
            r.SetParent(root, false);
            r.localPosition = new Vector3(-2.27f, 1.045f, -0.03f);
            r.localEulerAngles = new Vector3(0, 14f, 0);   // turned a little towards the middle of the desk

            var body = new Color(0.47f, 0.60f, 0.56f);
            var cream = new Color(0.90f, 0.87f, 0.78f);
            Small(Build.Box(r, new Vector3(0, 0.065f, 0), new Vector3(0.24f, 0.13f, 0.1f), body, default, 0.45f));
            Small(Build.Box(r, new Vector3(0, 0.002f, 0), new Vector3(0.23f, 0.006f, 0.09f), Palette.Shadow));          // feet strip
            // speaker grille: dark panel with cream slats
            Small(Build.Box(r, new Vector3(-0.05f, 0.065f, -0.049f), new Vector3(0.115f, 0.095f, 0.004f), Palette.Shadow));
            for (int i = 0; i < 5; i++)
                Small(Build.Box(r, new Vector3(-0.05f, 0.03f + i * 0.018f, -0.052f), new Vector3(0.105f, 0.005f, 0.003f), cream * 0.8f));
            // tuning dial (glows while it plays)
            dialMat = Mats.Glow(Palette.LampWarm, 1.6f);
            Small(Build.Prim(PrimitiveType.Cube, r, new Vector3(0.06f, 0.088f, -0.051f), new Vector3(0.085f, 0.03f, 0.004f), dialMat));
            Small(Build.Box(r, new Vector3(0.045f, 0.088f, -0.054f), new Vector3(0.003f, 0.026f, 0.002f), Palette.Critical));   // needle
            // knobs
            Small(Build.Cyl(r, new Vector3(0.035f, 0.038f, -0.056f), new Vector3(0.026f, 0.007f, 0.026f), cream, new Vector3(90, 0, 0)));
            Small(Build.Cyl(r, new Vector3(0.087f, 0.038f, -0.056f), new Vector3(0.026f, 0.007f, 0.026f), cream, new Vector3(90, 0, 0)));
            // carry handle and telescopic aerial
            Small(Build.Box(r, new Vector3(-0.07f, 0.14f, 0), new Vector3(0.012f, 0.02f, 0.02f), Palette.MetalDark));
            Small(Build.Box(r, new Vector3(0.07f, 0.14f, 0), new Vector3(0.012f, 0.02f, 0.02f), Palette.MetalDark));
            Small(Build.Box(r, new Vector3(0, 0.152f, 0), new Vector3(0.152f, 0.008f, 0.02f), Palette.MetalDark));
            Small(Build.Cyl(r, new Vector3(0.13f, 0.24f, 0.03f), new Vector3(0.005f, 0.11f, 0.005f), Palette.Metal, new Vector3(0, 0, -18f)));

            radio = r.gameObject.AddComponent<AudioSource>();
            radio.clip = LofiClip();
            radio.loop = true;
            radio.playOnAwake = false;
            radio.spatialBlend = 1f;
            radio.rolloffMode = AudioRolloffMode.Linear;
            radio.minDistance = 0.8f;
            radio.maxDistance = 6f;
            radio.dopplerLevel = 0f;
            radio.spread = 60f;
            radio.volume = 0f;
            radio.priority = 150;
            radioLevel = Atmosphere.RadioOn ? 1f : 0f;
            radio.Play();
            SetDial(Atmosphere.RadioOn ? 1f : 0f);

            string Dim(string s) => "<color=" + UIKit.Hex(Palette.TextDim) + ">" + s + "</color>";
            SimpleInteractable.Make(root, "Radio switch", r.TransformPoint(new Vector3(0, 0.09f, 0)),
                () => Atmosphere.RadioOn ? L.T("Turn the radio off") + "  ·  " + Dim(L.T("something soft for the small hours")) : L.T("Turn the radio on") + "  ·  " + Dim(L.T("very quietly")),
                () =>
                {
                    Atmosphere.RadioOn = !Atmosphere.RadioOn;
                    sim.Play("click");
                }, 1.6f);
        }

        void SetDial(float k)
        {
            if (dialMat) Mats.SetGlow(dialMat, Color.Lerp(Palette.Shadow, Palette.LampWarm, k), Mathf.Lerp(0.15f, 1.6f, k));
        }

        static GameObject Small(GameObject go)
        {
            var rr = go.GetComponent<Renderer>();
            if (rr) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ================================================================== windows: rain and sunrise

        void BuildWindows()
        {
            streakMat = Mats.Additive(StreakTex(), new Color(0.75f, 0.82f, 0.95f, 0.22f));
            dropMat = Mats.Additive(DropTex(), new Color(0.8f, 0.86f, 1f, 0.3f));
            dawnMat = Mats.Additive(DawnTex(), new Color(1f, 1f, 1f, 0f));
            var b = ward.builder;
            if (b == null) return;

            foreach (var sky in b.skyQuads)
            {
                if (!sky) continue;
                var wall = sky.transform.parent;
                if (!wall) continue;
                var lp = sky.transform.localPosition;
                float outside = Mathf.Sign(lp.z);
                if (Mathf.Approximately(lp.z, 0f)) outside = 1f;
                var size = new Vector2(sky.transform.localScale.x, sky.transform.localScale.y) / 1.6f;   // the window opening
                var centre = new Vector3(lp.x, lp.y - 0.2f, 0f);
                var rot = sky.transform.rotation;

                // sunrise glow: just in front of the night sky backdrop
                dawnQuads.Add(Place(dawnMat, wall, new Vector3(lp.x, lp.y, lp.z * 0.9f), new Vector2(sky.transform.localScale.x, sky.transform.localScale.y), rot, "Dawn glow"));
                // falling rain between the glass and the backdrop, droplets on the glass
                rainQuads.Add(Place(streakMat, wall, new Vector3(centre.x, centre.y, lp.z * 0.45f), size * 1.35f, rot, "Rain"));
                rainQuads.Add(Place(dropMat, wall, new Vector3(centre.x, centre.y, outside * 0.025f), size * 0.98f, rot, "Rain on glass"));
            }
            foreach (var r in dawnQuads) r.enabled = false;
            foreach (var r in rainQuads) r.enabled = false;

            streakMat.SetTextureScale("_BaseMap", new Vector2(2.2f, 1.1f));
            dropMat.SetTextureScale("_BaseMap", new Vector2(1.6f, 1.6f));

            foreach (var s in b.moonShafts) if (s) { shafts.Add(s); shaftsBase.Add(s.enabled); }
        }

        Renderer Place(Material m, Transform wall, Vector3 wallLocal, Vector2 size, Quaternion rot, string name)
        {
            var q = Build.Quad(root, Vector3.zero, size, m);
            q.name = name;
            q.transform.SetPositionAndRotation(wall.TransformPoint(wallLocal), rot);
            var r = q.GetComponent<Renderer>();
            r.receiveShadows = false;
            return r;
        }

        void BuildDawnLights()
        {
            var go = new GameObject("Dawn sun");
            go.transform.SetParent(root, false);
            go.transform.localRotation = Quaternion.Euler(13f, 212f, 0f);   // low, through the north windows
            dawnSun = go.AddComponent<Light>();
            dawnSun.type = LightType.Directional;
            dawnSun.color = new Color(1f, 0.68f, 0.45f);
            dawnSun.intensity = 0f;
            dawnSun.shadows = LightShadows.None;
            dawnSun.enabled = false;

            // warm bounce just inside the north-facing rooms (same spots as the day rig's sky fill)
            foreach (var p in new[] { new Vector3(-12.8f, 1.7f, 9.4f), new Vector3(-6.4f, 1.7f, 9.3f), new Vector3(0f, 1.7f, 9.4f) })
            {
                var l = Build.PointLight(root, p, new Color(1f, 0.66f, 0.52f), 0f, 4.5f);
                l.name = "Dawn fill";
                l.enabled = false;
                dawnFill.Add(l);
            }
        }

        // ================================================================== update

        void Update()
        {
            if (sim == null) return;
            float dt = Time.unscaledDeltaTime;
            bool night = NightLook;
            bool live = sim.minute > 0.01f;   // the shift has started: DayNight will not switch the look any more

            // ---- radio
            bool on = Atmosphere.RadioOn;
            radioLevel = Mathf.MoveTowards(radioLevel, on ? 1f : 0f, dt * 1.5f);
            if (radio)
            {
                radio.volume = 0.5f * radioLevel * GameSettings.Curve(GameSettings.Music);
                if (radioLevel <= 0f && radio.isPlaying) radio.Pause();
                else if (radioLevel > 0f && !radio.isPlaying) radio.UnPause();
            }
            SetDial(radioLevel);

            // ---- rain (only at night)
            bool raining = rainy && night;
            rainLevel = Mathf.MoveTowards(rainLevel, raining ? 1f : 0f, dt * 0.5f);
            bool showRain = rainLevel > 0.001f;
            foreach (var r in rainQuads) if (r && r.enabled != showRain) r.enabled = showRain;
            if (showRain)
            {
                streakScroll = Mathf.Repeat(streakScroll + Time.deltaTime * 1.6f, 1f);
                dropScroll = Mathf.Repeat(dropScroll + Time.deltaTime * 0.025f, 1f);
                streakMat.SetTextureOffset("_BaseMap", new Vector2(0.13f * streakScroll, streakScroll));
                dropMat.SetTextureOffset("_BaseMap", new Vector2(0f, dropScroll));
                // gentle gusts
                float gust = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 0.15f, 3.7f);
                streakMat.SetColor("_BaseColor", new Color(0.75f, 0.82f, 0.95f, 0.22f * rainLevel * gust));
                dropMat.SetColor("_BaseColor", new Color(0.8f, 0.86f, 1f, 0.3f * rainLevel));
            }
            if (rainAudio)
            {
                float swell = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 0.1f, 9.1f);
                rainAudio.volume = 0.32f * rainLevel * swell * GameSettings.Curve(GameSettings.Ambience);
            }

            // ---- dawn: 06:00 -> 07:00 on the night shift
            float k = 0f;
            if (night && live && ShiftSim.StartHour == 23)
                k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(420f, 480f, sim.minute));
            ApplyWard(night && live, k, raining ? rainLevel : 0f);
        }

        /// <summary>Changes to the ward's own lights and sky colours. Undone the moment they no longer apply.</summary>
        void ApplyWard(bool active, float k, float rain)
        {
            bool want = active && (k > 0f || rain > 0f);
            var b = ward ? ward.builder : null;
            if (!want)
            {
                if (touched) Undo(b);
                return;
            }
            if (!touched)
            {
                touched = true;
                skyBase.Clear();
                if (b != null)
                    foreach (var s in b.skyQuads)
                    {
                        if (!s) continue;
                        var m = s.sharedMaterial;
                        if (m && m.HasProperty("_BaseColor") && !skyBase.ContainsKey(m)) skyBase[m] = m.GetColor("_BaseColor");
                    }
                moonBase = b != null && b.moon ? b.moon.intensity : -1f;
                ambSkyBase = RenderSettings.ambientSkyColor;
                ambEqBase = RenderSettings.ambientEquatorColor;
            }

            float grey = 1f - 0.45f * rain;   // a rainy sunrise is a muted one

            // sky backdrops: lift the navy towards a pale morning blue
            foreach (var kv in skyBase)
            {
                if (!kv.Key) continue;
                var o = kv.Value;
                var lifted = new Color(o.r * 1.45f + 0.06f, o.g * 1.65f + 0.08f, o.b * 1.8f + 0.12f, o.a);
                var c = Color.Lerp(o, lifted, k * (0.6f + 0.4f * grey));
                c = Color.Lerp(c, c * 0.82f, rain * (1f - k));      // rain clouds: a touch darker before dawn
                kv.Key.SetColor("_BaseColor", c);
            }

            // glow in the windows
            float glowA = 0.6f * k * grey;
            dawnMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, glowA));
            bool showGlow = glowA > 0.002f;
            foreach (var r in dawnQuads) if (r && r.enabled != showGlow) r.enabled = showGlow;

            // moon fades, warm low sun and window fill come up
            if (b != null && b.moon && moonBase >= 0f) b.moon.intensity = moonBase * (1f - 0.3f * rain) * (1f - 0.55f * k);
            dawnSun.enabled = k > 0.001f;
            dawnSun.intensity = 0.55f * k * grey;
            foreach (var l in dawnFill)
            {
                l.enabled = k > 0.001f;
                l.intensity = 0.8f * k * grey;
            }
            for (int i = 0; i < shafts.Count; i++)
                if (shafts[i]) shafts[i].enabled = shaftsBase[i] && rain < 0.5f && k < 0.6f;

            // ambient: a little warmth from the windows' side
            var warm = new Color(0.62f, 0.5f, 0.46f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambSkyBase, Color.Lerp(ambSkyBase, warm, 0.5f) * 1.12f, 0.45f * k * grey);
            RenderSettings.ambientEquatorColor = Color.Lerp(ambEqBase, Color.Lerp(ambEqBase, warm, 0.5f), 0.35f * k * grey);
        }

        void Undo(WardBuilder b)
        {
            touched = false;
            foreach (var kv in skyBase) if (kv.Key) kv.Key.SetColor("_BaseColor", kv.Value);
            skyBase.Clear();
            if (b != null && b.moon && moonBase >= 0f) b.moon.intensity = moonBase;
            moonBase = -1f;
            RenderSettings.ambientSkyColor = ambSkyBase;
            RenderSettings.ambientEquatorColor = ambEqBase;
            for (int i = 0; i < shafts.Count; i++) if (shafts[i]) shafts[i].enabled = shaftsBase[i];
            if (dawnSun) { dawnSun.enabled = false; dawnSun.intensity = 0f; }
            foreach (var l in dawnFill) if (l) { l.enabled = false; l.intensity = 0f; }
            foreach (var r in dawnQuads) if (r) r.enabled = false;
        }

        // ================================================================== textures

        /// <summary>Thin falling streaks on black (additive), tiles vertically.</summary>
        static Texture2D StreakTex()
        {
            const int w = 64, h = 128;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Rain streaks" };
            var px = new Color[w * h];
            var rnd = new System.Random(11);
            for (int i = 0; i < 42; i++)
            {
                int x = rnd.Next(w);
                int y0 = rnd.Next(h);
                int len = 10 + rnd.Next(22);
                float a = 0.35f + (float)rnd.NextDouble() * 0.65f;
                for (int k = 0; k < len; k++)
                {
                    int y = (y0 + k) % h;
                    float fade = Mathf.Sin(k / (float)len * Mathf.PI);
                    var c = px[y * w + x];
                    float v = Mathf.Max(c.a, a * fade);
                    px[y * w + x] = new Color(1f, 1f, 1f, v);
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Round droplets with a bright rim and a short trail (additive), tiles vertically.</summary>
        static Texture2D DropTex()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Rain drops" };
            var px = new Color[n * n];
            var rnd = new System.Random(23);
            for (int i = 0; i < 70; i++)
            {
                float cx = (float)rnd.NextDouble() * n, cy = (float)rnd.NextDouble() * n;
                float r = 1.2f + (float)rnd.NextDouble() * 2.6f;
                bool trail = rnd.NextDouble() < 0.3;
                int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
                int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + (trail ? 14 : 1));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int ix = ((x % n) + n) % n, iy = ((y % n) + n) % n;
                    float dx = x - cx, dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    float a = 0f;
                    if (d < 1f) a = Mathf.Lerp(0.15f, 0.75f, Mathf.SmoothStep(0.4f, 1f, d)) + (dx < 0 && dy > 0 && d < 0.5f ? 0.4f : 0f);
                    else if (trail && dy > 0 && Mathf.Abs(dx) < r * 0.35f) a = 0.18f * (1f - dy / 15f);
                    if (a <= 0f) continue;
                    var c = px[iy * n + ix];
                    px[iy * n + ix] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(c.a, a)));
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Sunrise gradient: amber at the horizon, rose, then nothing towards the top (additive).</summary>
        static Texture2D DawnTex()
        {
            const int w = 4, h = 128;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Dawn gradient" };
            var px = new Color[w * h];
            var amber = new Color(1f, 0.58f, 0.26f);
            var rose = new Color(0.95f, 0.52f, 0.58f);
            var lilac = new Color(0.52f, 0.55f, 0.85f);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color c; float a;
                if (v < 0.3f) { c = Color.Lerp(amber, rose, v / 0.3f); a = Mathf.Lerp(0.85f, 0.6f, v / 0.3f); }
                else if (v < 0.65f) { c = Color.Lerp(rose, lilac, (v - 0.3f) / 0.35f); a = Mathf.Lerp(0.6f, 0.25f, (v - 0.3f) / 0.35f); }
                else { c = lilac; a = Mathf.Lerp(0.25f, 0.05f, (v - 0.65f) / 0.35f); }
                // the bottom band is the city skyline: keep it dimmer so the buildings stay silhouettes
                if (v < 0.22f) a *= Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, v / 0.22f));
                c.a = a;
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // ================================================================== audio

        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        /// <summary>
        /// A 4-bar lo-fi loop at 72 bpm: soft electric piano chords (Fmaj7 Em7 Dm7 Cmaj7), round bass, a lazy
        /// kick and brushed snare, a few melody notes, warm low-pass and vinyl crackle. Notes wrap around the end,
        /// so the loop is seamless.
        /// </summary>
        static AudioClip LofiClip()
        {
            const float bpm = 72f;
            float beat = 60f / bpm;
            int beats = 16;
            int n = Mathf.RoundToInt(beats * beat * Rate);
            var buf = new float[n];
            var rnd = new System.Random(72);

            int[][] chords =
            {
                new[] { 53, 57, 60, 64 },   // Fmaj7
                new[] { 52, 55, 59, 62 },   // Em7
                new[] { 50, 53, 57, 60 },   // Dm7
                new[] { 48, 52, 55, 59 },   // Cmaj7
            };
            int[] bass = { 41, 40, 38, 36 };

            for (int bar = 0; bar < 4; bar++)
            {
                float t0 = bar * 4 * beat;
                // keys: on 1, and a softer re-strike on the "and" of 3, slightly strummed
                for (int i = 0; i < 4; i++)
                {
                    Keys(buf, n, t0 + i * 0.018f, Midi(chords[bar][i]), 0.11f, 2.4f);
                    Keys(buf, n, t0 + 2.5f * beat + i * 0.012f, Midi(chords[bar][i]), 0.06f, 1.4f);
                }
                // bass
                Bass(buf, n, t0, Midi(bass[bar]), 0.24f, 1.5f);
                Bass(buf, n, t0 + 2.5f * beat, Midi(bass[bar] + (bar % 2 == 0 ? 7 : 0)), 0.16f, 0.9f);
                // drums: kick on 1 and the swung "and" of 2, snare on 2 and 4, hats on swung eighths
                Kick(buf, n, t0, 0.42f);
                Kick(buf, n, t0 + 1.62f * beat, 0.28f);
                Kick(buf, n, t0 + 2f * beat, 0.36f);
                Snare(buf, n, t0 + 1f * beat, 0.12f, rnd);
                Snare(buf, n, t0 + 3f * beat, 0.12f, rnd);
                for (int e = 0; e < 8; e++)
                {
                    float sw = (e % 2 == 1) ? 0.62f : 0f;   // swing
                    Hat(buf, n, t0 + (e / 2 + (e % 2 == 1 ? sw : 0f)) * beat, e % 2 == 0 ? 0.035f : 0.022f, rnd);
                }
            }
            // a sparse melody (F major pentatonic, upper octave)
            var mel = new (float beatPos, int note, float len)[]
            {
                (0.5f, 72, 1.2f), (2f, 69, 0.8f), (3f, 67, 1.4f),
                (5.5f, 71, 1.0f), (6.5f, 67, 1.6f),
                (8.5f, 69, 0.8f), (9.5f, 72, 0.8f), (10.5f, 74, 1.8f),
                (13f, 72, 0.9f), (14f, 67, 2.2f),
            };
            foreach (var m in mel) Lead(buf, n, m.beatPos * beat, Midi(m.note), 0.07f, m.len * beat);

            // vinyl: hiss and crackle
            for (int i = 0; i < n; i++) buf[i] += ((float)rnd.NextDouble() * 2f - 1f) * 0.006f;
            for (int c = 0; c < 140; c++)
            {
                int at = rnd.Next(n);
                float amp = 0.02f + (float)rnd.NextDouble() * 0.06f;
                for (int k = 0; k < 40; k++) buf[(at + k) % n] += amp * Mathf.Exp(-k * 0.25f) * (k % 2 == 0 ? 1f : -1f);
            }

            // warm low-pass (run twice round the loop so the seam carries the filter state), soft saturation
            LowPass(buf, 2600f);
            LowPass(buf, 5200f);
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) { buf[i] = (float)System.Math.Tanh(buf[i] * 1.3f); peak = Mathf.Max(peak, Mathf.Abs(buf[i])); }
            float g = 0.75f / peak;
            for (int i = 0; i < n; i++) buf[i] *= g;

            var clip = AudioClip.Create("Radio lo-fi", n, 1, Rate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static void Keys(float[] buf, int n, float start, float f, float vol, float dur)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 1.6f);
                float trem = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                float ph = 2f * Mathf.PI * f * t;
                float tine = Mathf.Sin(ph) + 0.28f * Mathf.Sin(2f * ph) * Mathf.Exp(-t * 6f) + 0.08f * Mathf.Sin(3f * ph) * Mathf.Exp(-t * 10f);
                buf[(s0 + i) % n] += tine * env * trem * vol;
            }
        }

        static void Bass(float[] buf, int n, float start, float f, float vol, float dur)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01((dur - t) / 0.05f);
                float ph = 2f * Mathf.PI * f * t;
                buf[(s0 + i) % n] += (Mathf.Sin(ph) + 0.15f * Mathf.Sin(2f * ph)) * env * vol;
            }
        }

        static void Lead(float[] buf, int n, float start, float f, float vol, float dur)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt((dur + 0.4f) * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.03f) * (t < dur ? 1f : Mathf.Exp(-(t - dur) * 9f)) * Mathf.Exp(-t * 0.6f);
                float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5f * t) * Mathf.Clamp01(t * 2f);
                float ph = 2f * Mathf.PI * f * vib * t;
                buf[(s0 + i) % n] += (Mathf.Sin(ph) + 0.18f * Mathf.Sin(3f * ph)) * env * vol;
            }
        }

        static void Kick(float[] buf, int n, float start, float vol)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(0.35f * Rate);
            float ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float f = 48f + 80f * Mathf.Exp(-t * 28f);
                ph += 2f * Mathf.PI * f / Rate;
                buf[(s0 + i) % n] += Mathf.Sin(ph) * Mathf.Exp(-t * 9f) * vol;
            }
        }

        static void Snare(float[] buf, int n, float start, float vol, System.Random rnd)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(0.22f * Rate);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.35f;                // brushed: soft, band-limited
                float body = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 30f) * 0.4f;
                buf[(s0 + i) % n] += (lp * Mathf.Exp(-t * 14f) + body) * vol;
            }
        }

        static void Hat(float[] buf, int n, float start, float vol, System.Random rnd)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(0.05f * Rate);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                float hp = noise - prev;                   // crude high-pass
                prev = noise;
                buf[(s0 + i) % n] += hp * Mathf.Exp(-t * 70f) * vol;
            }
        }

        static void LowPass(float[] buf, float cutoff)
        {
            int n = buf.Length;
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
            float y = 0f;
            for (int i = 0; i < n; i++) y += (buf[i] - y) * a;    // warm the state up over one lap
            for (int i = 0; i < n; i++) { y += (buf[i] - y) * a; buf[i] = y; }
        }

        /// <summary>8 s of soft rain: two bands of filtered noise with slow swells and the odd drip, crossfaded into a loop.</summary>
        static AudioClip RainClip()
        {
            const float seconds = 8f, fade = 0.75f;
            int n = Mathf.RoundToInt(seconds * Rate), f = Mathf.RoundToInt(fade * Rate);
            var raw = new float[n + f];
            var rnd = new System.Random(5);
            float lo = 0f, lo2 = 0f, hiPrev = 0f, hiLp = 0f;
            float aLo = 1f - Mathf.Exp(-2f * Mathf.PI * 900f / Rate);
            float aLo2 = 1f - Mathf.Exp(-2f * Mathf.PI * 300f / Rate);
            float aHi = 1f - Mathf.Exp(-2f * Mathf.PI * 6000f / Rate);
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float w = (float)rnd.NextDouble() * 2f - 1f;
                lo += (w - lo) * aLo;
                lo2 += (lo - lo2) * aLo2;
                float body = lo - lo2;                      // ~300-900 Hz band: the wash on the glass
                hiLp += (w - hiLp) * aHi;
                float hiss = hiLp - hiPrev; hiPrev = hiLp;  // fine patter
                float swell = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t / 8f) * Mathf.Sin(2f * Mathf.PI * t / 2.9f + 1f);
                raw[i] = (body * 1.6f + hiss * 0.35f) * swell;
            }
            // drips on the sill
            for (int d = 0; d < 26; d++)
            {
                int at = rnd.Next(raw.Length - Rate / 10);
                float fr = 1800f + (float)rnd.NextDouble() * 1600f;
                float amp = 0.04f + (float)rnd.NextDouble() * 0.06f;
                int len = Rate / 12;
                for (int k = 0; k < len; k++)
                {
                    float t = k / (float)Rate;
                    float fk = fr * (1f + 0.6f * Mathf.Exp(-t * 60f));
                    raw[at + k] += Mathf.Sin(2f * Mathf.PI * fk * t) * Mathf.Exp(-t * 55f) * amp;
                }
            }
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < f)
                {
                    float x = i / (float)f;
                    data[i] = raw[i] * x + raw[n + i] * (1f - x);
                }
                else data[i] = raw[i];
            }
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float g = 0.7f / peak;
            for (int i = 0; i < n; i++) data[i] *= g;
            var clip = AudioClip.Create("Rain", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
