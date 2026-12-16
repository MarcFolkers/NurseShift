using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NurseShift
{
    public enum TimeOfDay { Night, Day }

    /// <summary>
    /// Switches the built ward between the night look (as WardBuilder makes it) and a bright, natural daytime look.
    /// Works at runtime on whatever WardBuilder produced: the first call snapshots the night state, so switching
    /// back to Night restores it exactly. Matching is by light type/height/colour, renderer name, texture size and
    /// emission, and everything falls back silently if a piece is not found.
    /// </summary>
    public static class DayNight
    {
        const string PrefKey = "NurseShift.TimeOfDay";
        static TimeOfDay mode;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; mode = TimeOfDay.Night; }

        /// <summary>The chosen shift. Read lazily from PlayerPrefs; setting it saves it.</summary>
        public static TimeOfDay Mode
        {
            get
            {
                if (!loaded) { mode = PlayerPrefs.GetInt(PrefKey, 0) == 1 ? TimeOfDay.Day : TimeOfDay.Night; loaded = true; }
                return mode;
            }
            set
            {
                mode = value; loaded = true;
                PlayerPrefs.SetInt(PrefKey, value == TimeOfDay.Day ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool IsDay => Mode == TimeOfDay.Day;

        public static string Label(TimeOfDay m) => m == TimeOfDay.Day ? L.T("Shift: Day (07:00-15:00)") : L.T("Shift: Night (23:00-07:00)");

        // ------------------------------------------------------------------ look

        internal static readonly Color SunColor = new Color(1f, 0.92f, 0.78f);
        internal static readonly Color Daylight = new Color(1f, 0.97f, 0.92f);
        internal static readonly Color SkyBlue = new Color(0.56f, 0.74f, 0.93f);

        /// <summary>Apply the look to the built ward (call after WardView.Init). Also stores the mode.</summary>
        public static void Apply(Transform wardRoot, TimeOfDay m)
        {
            Mode = m;
            if (!wardRoot) return;
            var st = wardRoot.GetComponent<DayNightState>();
            if (!st)
            {
                st = wardRoot.gameObject.AddComponent<DayNightState>();
                st.Capture(wardRoot);
            }
            bool day = m == TimeOfDay.Day;
            if (day) st.ApplyDay(wardRoot); else st.Restore();
        }

        // ------------------------------------------------------------------ title toggle

        /// <summary>A pill button for the title screen that flips Night/Day, saves it and reports the new mode.</summary>
        public static GameObject BuildTitleToggle(RectTransform parent, Vector2 anchoredPos, Action<TimeOfDay> onChanged)
        {
            TextMeshProUGUI label = null;
            Image icon = null, iconGlow = null;
            Button btn = null;
            void Refresh()
            {
                bool d = Mode == TimeOfDay.Day;
                if (label) label.text = Label(Mode) + "  <size=70%><color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("change") + "</color></size>";
                if (icon) icon.color = d ? Palette.Accent : Palette.Calm;
                if (iconGlow) iconGlow.color = Palette.A(d ? Palette.Accent : Palette.Calm, 0.45f);
            }
            btn = UIKit.Btn(parent, "Shift", Palette.A(Palette.PanelRaised, 0.92f), Palette.Text, 20, () =>
            {
                Mode = Mode == TimeOfDay.Day ? TimeOfDay.Night : TimeOfDay.Day;
                Refresh();
                if (btn) btn.StartCoroutine(UIKit.Pop(btn.transform, 0.25f, 0f, 0.94f));
                onChanged?.Invoke(Mode);
            }, out label);
            var rt = (RectTransform)btn.transform;
            rt.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), anchoredPos, new Vector2(420, 60));
            // hairline outline in the card style
            var outline = btn.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.A(Palette.PanelLine, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            // sun / moon dot
            iconGlow = UIKit.Panel(btn.transform, "Icon glow", Color.white, UIKit.Glow);
            iconGlow.raycastTarget = false;
            iconGlow.type = Image.Type.Simple;
            iconGlow.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(32, 0), new Vector2(54, 54));
            icon = UIKit.Panel(btn.transform, "Icon", Color.white, UIKit.Circle);
            icon.raycastTarget = false;
            icon.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(32, 0), new Vector2(20, 20));
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(58, 4), new Vector2(-12, -4));
            label.transform.SetAsLastSibling();
            Refresh();
            return btn.gameObject;
        }
    }

    /// <summary>Snapshot of the night look plus the extra daytime rig, kept on the ward root (dies with the scene).</summary>
    public class DayNightState : MonoBehaviour
    {
        struct LightSnap { public Light l; public bool enabled; public float intensity, range; public Color color; public LightShadows shadows; }
        struct RendSnap { public Renderer r; public bool enabled; }

        readonly List<LightSnap> lights = new List<LightSnap>();
        readonly List<RendSnap> hidden = new List<RendSnap>();         // moon disc etc.
        readonly Dictionary<Material, Color> emission = new Dictionary<Material, Color>();
        readonly List<Material> panels = new List<Material>();          // ceiling light panels
        readonly List<Material> strips = new List<Material>();          // low night-light strips
        readonly Dictionary<Material, (Texture tex, Color tint)> skies = new Dictionary<Material, (Texture, Color)>();
        readonly Dictionary<Material, Color> shafts = new Dictionary<Material, Color>();
        readonly Dictionary<string, bool> roomOn = new Dictionary<string, bool>();
        Color ambSky, ambEq, ambGround;
        AmbientMode ambMode;
        float ambIntensity;
        Camera cam;
        Color camBg;
        GameObject dayRig;
        WardView view;

        // post-processing snapshot
        readonly List<VolumeSnap> volumes = new List<VolumeSnap>();
        class VolumeSnap
        {
            public ColorAdjustments ca; public float exposure, contrast, saturation; public Color filter;
            public LiftGammaGain lgg; public Vector4 lift, gamma, gain;
            public Vignette vig; public float vigIntensity; public Color vigColor;
            public FilmGrain grain; public float grainIntensity;
            public Bloom bloom; public float bloomThreshold, bloomIntensity; public Color bloomTint;
            public WhiteBalance wb; public float temperature, tint; public bool wbActive; public bool wbTempOverride, wbTintOverride;
        }

        public void Capture(Transform root)
        {
            view = root.GetComponentInParent<WardView>();
            if (!view) view = root.GetComponentInChildren<WardView>();

            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l.GetComponentInParent<BedView>()) continue; // bed lamps are driven every frame
                lights.Add(new LightSnap { l = l, enabled = l.enabled, intensity = l.intensity, range = l.range, color = l.color, shadows = l.shadows });
            }

            var unlitTransparent = Mats.UnlitTransparent ? Mats.UnlitTransparent.shader : null;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (r.GetComponentInParent<BedView>()) continue;
                var m = r.sharedMaterial;
                if (!m) continue;
                var lp = root.InverseTransformPoint(r.transform.position);
                var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null;
                bool transparent = unlitTransparent && m.shader == unlitTransparent;

                // window backdrops
                if (r.gameObject.name == "Sky" || (tex && tex.width == 128 && tex.height == 160 && !transparent))
                {
                    if (!skies.ContainsKey(m)) skies[m] = (tex, m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
                    continue;
                }
                if (transparent && tex)
                {
                    // fake light shafts (Tex.Shaft is 32x64)
                    if (tex.width == 32 && tex.height == 64)
                    {
                        if (!shafts.ContainsKey(m)) shafts[m] = m.GetColor("_BaseColor");
                        continue;
                    }
                    // moon disc: 64x64 without mips, or anything additive outside the building / named moon
                    bool moonName = r.gameObject.name.IndexOf("moon", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool outside = lp.z > 10.75f || lp.z < -3.8f;
                    if (moonName || (tex.width == 64 && tex.height == 64 && tex.mipmapCount <= 1 && outside))
                    {
                        hidden.Add(new RendSnap { r = r, enabled = r.enabled });
                        continue;
                    }
                }
                if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor"))
                {
                    var s = r.transform.lossyScale;
                    if (lp.y > 2.5f && s.y < 0.06f && s.x > 0.35f && s.z > 0.35f)
                    {
                        if (!emission.ContainsKey(m)) { emission[m] = m.GetColor("_EmissionColor"); panels.Add(m); }
                    }
                    else if (lp.y < 0.5f && lp.y > 0.1f)
                    {
                        if (!emission.ContainsKey(m)) { emission[m] = m.GetColor("_EmissionColor"); strips.Add(m); }
                    }
                }
            }

            if (view != null && view.builder != null)
                foreach (var room in WardLayout.Rooms) roomOn[room.name] = view.builder.RoomLightOn(room.name);

            ambMode = RenderSettings.ambientMode;
            ambSky = RenderSettings.ambientSkyColor;
            ambEq = RenderSettings.ambientEquatorColor;
            ambGround = RenderSettings.ambientGroundColor;
            ambIntensity = RenderSettings.ambientIntensity;

            cam = Camera.main;
            if (cam) camBg = cam.backgroundColor;

            foreach (var vol in VolumeManager.instance.GetVolumes(~0))
            {
                var p = vol.sharedProfile;
                if (!p) continue;
                var vs = new VolumeSnap();
                if (p.TryGet(out vs.ca)) { vs.exposure = vs.ca.postExposure.value; vs.contrast = vs.ca.contrast.value; vs.saturation = vs.ca.saturation.value; vs.filter = vs.ca.colorFilter.value; }
                if (p.TryGet(out vs.lgg)) { vs.lift = vs.lgg.lift.value; vs.gamma = vs.lgg.gamma.value; vs.gain = vs.lgg.gain.value; }
                if (p.TryGet(out vs.vig)) { vs.vigIntensity = vs.vig.intensity.value; vs.vigColor = vs.vig.color.value; }
                if (p.TryGet(out vs.grain)) vs.grainIntensity = vs.grain.intensity.value;
                if (p.TryGet(out vs.bloom)) { vs.bloomThreshold = vs.bloom.threshold.value; vs.bloomIntensity = vs.bloom.intensity.value; vs.bloomTint = vs.bloom.tint.value; }
                if (!p.TryGet(out vs.wb)) { vs.wb = p.Add<WhiteBalance>(false); vs.wb.active = false; }
                vs.wbActive = vs.wb.active; vs.temperature = vs.wb.temperature.value; vs.tint = vs.wb.tint.value;
                vs.wbTempOverride = vs.wb.temperature.overrideState; vs.wbTintOverride = vs.wb.tint.overrideState;
                volumes.Add(vs);
            }
        }

        // ------------------------------------------------------------------ day

        public void ApplyDay(Transform root)
        {
            Restore(); // start from the clean night state each time

            // ---- lights
            foreach (var s in lights)
            {
                var l = s.l;
                if (!l || !s.enabled) continue; // switched-off room lights are handled below
                if (l.type == LightType.Directional) { l.enabled = false; continue; } // the moon
                float y = root.InverseTransformPoint(l.transform.position).y;
                bool warmLamp = Near(s.color, Palette.LampWarm, 0.12f);
                if (y < 0.7f && s.intensity < 1.5f) { l.enabled = false; continue; } // floor night lights
                if (l.type == LightType.Spot && warmLamp) { l.intensity = s.intensity * 0.55f; continue; } // reading lamps
                if (y > 2.15f && l.type == LightType.Point && !Near(s.color, Palette.Good, 0.15f))
                {
                    // ceiling downlights: crisp, neutral and a bit stronger
                    l.color = Color.Lerp(s.color, DayNight.Daylight, 0.75f);
                    l.intensity = s.intensity * 1.3f;
                    l.range = s.range * 1.15f;
                }
            }

            // ---- emissive bits
            foreach (var m in panels) if (m) Mats.SetGlow(m, Palette.Linen, 2.2f);
            foreach (var m in strips) if (m) m.SetColor("_EmissionColor", emission[m] * 0.2f);

            // ---- backdrops, moon, shafts
            var dayTex = DayNightTextures.DaySky();
            foreach (var kv in skies)
            {
                if (!kv.Key) continue;
                kv.Key.SetTexture("_BaseMap", dayTex);
                if (kv.Key.HasProperty("_BaseColor")) kv.Key.SetColor("_BaseColor", Color.white * 1.05f);
            }
            foreach (var h in hidden) if (h.r) h.r.enabled = false;
            foreach (var kv in shafts) if (kv.Key) kv.Key.SetColor("_BaseColor", Palette.A(new Color(1f, 0.9f, 0.7f), 0.2f));

            // ---- ambient: bright, neutral, a touch of sky blue from above
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.74f, 0.79f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.65f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.31f);
            if (cam) cam.backgroundColor = DayNight.SkyBlue;

            // ---- room lights on (bright working day)
            if (view != null && view.builder != null)
                foreach (var room in WardLayout.Rooms) view.builder.SetRoomLight(room.name, true);

            // ---- sun + window bounce (built once)
            if (!dayRig) BuildDayRig(root);
            dayRig.SetActive(true);

            // ---- grade: airy, warmer, cleaner
            foreach (var v in volumes)
            {
                if (v.ca != null) { v.ca.postExposure.value = v.exposure - 0.15f; v.ca.contrast.value = 8f; v.ca.saturation.value = 12f; }
                if (v.lgg != null) { v.lgg.lift.value = new Vector4(1f, 1f, 1f, 0.02f); v.lgg.gain.value = new Vector4(1.05f, 1.01f, 0.95f, 0f); }
                if (v.vig != null) { v.vig.intensity.value = 0.16f; v.vig.color.value = new Color(0.18f, 0.14f, 0.1f); }
                if (v.grain != null) v.grain.intensity.value = 0.05f;
                if (v.bloom != null) { v.bloom.threshold.value = 1.0f; v.bloom.intensity.value = 0.55f; v.bloom.tint.value = new Color(1f, 0.96f, 0.88f); }
                if (v.wb != null)
                {
                    v.wb.active = true;
                    v.wb.temperature.Override(8f);
                    v.wb.tint.Override(2f);
                }
            }
        }

        void BuildDayRig(Transform root)
        {
            dayRig = new GameObject("DayNight Day rig");
            dayRig.transform.SetParent(root, false);

            // the sun: comes in through the north windows (outside = +Z) like the moon did, higher and warmer
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(dayRig.transform, false);
            sunGo.transform.rotation = root.rotation * Quaternion.Euler(40f, 202f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = DayNight.SunColor;
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;

            // soft sky bounce just inside the windowed rooms, no shadows (cheap)
            foreach (var p in new[] { new Vector3(-12.8f, 1.7f, 9.4f), new Vector3(-6.4f, 1.7f, 9.3f), new Vector3(0f, 1.7f, 9.4f) })
                Build.PointLight(dayRig.transform, p, new Color(0.86f, 0.92f, 1f), 1.1f, 5.5f);
            // daylight spilling into the corridor from the entrance and the station
            Build.PointLight(dayRig.transform, new Vector3(0f, 2.3f, 2.4f), DayNight.Daylight, 0.8f, 7f);

            // extra soft shafts on the south windows (family room, staff room) - indirect, very faint
            var shaftTex = Tex.Shaft();
            var mat = Mats.Additive(shaftTex, Palette.A(new Color(0.9f, 0.95f, 1f), 0.07f));
            foreach (var x in new[] { -12.8f, 6.75f })
                Build.Quad(dayRig.transform, new Vector3(x, 1.25f, -2.9f), new Vector2(1.6f, 2.6f), mat, new Vector3(-40f, 0f, 0f));
        }

        // ------------------------------------------------------------------ night (restore)

        public void Restore()
        {
            foreach (var s in lights)
            {
                if (!s.l) continue;
                s.l.enabled = s.enabled; s.l.intensity = s.intensity; s.l.range = s.range; s.l.color = s.color; s.l.shadows = s.shadows;
            }
            foreach (var kv in emission) if (kv.Key) kv.Key.SetColor("_EmissionColor", kv.Value);
            foreach (var kv in skies)
            {
                if (!kv.Key) continue;
                kv.Key.SetTexture("_BaseMap", kv.Value.tex);
                if (kv.Key.HasProperty("_BaseColor")) kv.Key.SetColor("_BaseColor", kv.Value.tint);
            }
            foreach (var h in hidden) if (h.r) h.r.enabled = h.enabled;
            foreach (var kv in shafts) if (kv.Key) kv.Key.SetColor("_BaseColor", kv.Value);

            RenderSettings.ambientMode = ambMode;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGround;
            RenderSettings.ambientIntensity = ambIntensity;
            if (cam) cam.backgroundColor = camBg;

            if (view != null && view.builder != null)
                foreach (var kv in roomOn) view.builder.SetRoomLight(kv.Key, kv.Value);

            if (dayRig) dayRig.SetActive(false);

            foreach (var v in volumes)
            {
                if (v.ca != null) { v.ca.postExposure.value = v.exposure; v.ca.contrast.value = v.contrast; v.ca.saturation.value = v.saturation; v.ca.colorFilter.value = v.filter; }
                if (v.lgg != null) { v.lgg.lift.value = v.lift; v.lgg.gamma.value = v.gamma; v.lgg.gain.value = v.gain; }
                if (v.vig != null) { v.vig.intensity.value = v.vigIntensity; v.vig.color.value = v.vigColor; }
                if (v.grain != null) v.grain.intensity.value = v.grainIntensity;
                if (v.bloom != null) { v.bloom.threshold.value = v.bloomThreshold; v.bloom.intensity.value = v.bloomIntensity; v.bloom.tint.value = v.bloomTint; }
                if (v.wb != null)
                {
                    v.wb.active = v.wbActive;
                    v.wb.temperature.value = v.temperature; v.wb.temperature.overrideState = v.wbTempOverride;
                    v.wb.tint.value = v.tint; v.wb.tint.overrideState = v.wbTintOverride;
                }
            }
        }

        static bool Near(Color a, Color b, float tol)
            => Mathf.Abs(a.r - b.r) < tol && Mathf.Abs(a.g - b.g) < tol && Mathf.Abs(a.b - b.b) < tol;
    }
}
