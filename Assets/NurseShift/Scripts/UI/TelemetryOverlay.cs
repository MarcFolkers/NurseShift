using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// Close-up of the central monitor: one big tile per bed. Time stands still while it is open.
    /// Closes with Esc, E or Tab (Tab then opens the ward board, as usual).
    /// Runs before GameBootstrap so the closing key is not also used to reopen it or to pause.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TelemetryOverlay : MonoBehaviour
    {
        public static TelemetryOverlay Instance { get; private set; }
        public static int closedFrame = -1;
        public static bool IsOpen => Instance != null && Instance.root != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; closedFrame = -1; }

        const int TexW = 256, TexH = 64;

        ShiftSim sim;
        TelemetryWall wall;
        Transform canvas;
        RectTransform root;
        TextMeshProUGUI clockText;
        int openedFrame;
        float refresh;
        PlayerController frozen;
        bool ownsModal;

        class UiTile
        {
            public Image bg, stripe, bell;
            public TextMeshProUGUI title, status, sub, waveMsg;
            public TextMeshProUGUI[] labels = new TextMeshProUGUI[3], values = new TextMeshProUGUI[3];
            public RawImage wave;
            public Texture2D tex;
            public Color32[] px;
        }

        readonly List<UiTile> tiles = new List<UiTile>();

        public void Init(ShiftSim s, TelemetryWall w, Transform c)
        {
            Instance = this;
            sim = s;
            wall = w;
            canvas = c;
        }

        // ================================================================== open / close

        public void Show()
        {
            if (IsOpen || sim == null) return;
            openedFrame = Time.frameCount;
            root = UIKit.Node("Central monitor", canvas).Fill();
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, 0.8f);

            var card = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Cyan, 0.5f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640, 900));
            var t = card.transform;

            var band = UIKit.Panel(t, "Band", Palette.A(Palette.Cyan, 0.16f));
            band.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -48), Vector2.zero);
            var k = UIKit.Text(band.transform, L.T("CENTRAL MONITOR  ·  WARD 4B"), 16, Palette.Cyan, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            k.characterSpacing = 5;
            k.rectTransform.Fill(); k.rectTransform.offsetMin = new Vector2(36, 0);
            var esc = UIKit.Text(band.transform, L.T("E / ESC  close     TAB  ward board"), 15, Palette.TextDim, TextAlignmentOptions.MidlineRight);
            esc.rectTransform.Fill(); esc.rectTransform.offsetMax = new Vector2(-26, 0);

            var title = UIKit.Text(t, L.T("Telemetry"), 34, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(40, -116), new Vector2(0, -62));
            clockText = UIKit.Text(t, "", 20, Palette.TextDim, TextAlignmentOptions.TopRight);
            clockText.rectTransform.Place(new Vector2(0.4f, 1), new Vector2(1, 1), new Vector2(0, -116), new Vector2(-40, -68));

            tiles.Clear();
            const float tw = 372f, th = 320f, gap = 18f;
            for (int i = 0; i < TelemetryWall.TileCount; i++)
            {
                int c = i % 4, r = i / 4;
                var tile = BuildTile(t, new Vector2(30 + c * (tw + gap), -130 - r * (th + gap)), new Vector2(tw, th));
                tiles.Add(tile);
                StartCoroutine(UIKit.Pop(tile.bg.transform, 0.3f, 0.03f + i * 0.03f, 0.94f));
            }

            var legend = UIKit.Text(t,
                "<color=" + UIKit.Hex(Palette.Good) + ">" + L.T("Green") + "</color> " + L.T("monitored, quiet") + "    <color=" + UIKit.Hex(Palette.Warn) + ">" + L.T("Yellow") + "</color> " + L.T("advisory") + "    " +
                "<color=" + UIKit.Hex(Palette.Critical) + ">" + L.T("Red") + "</color> " + L.T("alarm: go and look - a messy trace may be movement or a loose probe") + "    " +
                L.T("Live numbers never replace a full set of obs (NEWS2)"),
                16, Palette.TextDim, TextAlignmentOptions.MidlineLeft);
            legend.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 12), new Vector2(-40, 62));

            sim.modalOpen = true;
            ownsModal = true;
            var g = GameBootstrap.Instance;
            if (g != null && g.Player != null && g.Player.enabled) { frozen = g.Player; frozen.enabled = false; }
            sim.Play("open");
            refresh = 0f;
            StartCoroutine(UIKit.Fade(group, 0, 1, 0.2f));
            StartCoroutine(UIKit.Pop(outer, 0.3f, 0f, 0.96f));
        }

        public void Close()
        {
            if (!root) return;
            Destroy(root.gameObject);
            root = null;
            foreach (var tl in tiles) if (tl.tex) Destroy(tl.tex);
            tiles.Clear();
            closedFrame = Time.frameCount;
            ActionMenu.closedFrame = Time.frameCount; // so the same Esc does not open the pause menu
            if (ownsModal)
            {
                ownsModal = false;
                var dm = FindAnyObjectByType<DilemmaModal>();
                if (dm == null || !dm.Open) sim.modalOpen = false;
            }
            if (frozen) { frozen.enabled = true; frozen = null; }
            sim.Play("click");
        }

        void OnDisable()
        {
            if (frozen) { frozen.enabled = true; frozen = null; }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ================================================================== tiles

        UiTile BuildTile(Transform parent, Vector2 pos, Vector2 size)
        {
            var u = new UiTile();
            u.bg = UIKit.Panel(parent, "Tile", Palette.PanelRaised);
            u.bg.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), pos, size);
            u.bg.rectTransform.pivot = new Vector2(0, 1);
            u.bg.rectTransform.anchoredPosition = pos;
            var tr = u.bg.transform;

            u.stripe = UIKit.Panel(tr, "Stripe", Palette.Stale, UIKit.RoundedSmall);
            u.stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(6, 10), new Vector2(14, -10));

            u.title = UIKit.Text(tr, "", 26, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            u.title.textWrappingMode = TextWrappingModes.NoWrap;
            u.title.overflowMode = TextOverflowModes.Ellipsis;
            u.title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -48), new Vector2(-48, -12));
            u.status = UIKit.Text(tr, "", 16, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            u.status.characterSpacing = 3;
            u.status.textWrappingMode = TextWrappingModes.NoWrap;
            u.status.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -74), new Vector2(-16, -50));
            u.sub = UIKit.Text(tr, "", 15, Palette.TextDim, TextAlignmentOptions.TopLeft);
            u.sub.textWrappingMode = TextWrappingModes.NoWrap;
            u.sub.overflowMode = TextOverflowModes.Ellipsis;
            u.sub.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -98), new Vector2(-16, -76));

            u.bell = UIKit.Panel(tr, "Bell", Palette.Accent, UIKit.Circle);
            u.bell.rectTransform.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(22, 22));

            var waveBack = UIKit.Panel(tr, "Wave back", Palette.A(Palette.Black, 0.55f), UIKit.RoundedSmall);
            waveBack.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -200), new Vector2(-16, -106));
            u.tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            u.px = new Color32[TexW * TexH];
            u.tex.SetPixels32(u.px);
            u.tex.Apply(false);
            u.wave = new GameObject("Wave", typeof(RectTransform)).AddComponent<RawImage>();
            u.wave.transform.SetParent(waveBack.transform, false);
            u.wave.rectTransform.Fill(4f);
            u.wave.texture = u.tex;
            u.wave.raycastTarget = false;
            u.waveMsg = UIKit.Text(waveBack.transform, "", 17, Palette.TextDim, TextAlignmentOptions.Center);
            u.waveMsg.rectTransform.Fill(8f);

            float[] xs = { 24f, 142f, 254f };
            for (int i = 0; i < 3; i++)
            {
                u.labels[i] = UIKit.Text(tr, "", 14, Palette.TextDim, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
                u.labels[i].characterSpacing = 2;
                u.labels[i].rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(xs[i], 76), new Vector2(xs[i] + 112, 98));
                u.values[i] = UIKit.Text(tr, "", i == 0 ? 46 : 36, Palette.Text, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
                u.values[i].textWrappingMode = TextWrappingModes.NoWrap;
                u.values[i].rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(xs[i], 14), new Vector2(xs[i] + 116, 78));
            }
            return u;
        }

        // ================================================================== update

        void Update()
        {
            if (!IsOpen) return;
            sim.modalOpen = true;
            var kb = Keyboard.current;
            if (kb != null && Time.frameCount > openedFrame &&
                (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
            {
                Close();
                return;
            }

            refresh -= Time.unscaledDeltaTime;
            bool texts = refresh <= 0f;
            if (texts)
            {
                refresh = 0.25f;
                clockText.text = "<color=" + UIKit.Hex(Palette.Text) + "><b>" + sim.Now + "</b></color>   ·   " + L.F("{0} of {1} boxes in use   ·   time stands still while you read", sim.TelemetryInUse, sim.telemetrySlots);
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                var u = tiles[i];
                var v = wall.views[i];
                var p = TelemetryWall.PatientInBed(sim, i);
                float f = TelemetryWall.FlashAmount(v);
                u.bg.color = Color.Lerp(Palette.PanelRaised, Color.Lerp(Palette.PanelRaised, v.accent, 0.35f), v.flash ? f : v.live && v.accent != Palette.Good ? 0.25f : 0f);
                u.stripe.color = v.empty ? Palette.A(Palette.Stale, 0.4f) : v.accent;
                u.bell.gameObject.SetActive(v.bell && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f);

                if (texts)
                {
                    u.title.text = v.title ?? "";
                    u.title.color = v.empty || v.inactive ? Palette.TextDim : Palette.Text;
                    u.status.text = v.status;
                    u.status.color = v.empty ? Palette.A(Palette.TextDim, 0.6f) : v.accent;
                    u.sub.text = v.sub;
                    string[] lab = { v.hrLabel, v.spo2Label, v.rrLabel };
                    string[] val = { v.hr, v.spo2, v.rr };
                    Color[] col = { v.hrColor, v.spo2Color, v.rrColor };
                    for (int j = 0; j < 3; j++)
                    {
                        u.labels[j].text = lab[j] ?? "";
                        u.labels[j].color = Palette.A(col[j], 0.7f);
                        u.values[j].text = val[j] ?? "";
                        u.values[j].color = col[j];
                        UIKit.SetSize(u.values[j], v.monitored || v.summary ? (j == 0 ? 46 : 36) : (j == 0 ? 46 : 28));
                    }
                    u.waveMsg.text = v.summary ? L.T("Telemetry streams heart rate, saturation and breathing rate.\nIt cannot hear a patient call for help.")
                        : v.empty ? "" : v.inactive ? "" : !v.monitored ? L.T("Not on telemetry\n<size=80%>you only know what the last obs told you</size>")
                        : v.live ? "" : v.status;
                }

                bool showWave = p != null && v.monitored && !v.inactive;
                u.wave.enabled = showWave;
                if (showWave)
                {
                    Color c = v.mode == TeleWave.Mode.VF ? Palette.Critical : v.live ? Palette.Good : Palette.Stale;
                    DrawWave(u, wall.WaveOf(p), c);
                }
            }
        }

        static void DrawWave(UiTile u, TeleWave w, Color colour)
        {
            var px = u.px;
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            // faint grid
            var grid = (Color32)Palette.A(Palette.PanelLine, 0.5f);
            for (int x = 0; x < TexW; x += 32) for (int y = 0; y < TexH; y++) px[y * TexW + x] = grid;
            for (int y = 0; y < TexH; y += 16) for (int x = 0; x < TexW; x++) px[y * TexW + x] = grid;

            int prev = -1;
            for (int x = 0; x < TexW; x++)
            {
                float v = w.At(x * TeleWave.N / TexW);
                int y = Mathf.Clamp(Mathf.RoundToInt((Mathf.Clamp(v, -0.6f, 1.1f) + 0.55f) / 1.7f * (TexH - 8)) + 4, 1, TexH - 2);
                int y0 = prev < 0 ? y : Mathf.Min(prev, y), y1 = prev < 0 ? y : Mathf.Max(prev, y);
                // older samples fade, like phosphor
                byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(70f, 255f, x / (float)(TexW - 1)));
                var c = new Color32((byte)(colour.r * 255f), (byte)(colour.g * 255f), (byte)(colour.b * 255f), a);
                for (int yy = Mathf.Max(0, y0 - 1); yy <= Mathf.Min(TexH - 1, y1 + 1); yy++) px[yy * TexW + x] = c;
                prev = y;
            }
            u.tex.SetPixels32(px);
            u.tex.Apply(false);
        }
    }
}
