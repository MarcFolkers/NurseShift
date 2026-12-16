using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// The only component in the scene. Builds the walkable ward, the player, UI and audio at runtime,
    /// then runs the shift: title -> handover -> night (walk, work, decide) -> morning report.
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
        GameUI board;
        WalkHud walk;
        ActionMenu menu;
        PauseMenu pause;
        DilemmaModal modal;
        TitleScreen title;
        ReportScreen report;
        AudioFx audioFx;
        CameraRig rig;
        Camera cam;
        PlayerController player;
        Canvas canvas;
        bool started, reportShown, handoverStarted;
        HandoverGame handover;
        float dilemmaCooldown, bellTimer;
        float waitUntil = -1f;
        Patient obsResultFor;
        float lastTea = -999f;

        public static GameBootstrap Instance { get; private set; }
        public ShiftSim Sim => sim;
        public bool Started => started;
        public WardView Ward => ward;
        public PlayerController Player => player;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Mats.Init(litMaterial, litEmissiveMaterial, unlitMaterial, unlitTransparentMaterial, particleMaterial);
            UIKit.Init(font);

            ShiftSim.StartHour = DayNight.IsDay && !Campaign.CareerQueued ? 7 : 23;
            sim = new ShiftSim();
            sim.Setup();
            Campaign.ApplyTo(sim);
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
            AmbientNpcs.DayMode = DayNight.IsDay && !Campaign.InCareerNight;
            AmbientNpcs.Install(ward.root, sim, sim.Say);

            var pgo = new GameObject("Player (charge nurse)");
            pgo.transform.SetParent(transform, false);
            pgo.transform.position = WardLayout.Spawn;
            pgo.AddComponent<CharacterController>();
            player = pgo.AddComponent<PlayerController>();
            player.Init(cam, sim.Charge);
            player.Teleport(WardLayout.Spawn, 180f);
            player.inputLocked = true;

            BuildCanvas();
            walk = canvas.gameObject.AddComponent<WalkHud>();
            walk.Init(sim, canvas.transform);
            walk.group.alpha = 0f;

            board = canvas.gameObject.AddComponent<GameUI>();
            board.Init(sim, ward, audioFx, rig, canvas);
            board.onClose = CloseBoard;
            board.onWait = () => { CloseBoard(); StartWait(15f); };
            SetBoard(false);

            menu = canvas.gameObject.AddComponent<ActionMenu>();
            menu.Init(audioFx);
            pause = canvas.gameObject.AddComponent<PauseMenu>();
            modal = canvas.gameObject.AddComponent<DilemmaModal>();
            modal.Init(sim, audioFx);
            report = canvas.gameObject.AddComponent<ReportScreen>();
            handover = canvas.gameObject.AddComponent<HandoverGame>();
            title = canvas.gameObject.AddComponent<TitleScreen>();
            if (Campaign.InCareerNight)
            {
                var cui = CampaignUI.On(canvas.transform);
                cui.Init(audioFx);
                cui.ShowNightIntro(canvas.transform, BeginShift);
            }
            else
            {
                title.Show(canvas.transform, BeginShift);
                DayNight.BuildTitleToggle(title.root, new Vector2(120, -412), m => { DayNight.Apply(ward.root, m); ShiftSim.StartHour = m == TimeOfDay.Day ? 7 : 23; AmbientNpcs.DayMode = m == TimeOfDay.Day; audioFx.Play("click"); });
                RectTransform card = null;
                var sb = UIKit.Btn(title.root, L.T("Sound settings"), Palette.A(Palette.PanelRaised, 0.92f), Palette.Text, 19, () =>
                {
                    audioFx.Play("click");
                    if (card) { Destroy(card.gameObject); card = null; }
                    else card = SettingsCard.Build(title.root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-110, -190), audioFx.Play);
                }, out _);
                ((RectTransform)sb.transform).At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(556, -412), new Vector2(230, 60));
                DifficultyUI.BuildTitleToggle(title.root, new Vector2(802, -412), _ => audioFx.Play("click"));
                LearnMode.BuildTitleToggle(title.root, new Vector2(1036, -412), _ => audioFx.Play("click"));
                Records.BuildPanel(title.root);
                LearnBook.BuildTitleButton(title.root, audioFx.Play);
                TitlePill.Make(title.root, "Language", new Vector2(1272, -412), new Vector2(196, 60), L.T("LANGUAGE  ·  change"),
                    () => L.NL ? "Nederlands" : "English",
                    () => L.NL ? new Color(1f, 0.55f, 0.15f) : Palette.Accent,
                    () =>
                    {
                        audioFx.Play("click");
                        L.Language = L.NL ? GameLanguage.English : GameLanguage.Dutch;
                        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    });
            }

            sim.Toast += (msg, c) => { if (waitUntil > 0 && (c == Palette.Critical || c == Palette.Accent || c == Palette.High)) StopWait(); };
            WorldInteractions.Create(this, ward, sim);
            Telemetry.Install(ward, sim, canvas.transform);
            WardJobs.Install(this, ward, sim, canvas.transform);
            Pacer.Reset();
            WardEvents.Install(this, ward, sim, canvas.transform);
            MedRound.Install(this, sim, canvas.transform);
            TeamBreaks.Install(sim, canvas.transform);
            LearnCards.Watch(sim, canvas.transform);
            Records.Install(sim, canvas.transform);
            Atmosphere.Install(ward, sim);
        }

        void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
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
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(Color.Lerp(Color.white, Palette.Moon, 0.3f));

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.55f);
            color.contrast.Override(12f);
            color.saturation.Override(8f);

            var lift = profile.Add<LiftGammaGain>(true);
            lift.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            lift.gain.Override(new Vector4(1.04f, 1.0f, 0.97f, 0f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Palette.Black);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.15f);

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

        // ================================================================== flow

        void BeginShift()
        {
            if (started) return;
            started = true;
            audioFx.Play("choose");
            audioFx.SetMusic(0.16f);
            title.Hide();
            rig.attract = false;
            player.controlsCamera = true;
            player.yaw = 180f; player.pitch = 12f;
            StartCoroutine(UIKit.Fade(walk.group, 0, 1, 1.0f, 0.4f));
            dilemmaCooldown = 1.0f;
        }

        public bool UiOpen => !started || reportShown || modal.Open || menu.Open || pause.Open || board.boardOpen || TelemetryOverlay.IsOpen || MedRound.IsOpen || HandoverGame.IsOpen;
        bool Working => sim.Charge.task != null;

        // F8: inspection camera that cycles through beds, colleagues and you (for screenshots); F7: next angle; F9: back to normal
        int inspect = -1, inspectAngle, scenic = -1;
        // F5: fixed overview shots of the ward (corridor both ways, station, bay)
        static readonly (Vector3 pos, Vector3 look)[] ScenicShots =
        {
            (new Vector3(9.2f, 1.75f, 2.4f), new Vector3(-10f, 1.2f, 2.4f)),
            (new Vector3(-14.2f, 1.75f, 2.4f), new Vector3(5f, 1.2f, 2.4f)),
            (new Vector3(0.0f, 2.0f, 3.5f), new Vector3(0f, 1.3f, -3f)),
            (new Vector3(-2.6f, 2.3f, 4.3f), new Vector3(-6f, 0.7f, 8f)),
            (new Vector3(-4.0f, 1.7f, 1.4f), new Vector3(-4.6f, 1.1f, 6f)),
        };
        bool InspectCam()
        {
            var kb = Keyboard.current;
            if (kb == null) return inspect >= 0;
            if (kb.f6Key.wasPressedThisFrame)
                CharacterAnimator.DebugIll = CharacterAnimator.DebugIll < 0f ? 0f : CharacterAnimator.DebugIll < 0.4f ? 0.6f : CharacterAnimator.DebugIll < 0.9f ? 1f : -1f;
            if (kb.f9Key.wasPressedThisFrame && (inspect >= 0 || scenic >= 0)) { inspect = -1; scenic = -1; player.controlsCamera = started && !reportShown; }
            if (kb.f4Key.wasPressedThisFrame && started && !reportShown && Application.isEditor) sim.minute = Mathf.Max(sim.minute, ShiftSim.ShiftLength - 0.5f);   // editor only: jump to the end of the shift
            if (kb.f3Key.wasPressedThisFrame && started && !reportShown && Application.isEditor) sim.minute = Mathf.Min(sim.minute + 30f, ShiftSim.ShiftLength - 1f);   // editor only: skip 30 minutes
            // editor only: F2 calls the rapid response team to the sickest patient, Shift+F2 makes that patient arrest,
            // (to see the response team walk in and do compressions)
            if (kb.f2Key.wasPressedThisFrame && started && !reportShown && Application.isEditor)
            {
                Patient worst = null;
                foreach (var pp in sim.patients) if (pp.Active && !pp.dnacpr && pp.bedIndex >= 0 && (worst == null || pp.severity > worst.severity)) worst = pp;
                if (worst != null)
                {
                    if (kb.shiftKey.isPressed) worst.severity = 0.99f;
                    else { worst.doctorRequested = false; worst.treated = false; sim.RequestDoctor(worst, sim.Charge, true); }
                }
            }
            if (kb.mKey.wasPressedThisFrame) { GameSettings.Muted = !GameSettings.Muted; sim.Say(GameSettings.Muted ? L.T("Sound muted (M)") : L.T("Sound on (M)"), Palette.TextDim); }
            if (kb.f8Key.wasPressedThisFrame) scenic = -1;
            if (kb.f5Key.wasPressedThisFrame && started) { scenic = (scenic + 1) % ScenicShots.Length; inspect = -1; }
            if (scenic >= 0)
            {
                player.controlsCamera = false;
                cam.transform.position = ScenicShots[scenic].pos;
                cam.transform.rotation = Quaternion.LookRotation(ScenicShots[scenic].look - ScenicShots[scenic].pos);
                return true;
            }
            bool changed = false;
            if (kb.f8Key.wasPressedThisFrame && started) { inspect++; changed = true; }
            if (kb.f7Key.wasPressedThisFrame && inspect >= 0) { inspectAngle = (inspectAngle + 1) % 3; changed = true; }
            if (inspect < 0) return false;
            var targets = new List<Transform>();
            foreach (var b in ward.beds) targets.Add(b.transform);
            foreach (var n in ward.nurses.Values) targets.Add(n.transform);
            foreach (var a in FindObjectsByType<AmbientNpc>(FindObjectsSortMode.None)) if (a.gameObject.activeInHierarchy) targets.Add(a.transform);
            targets.Add(player.transform);
            inspect %= targets.Count;
            player.controlsCamera = false;
            var t = targets[inspect];
            bool bed = inspect < ward.beds.Count;
            Vector3 pos, look;
            if (bed)
            {
                if (inspectAngle == 0) { pos = t.TransformPoint(1.15f, 1.7f, 0.05f); look = t.TransformPoint(0, 1.05f, 0.45f); }
                else if (inspectAngle == 1) { pos = t.TransformPoint(0.5f, 2.0f, -1.6f); look = t.TransformPoint(0, 0.95f, 0.2f); }
                else { pos = t.TransformPoint(0.22f, 1.68f, 0.05f); look = t.TransformPoint(0, 1.12f, 0.62f); }
            }
            else
            {
                if (inspectAngle == 0) { pos = t.TransformPoint(0.6f, 1.55f, 2.0f); look = t.TransformPoint(0, 1.0f, 0); }
                else if (inspectAngle == 1) { pos = t.TransformPoint(1.9f, 1.25f, 0.4f); look = t.TransformPoint(0, 0.9f, 0); }
                else { pos = t.TransformPoint(0.15f, 1.45f, 0.95f); look = t.TransformPoint(0, 1.38f, 0); }
            }
            if (changed || true)
            {
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.LookRotation(look - pos);
            }
            return true;
        }

        // the day look is applied a frame after Awake, once every light, volume and camera of the ward exists
        System.Collections.IEnumerator Start()
        {
            yield return null;
            if (!Campaign.InCareerNight && DayNight.IsDay) DayNight.Apply(ward.root, TimeOfDay.Day);
        }

        void Update()
        {
            InspectCam();
            if (!started) { sim.paused = true; return; }

            // ---- time: 1 game minute per 3 s, frozen while you read, fast while you work or wait
            bool ui = UiOpen;
            if (ui) sim.paused = true;
            else
            {
                sim.paused = false;
                if (Working) sim.speed = 3f;
                else if (waitUntil > 0) sim.speed = 5f;
                else sim.speed = 1f / 3f;
            }
            sim.Tick(Time.deltaTime);
            if (waitUntil > 0 && sim.minute >= waitUntil) StopWait();

            // ---- player and cursor
            player.inputLocked = ui || Working || waitUntil > 0;
            bool wantLock = !ui && !reportShown;
            Cursor.lockState = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wantLock;

            if (Working)
            {
                var t = sim.Charge.task;
                float prog = Mathf.Clamp01((sim.minute - t.start) / Mathf.Max(0.1f, t.end - t.start));
                walk.SetTask(t.label.Replace(" - ", "  ·  "), prog);
                walk.stateText = L.T("TIME PASSES WHILE YOU WORK");
                if (t.patient != null) { var b = ward.BedOf(t.patient); if (b) player.LookAtPoint(b.FocusPoint); }
            }
            else
            {
                walk.SetTask(waitUntil > 0 ? L.F("Waiting at the station  ·  until {0}", ShiftSim.Clock(waitUntil)) : null, waitUntil > 0 ? 1f - (waitUntil - sim.minute) / 15f : 0f);
                walk.stateText = waitUntil > 0 ? L.T("WAITING  -  ESC TO STOP") : "";
                player.ClearLookAt();
                if (obsResultFor != null && !ui) { var p = obsResultFor; obsResultFor = null; ShowObsResult(p); }
            }

            // ---- interaction prompt and keys
            var kb = Keyboard.current;
            var f = !ui && !Working && waitUntil <= 0 ? player.focus : null;
            walk.SetPrompt(f != null ? $"<color={UIKit.Hex(Palette.Accent)}><b>E</b></color>   {f.Prompt}" : null);
            walk.group.alpha = Mathf.MoveTowards(walk.group.alpha, board.boardOpen || reportShown ? 0f : 1f, Time.deltaTime * 4f);
            if (kb != null && !reportShown && !MedRound.IsOpen && !HandoverGame.IsOpen)
            {
                if (f != null && kb.eKey.wasPressedThisFrame) { audioFx.Play("click"); f.Use(); }
                if (kb.tabKey.wasPressedThisFrame && !modal.Open && !menu.Open && !pause.Open && !Working) { if (board.boardOpen) CloseBoard(); else OpenBoard(null); }
                if (kb.escapeKey.wasPressedThisFrame && ActionMenu.closedFrame != Time.frameCount)
                {
                    if (waitUntil > 0) StopWait();
                    else if (board.boardOpen) CloseBoard();
                    else if (pause.Open) pause.Close();
                    else if (!modal.Open && !menu.Open) { audioFx.Play("open"); pause.Show(canvas.transform, null, Restart, Quit); }
                }
            }

            // ---- call bells keep chiming until someone answers
            bellTimer -= Time.deltaTime;
            if (bellTimer <= 0f && !ui)
            {
                bellTimer = 9f;
                if (sim.patients.Any(p => p.Active && p.callBell)) audioFx.Play("bell");
            }

            // ---- dilemmas
            if (!modal.Open && !menu.Open && !pause.Open && !board.boardOpen && !reportShown && !TelemetryOverlay.IsOpen && !MedRound.IsOpen && !HandoverGame.IsOpen && !handoverStarted)
            {
                dilemmaCooldown -= Time.deltaTime;
                if (dilemmaCooldown <= 0f)
                {
                    var d = dilemmas.Next();
                    if (d != null)
                    {
                        StopWait();
                        bool first = d.id == "handover";
                        if (d.focus != null) board.Select(d.focus);
                        Pacer.NoteDilemma(sim.minute);
                        modal.Show(d, canvas.transform, () =>
                        {
                            dilemmaCooldown = 1.5f;
                            LearnCards.Show(canvas.transform, d.id);
                            if (first) sim.Say(L.T("Walk the ward with WASD. Press E at a bed, Tab for the ward board."), Palette.Cyan);
                        });
                    }
                }
            }

            if (sim.ended && !modal.Open && !reportShown && !handoverStarted)
            {
                handoverStarted = true;
                menu.Close(); pause.Close(); SetBoard(false); StopWait();
                player.controlsCamera = false;
                handover.Show(sim, canvas.transform, ShowReport);
            }
        }

        void ShowReport()
        {
            if (reportShown) return;
            reportShown = true;
            StartCoroutine(UIKit.Fade(walk.group, 1, 0, 0.8f));
            player.controlsCamera = false;
            rig.attract = true;
            audioFx.SetMusic(0.45f);
            audioFx.Play("open");
            report.Show(sim, canvas.transform, Restart, Quit);
        }

        /// <summary>Shows a paced event (WardEvents) in the dilemma modal.</summary>
        public void ShowEventDilemma(Dilemma d)
        {
            StopWait();
            if (d.focus != null) board.Select(d.focus);
            modal.Show(d, canvas.transform, () => { dilemmaCooldown = 1.5f; LearnCards.Show(canvas.transform, d.id); });
        }

        // ================================================================== board and waiting

        void SetBoard(bool open)
        {
            board.boardOpen = open;
            board.hudGroup.alpha = open ? 1f : 0f;
            board.hudGroup.interactable = open;
            board.hudGroup.blocksRaycasts = open;
        }

        public void OpenBoard(Patient p)
        {
            if (p != null) board.Select(p);
            SetBoard(true);
            audioFx.Play("open");
            StartCoroutine(UIKit.Fade(board.hudGroup, 0, 1, 0.25f));
        }

        void CloseBoard()
        {
            if (!board.boardOpen) return;
            SetBoard(false);
            audioFx.Play("click");
        }

        public void StartWait(float minutes)
        {
            if (Working) return;
            waitUntil = sim.minute + minutes;
            sim.Say(L.F("You wait at the station until {0}. Anything urgent will stop the wait.", ShiftSim.Clock(waitUntil)), Palette.TextDim);
        }

        void StopWait() { waitUntil = -1f; }

        // ================================================================== menus

        public void ShowMenu(string kicker, string titleText, string body, List<ActionMenu.Item> items, Color tint)
            => menu.Show(canvas.transform, kicker, titleText, body, items, tint);

        public void DoPersonally(Patient p, TaskKind k)
        {
            if (sim.DoPersonally(p, k) && k == TaskKind.Observe) obsResultFor = p;
        }

        void ShowObsResult(Patient p)
        {
            if (!p.Active) return;
            var v = p.observed;
            string Row(string label, string val, int score) => $"{label}<pos=38%><color={UIKit.Hex(Palette.ForSubScore(score))}><b>{val}</b></color>{(score > 0 ? $"  <color={UIKit.Hex(Palette.TextDim)}>+{score}</color>" : "")}";
            var lines = new List<string>
            {
                Row(L.T("Resp rate"), Mathf.RoundToInt(v.rr) + " /min", News2.Rr(v.rr)),
                Row("SpO2", Mathf.RoundToInt(v.spo2) + "%" + (p.scale2 ? L.T("  (scale 2)") : ""), News2.Spo2(v.spo2, v.onO2, p.scale2)),
                Row(L.T("Oxygen"), v.onO2 ? L.T("on oxygen") : L.T("room air"), News2.Air(v.onO2)),
                Row(L.T("Systolic BP"), Mathf.RoundToInt(v.sbp) + " mmHg", News2.Sbp(v.sbp)),
                Row(L.T("Pulse"), Mathf.RoundToInt(v.hr) + " /min", News2.Hr(v.hr)),
                Row(L.T("Conscious"), L.E(v.avpu), News2.Conscious(v.avpu)),
                Row(L.T("Temperature"), v.temp.ToString("0.0") + " C", News2.Temp(v.temp)),
            };
            string body = string.Join("\n", lines) + $"\n\n<size=30><color={UIKit.Hex(Palette.ForNews(p.observedNews))}><b>NEWS2  {p.observedNews}</b></color></size>\n{News2.Guidance(p.observedNews)}";
            var items = new List<ActionMenu.Item>();
            string why = sim.CanAssign(sim.Charge, p, TaskKind.Escalate);
            items.Add(new ActionMenu.Item { label = L.T("Phone the doctor now (SBAR)"), hint = why ?? L.T("4 min on the phone"), enabled = why == null, act = () => DoPersonally(p, TaskKind.Escalate) });
            if (!p.dnacpr && p.observedNews >= 7 && !p.rapidResponse)
                items.Add(new ActionMenu.Item { label = L.T("Pull the emergency buzzer: rapid response"), hint = L.T("The team runs to this bed now"), act = () => sim.RequestDoctor(p, sim.Charge, true) });
            items.Add(new ActionMenu.Item { label = L.T("Back to the ward"), hint = "", act = null });
            ShowMenu(L.F("Observations  ·  {0}", sim.Now), p.name, body, items, Palette.ForNews(p.observedNews));
        }

        void Restart() { Campaign.RequeueCurrent(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
