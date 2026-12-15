using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// The only component in the scene. Builds the camera, post-processing, ward, UI and audio
    /// at runtime, then runs the shift: title -> handover -> night -> morning report.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Assigned by NurseShift > Set Up Scene")]
        public Material litMaterial;
        public Material litEmissiveMaterial;
        public Material unlitMaterial;
        public Material unlitTransparentMaterial;
        public Material particleMaterial;
        public TMP_FontAsset font;
        public AudioClip music;
        public AudioClip ambience;

        ShiftSim sim;
        Dilemmas dilemmas;
        WardView ward;
        GameUI hud;
        DilemmaModal modal;
        TitleScreen title;
        ReportScreen report;
        AudioFx audioFx;
        CameraRig rig;
        Canvas canvas;
        bool started, reportShown;
        float dilemmaCooldown;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Mats.Init(litMaterial, litEmissiveMaterial, unlitMaterial, unlitTransparentMaterial, particleMaterial);
            UIKit.Init(font);

            sim = new ShiftSim();
            sim.Setup();
            dilemmas = new Dilemmas(sim);

            BuildCamera();
            BuildPostProcessing();
            BuildEventSystem();

            audioFx = new GameObject("Audio").AddComponent<AudioFx>();
            audioFx.transform.SetParent(transform, false);
            audioFx.Init(music, ambience);
            audioFx.SetMusic(0.4f);
            sim.Sound += audioFx.Play;

            ward = new GameObject("World").AddComponent<WardView>();
            ward.transform.SetParent(transform, false);
            ward.Init(sim);

            BuildCanvas();
            hud = canvas.gameObject.AddComponent<GameUI>();
            hud.Init(sim, ward, audioFx, rig, canvas);
            hud.hudGroup.alpha = 0f;
            hud.hudGroup.interactable = false;
            hud.hudGroup.blocksRaycasts = false;

            modal = canvas.gameObject.AddComponent<DilemmaModal>();
            modal.Init(sim, audioFx);
            report = canvas.gameObject.AddComponent<ReportScreen>();
            title = canvas.gameObject.AddComponent<TitleScreen>();
            title.Show(canvas.transform, BeginShift);
        }

        void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 150f;
            cam.allowHDR = true;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;
            rig = go.AddComponent<CameraRig>();
            rig.cam = cam;
        }

        void BuildPostProcessing()
        {
            var go = new GameObject("Post Processing");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1.15f);
            bloom.scatter.Override(0.75f);
            bloom.tint.Override(Color.Lerp(Color.white, Palette.Moon, 0.3f));

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.45f);
            color.contrast.Override(14f);
            color.saturation.Override(10f);

            var lift = profile.Add<LiftGammaGain>(true);
            lift.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            lift.gain.Override(new Vector4(1.04f, 1.0f, 0.97f, 0f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Palette.Black);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);

            vol.sharedProfile = profile;
        }

        void BuildEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        // ------------------------------------------------------------------ flow

        void BeginShift()
        {
            if (started) return;
            started = true;
            audioFx.Play("choose");
            audioFx.SetMusic(0.22f);
            title.Hide();
            rig.attract = false;
            hud.hudGroup.interactable = true;
            hud.hudGroup.blocksRaycasts = true;
            StartCoroutine(UIKit.Fade(hud.hudGroup, 0, 1, 1.0f, 0.4f));
            dilemmaCooldown = 1.2f;
        }

        void Update()
        {
            if (!started) return;
            sim.Tick(Time.deltaTime);

            if (!modal.Open && !reportShown)
            {
                dilemmaCooldown -= Time.deltaTime;
                if (dilemmaCooldown <= 0f)
                {
                    var d = dilemmas.Next();
                    if (d != null)
                    {
                        bool firstOfNight = d.id == "handover";
                        hud.hudGroup.interactable = false;
                        if (d.focus != null) hud.Select(d.focus);
                        modal.Show(d, canvas.transform, () =>
                        {
                            hud.hudGroup.interactable = true;
                            dilemmaCooldown = 0.6f;
                            if (firstOfNight) { sim.paused = false; sim.speed = 1f; }
                        });
                    }
                }
            }

            if (sim.ended && !modal.Open && !reportShown)
            {
                reportShown = true;
                hud.hudGroup.interactable = false;
                hud.hudGroup.blocksRaycasts = false;
                StartCoroutine(UIKit.Fade(hud.hudGroup, 1, 0, 0.8f));
                rig.attract = true;
                audioFx.SetMusic(0.45f);
                audioFx.Play("open");
                report.Show(sim, canvas.transform, Restart, Quit);
            }
        }

        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
