using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>
    /// Career screens: the story intro before a night, the shop between nights and the ending after night 7.
    /// Also shared widgets (stars, badges, numbered buttons) used by the title and the morning report.
    /// Keyboard: 1-9 pick, Enter = primary action, Esc = back (where there is one).
    /// </summary>
    public class CampaignUI : MonoBehaviour
    {
        static Sprite star;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { star = null; }

        AudioFx audioFx;
        RectTransform screen;
        readonly List<Action> keys = new List<Action>();
        Action enter, esc;
        float readyAt;

        public bool Open => screen != null;

        public void Init(AudioFx a) { audioFx = a; }

        AudioFx Audio
        {
            get
            {
                if (!audioFx) audioFx = FindAnyObjectByType<AudioFx>();
                return audioFx;
            }
        }

        void Sfx(string s) { var a = Audio; if (a) a.Play(s); }

        public static CampaignUI On(Transform canvas)
        {
            var ui = canvas.GetComponent<CampaignUI>();
            if (!ui) ui = canvas.gameObject.AddComponent<CampaignUI>();
            return ui;
        }

        void Update()
        {
            if (screen == null) return;
            var kb = Keyboard.current;
            if (kb == null || Time.unscaledTime < readyAt) return;
            for (int k = 0; k < keys.Count && k < 9; k++)
            {
                if (keys[k] == null) continue;
                if (kb[Key.Digit1 + k].wasPressedThisFrame || kb[Key.Numpad1 + k].wasPressedThisFrame) { keys[k](); return; }
            }
            if (enter != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { enter(); return; }
            if (esc != null && kb.escapeKey.wasPressedThisFrame) esc();
        }

        RectTransform NewScreen(Transform canvas, string name, float dimAlpha, bool fade = true)
        {
            Close(false);
            keys.Clear();
            enter = null; esc = null;
            readyAt = Time.unscaledTime + 0.5f;
            screen = UIKit.Node(name, canvas).Fill();
            var dim = screen.gameObject.AddComponent<Image>();
            dim.color = Palette.A(Palette.Black, dimAlpha);
            var g = screen.gameObject.AddComponent<CanvasGroup>();
            if (fade) StartCoroutine(UIKit.Fade(g, 0, 1, 0.5f));
            else readyAt = Time.unscaledTime + 0.12f;
            return screen;
        }

        public void Close(bool fade = true)
        {
            if (screen == null) return;
            var s = screen;
            screen = null;
            keys.Clear();
            enter = null; esc = null;
            if (fade && s.TryGetComponent<CanvasGroup>(out var g))
            {
                g.blocksRaycasts = false;
                StartCoroutine(UIKit.Fade(g, g.alpha, 0, 0.4f));
                Destroy(s.gameObject, 0.45f);
            }
            else Destroy(s.gameObject);
        }

        // ================================================================== NIGHT INTRO

        /// <summary>Title card + story messages before a career night. Calls begin when the player starts.</summary>
        public void ShowNightIntro(Transform canvas, Action begin)
        {
            int n = Mathf.Max(1, Campaign.CurrentNight);
            var def = Campaign.Def(n);
            var root = NewScreen(canvas, "Night intro", 0.9f);
            var shade = UIKit.Panel(root, "Shade", Palette.A(Palette.NightHorizon, 0.3f));
            shade.type = Image.Type.Simple;
            shade.sprite = null;
            shade.rectTransform.Place(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // ---- left column: the night
            var left = UIKit.Node("Left", root).Place(new Vector2(0, 0), new Vector2(0.43f, 1), new Vector2(120, 110), new Vector2(-30, -130));
            var kick = UIKit.Text(left, L.F("NIGHT {0} OF {1}  ·  {2}", n, Campaign.Nights, L.T(def.day).ToUpper()), 18, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 8;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -30), Vector2.zero);

            // seven little pips for the week
            for (int i = 0; i < Campaign.Nights; i++)
            {
                bool done = i < n - 1, now = i == n - 1;
                var pip = UIKit.Panel(left, "Pip", now ? Palette.Accent : done ? Palette.A(Palette.Accent, 0.45f) : Palette.A(Palette.PanelLine, 1f), UIKit.RoundedSmall);
                pip.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 46, -46), new Vector2(38, 6));
            }

            var title = UIKit.Text(left, L.T(def.title), 78, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.lineSpacing = -12;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -250), new Vector2(0, -70));
            var tag = UIKit.Text(left, L.T(def.tagline), 25, Palette.A(Palette.Text, 0.85f), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            tag.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -340), new Vector2(0, -260));

            var acuity = UIKit.Text(left, L.T("ACUITY"), 14, Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            acuity.characterSpacing = 6;
            acuity.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -382), new Vector2(0, -360));
            for (int i = 0; i < 5; i++)
            {
                Color c = i < def.difficulty ? (def.difficulty >= 5 ? Palette.Critical : def.difficulty >= 4 ? Palette.High : Palette.Warn) : Palette.A(Palette.PanelLine, 1f);
                var dot = UIKit.Panel(left, "Acuity", c, UIKit.Circle);
                dot.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(110 + i * 26, -362), new Vector2(18, 18));
            }

            var sb = new System.Text.StringBuilder();
            sb.Append($"<color={UIKit.Hex(Palette.TextDim)}><b>{L.T("TONIGHT")}</b></color>\n");
            foreach (var t in def.tonight) sb.Append($"<color={UIKit.Hex(Palette.Accent)}>-</color>  {L.T(t)}\n");
            var ups = new List<string>();
            foreach (var u in Campaign.Upgrades)
            {
                int lv = Campaign.Level(u.id);
                if (lv > 0) ups.Add(u.maxLevel > 1 ? L.T(u.name) + " " + lv : L.T(u.name));
            }
            sb.Append($"\n<color={UIKit.Hex(Palette.TextDim)}><b>{L.T("YOUR UPGRADES")}</b></color>\n");
            sb.Append(ups.Count > 0 ? $"<color={UIKit.Hex(Palette.Cyan)}>{string.Join("  ·  ", ups)}</color>" : $"<color={UIKit.Hex(Palette.TextDim)}>{L.T("None yet. Earn ward budget to buy them between nights.")}</color>");
            var list = UIKit.Text(left, sb.ToString(), 20, Palette.Text, TextAlignmentOptions.TopLeft);
            list.lineSpacing = 10;
            list.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 120), new Vector2(0, -415));

            var career = UIKit.Text(left, L.F("Reputation: <b>{0}</b>   ·   {1} stars   ·   Lina's confidence {2}/10   ·   Manager's trust {3}/10", Campaign.CareerRank(Campaign.TotalStars), Campaign.TotalStars, Campaign.Lina, Campaign.Trust), 15, Palette.TextDim, TextAlignmentOptions.BottomLeft);
            career.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 90), new Vector2(0, 116));

            var btnRow = UIKit.Node("Buttons", left).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 72));
            var hl = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 14; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = true; hl.childAlignment = TextAnchor.MiddleLeft;
            bool started = false;
            Action go = () =>
            {
                if (started) return;
                started = true;
                Sfx("choose");
                Close();
                begin?.Invoke();
            };
            Action back = () => { Sfx("click"); Campaign.ToTitle(); };
            var b1 = KeyBtn(btnRow, 0, L.T("Take the handover") + "   <size=15><color=#00000099>ENTER</color></size>", true, go, 400, 72, 23);
            KeyBtn(btnRow, 0, L.T("Title screen") + "   <size=14><color=#FFFFFF66>ESC</color></size>", false, back, 230, 72, 18);
            enter = go;
            esc = back;

            // ---- right column: messages
            var right = UIKit.Node("Messages", root).Place(new Vector2(0.45f, 0), new Vector2(1, 1), new Vector2(0, 110), new Vector2(-110, -150));
            var vl = right.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 18; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true; vl.childAlignment = TextAnchor.UpperLeft;
            var msgs = Campaign.IntroMessages(n);
            for (int i = 0; i < msgs.Count; i++)
            {
                var card = Message(right, msgs[i]);
                StartCoroutine(UIKit.Pop(card, 0.4f, 0.35f + i * 0.35f, 0.9f));
                var cg = card.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                StartCoroutine(UIKit.Fade(cg, 0, 1, 0.45f, 0.35f + i * 0.35f));
            }

            var tp = title.rectTransform.anchoredPosition;
            StartCoroutine(UIKit.Slide(title.rectTransform, tp + new Vector2(0, -30), tp, 0.8f, 0.1f));
            StartCoroutine(UIKit.Pop(b1.transform, 0.45f, 0.8f, 0.85f));
        }

        static RectTransform Message(Transform parent, StoryMessage m)
        {
            var panel = UIKit.Panel(parent, "Message", Palette.A(Palette.PanelRaised, 0.95f));
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(38, 30, 22, 26);
            vl.spacing = 6; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;

            var stripe = UIKit.Panel(panel.transform, "Stripe", m.tint, UIKit.RoundedSmall);
            stripe.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            stripe.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(12, 16), new Vector2(17, -16));

            string kind = L.T(m.kind == "TEXT" ? "TEXT MESSAGE" : m.kind == "HANDOVER" ? "HANDOVER NOTE" : m.kind);
            var k = UIKit.Text(panel.transform, $"{kind}  <color={UIKit.Hex(Palette.TextDim)}>·  {m.from}</color>", 14, m.tint, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            k.characterSpacing = 3;
            if (!string.IsNullOrEmpty(m.subject))
                UIKit.Text(panel.transform, m.subject, 23, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            var body = UIKit.Text(panel.transform, m.body, m.kind == "TEXT" ? 20 : 18, Palette.A(Palette.Text, 0.9f), TextAlignmentOptions.TopLeft, m.kind == "TEXT" ? FontStyles.Italic : FontStyles.Normal);
            body.lineSpacing = 6;
            return panel.rectTransform;
        }

        // ================================================================== SHOP

        /// <summary>Spend the ward budget between nights. done is called when the player starts the next night.</summary>
        public void ShowShop(Transform canvas, Action done)
        {
            BuildShop(canvas, done, true);
        }

        void BuildShop(Transform canvas, Action done, bool animate)
        {
            var root = NewScreen(canvas, "Shop", 0.86f, animate);
            var face = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Accent, 0.4f));
            var outer = (RectTransform)face.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1560, 960));
            var t = face.transform;
            int next = Campaign.NextNight;
            var def = Campaign.Def(next);

            var kick = UIKit.Text(t, L.T("BETWEEN SHIFTS  ·  WARD BUDGET"), 15, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -66), new Vector2(-50, -40));
            var head = UIKit.Text(t, L.T("Spend it on the ward"), 46, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            head.rectTransform.Place(new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(50, -130), new Vector2(0, -68));
            var budget = UIKit.Text(t, $"<size=16><color={UIKit.Hex(Palette.TextDim)}>{L.T("AVAILABLE")}</color></size>\nEUR {Campaign.Save.budget}", 44, Palette.Accent, TextAlignmentOptions.TopRight, FontStyles.Bold);
            budget.lineSpacing = -8;
            budget.rectTransform.Place(new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(0, -140), new Vector2(-50, -40));

            var nextLine = UIKit.Panel(t, "Next", Palette.A(Palette.PanelRaised, 0.9f));
            nextLine.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -208), new Vector2(-50, -150));
            string nextHead = L.F("NEXT  ·  NIGHT {0}, {1}:  {2}", next, L.T(def.day).ToUpper(), L.T(def.title));
            var nl = UIKit.Text(nextLine.transform, $"<color={UIKit.Hex(Palette.Accent)}><b>{nextHead}</b></color>   <color={UIKit.Hex(Palette.TextDim)}>{L.T(def.tagline)}</color>", 18, Palette.Text, TextAlignmentOptions.MidlineLeft);
            nl.rectTransform.Fill(18);

            var grid = UIKit.Node("Grid", t).Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(50, 128), new Vector2(-50, -228));
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(353, 284);
            gl.spacing = new Vector2(16, 16);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 4;

            for (int i = 0; i < Campaign.Upgrades.Length; i++)
            {
                var u = Campaign.Upgrades[i];
                int key = i + 1;
                Action buy = () =>
                {
                    if (Campaign.Buy(u)) { Sfx("ping"); BuildShop(canvas, done, false); }
                    else Sfx("deny");
                };
                keys.Add(buy);
                ShopTile(grid, u, key, buy, animate ? 0.15f + i * 0.04f : -1f);
            }

            var foot = UIKit.Node("Footer", t).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(50, 34), new Vector2(-50, 104));
            var hint = UIKit.Text(foot, L.F("Press <b>1-8</b> to buy  ·  <b>Enter</b> to start the night  ·  Upgrades last the whole career (the bank HCA is for one night).  Total stars: <b>{0}</b>", Campaign.TotalStars), 16, Palette.TextDim, TextAlignmentOptions.MidlineLeft);
            hint.rectTransform.Place(Vector2.zero, new Vector2(0.62f, 1), Vector2.zero, Vector2.zero);
            bool going = false;
            Action start = () =>
            {
                if (going) return;
                going = true;
                Sfx("choose");
                done?.Invoke();
            };
            var sbtn = KeyBtn(foot, 0, L.F("Start night {0}", next) + "   <size=15><color=#00000099>ENTER</color></size>", true, start, 0, 0, 23);
            ((RectTransform)sbtn.transform).Place(new Vector2(0.66f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            enter = start;
            if (animate) StartCoroutine(UIKit.Pop(outer, 0.5f, 0f, 0.94f));
        }

        void ShopTile(Transform grid, UpgradeDef u, int key, Action buy, float popDelay)
        {
            int lv = Campaign.Level(u.id);
            bool can = Campaign.CanBuy(u, out var why);
            bool maxed = lv >= u.maxLevel;

            var tile = UIKit.Panel(grid, u.name, maxed ? Palette.A(u.tint, 0.14f) : Palette.A(Palette.PanelRaised, 0.95f));
            var ic = UIKit.Panel(tile.transform, "Icon", maxed || can ? u.tint : Palette.A(u.tint, 0.45f), UIKit.Circle);
            ic.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(54, 54));
            var gt = UIKit.Text(ic.transform, u.glyph, 20, Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
            gt.rectTransform.Fill();

            string lvText = u.consumable ? (lv > 0 ? L.T("BOOKED") : L.T("ONE NIGHT")) : u.maxLevel > 1 ? L.F("LEVEL {0}/{1}", lv, u.maxLevel) : (lv > 0 ? L.T("OWNED") : L.T("PERMANENT"));
            var lvt = UIKit.Text(tile.transform, lvText, 13, maxed ? u.tint : Palette.TextDim, TextAlignmentOptions.TopRight, FontStyles.Bold);
            lvt.characterSpacing = 4;
            lvt.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(90, -44), new Vector2(-18, -20));
            var name = UIKit.Text(tile.transform, L.T(u.name), 21, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -128), new Vector2(-18, -86));
            var desc = UIKit.Text(tile.transform, L.T(u.desc), 15, Palette.A(Palette.Text, 0.72f), TextAlignmentOptions.TopLeft);
            desc.lineSpacing = 4;
            desc.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(20, 72), new Vector2(-18, -124));

            string label = maxed ? why : L.F("Buy   EUR {0}", u.price);
            if (!maxed && !can) label = L.F("EUR {0}  <size=14>· need {1} more</size>", u.price, u.price - Campaign.Save.budget);
            var b = KeyBtn(tile.transform, maxed ? 0 : key, label, can, buy, 0, 0, 19);
            var brt = (RectTransform)b.transform;
            brt.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 14), new Vector2(-16, 60));
            if (!can)
            {
                b.GetComponent<Image>().color = Palette.A(Palette.PanelLine, 0.6f);
                foreach (var tx in b.GetComponentsInChildren<TextMeshProUGUI>()) tx.color = Palette.TextDim;
            }
            if (popDelay >= 0f) StartCoroutine(UIKit.Pop(tile.transform, 0.35f, popDelay, 0.9f));
        }

        // ================================================================== ENDING

        public void ShowEnding(Transform canvas, Action done)
        {
            var root = NewScreen(canvas, "Ending", 0.9f);
            var face = UIKit.Card(root, "Card", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.Accent, 0.5f));
            var outer = (RectTransform)face.transform.parent.parent;
            outer.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 940));
            var t = face.transform;

            string ending = Campaign.EndingText();
            int nl = ending.IndexOf('\n');
            string title = nl > 0 ? ending.Substring(0, nl) : L.T("Your week");
            string body = nl > 0 ? ending.Substring(nl + 1) : ending;

            var kick = UIKit.Text(t, L.T("MONDAY, 09:00  ·  THE END OF YOUR FIRST WEEK"), 15, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -76), new Vector2(-60, -50));
            var head = UIKit.Text(t, title, 60, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            head.rectTransform.Place(new Vector2(0, 1), new Vector2(0.62f, 1), new Vector2(60, -160), new Vector2(0, -82));
            var bt = UIKit.Text(t, body, 20, Palette.A(Palette.Text, 0.9f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            bt.lineSpacing = 8;
            bt.rectTransform.Place(new Vector2(0, 0), new Vector2(0.6f, 1), new Vector2(60, 130), new Vector2(0, -180));

            // right: the week in stars
            var side = UIKit.Panel(t, "Week", Palette.A(Palette.PanelRaised, 0.9f));
            side.rectTransform.Place(new Vector2(0.63f, 0), new Vector2(1, 1), new Vector2(0, 130), new Vector2(-50, -90));
            var rank = UIKit.Text(side.transform, $"<size=14><color={UIKit.Hex(Palette.TextDim)}>{L.T("REPUTATION")}</color></size>\n{Campaign.CareerRank(Campaign.TotalStars)}", 36, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            rank.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -110), new Vector2(-20, -20));
            for (int i = 0; i < Campaign.Nights; i++)
            {
                var d = Campaign.Def(i + 1);
                float y = -130 - i * 50;
                var l = UIKit.Text(side.transform, $"<color={UIKit.Hex(Palette.TextDim)}>{Campaign.DayShort(i + 1)}</color>  {L.T(d.title)}", 17, Palette.Text, TextAlignmentOptions.MidlineLeft);
                l.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, y - 40), new Vector2(-130, y));
                var s = Stars(side.transform, Campaign.Save.stars[i], 26, 4);
                s.At(new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-24, y - 20), new Vector2(3 * 30, 28));
            }
            var tot = UIKit.Text(side.transform, L.F("{0} / {1} stars   ·   EUR {2} earned", Campaign.TotalStars, Campaign.Nights * 3, Campaign.Save.earnedTotal), 16, Palette.TextDim, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            tot.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(26, 18), new Vector2(-20, 50));

            var row = UIKit.Node("Buttons", t).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 40), new Vector2(-50, 108));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 16; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            Action toTitle = () => { Sfx("choose"); done?.Invoke(); };
            Action again = () => { Sfx("choose"); Campaign.NewCareer(); };
            KeyBtn(row, 1, L.T("Back to the title"), true, toTitle, 0, 0, 22);
            KeyBtn(row, 2, L.T("Start a new week (keep your badges)"), false, again, 0, 0, 20);
            keys.Add(toTitle); keys.Add(again);
            enter = toTitle;
            StartCoroutine(UIKit.Pop(outer, 0.6f, 0.1f, 0.94f));
        }

        // ================================================================== SHARED WIDGETS

        public static Sprite StarSprite
        {
            get
            {
                if (star == null) star = MakeStar(64);
                return star;
            }
        }

        static Sprite MakeStar(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? 0.48f : 0.21f;
                pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.47f + Mathf.Sin(a) * r);
            }
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / 4f) / n, (y + (sy + 0.5f) / 4f) / n);
                    if (Inside(pts, p)) hits++;
                }
                px[y * n + x] = new Color(1, 1, 1, hits / 16f);
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    c = !c;
            }
            return c;
        }

        /// <summary>Three stars, filled up to count.</summary>
        public static RectTransform Stars(Transform parent, int count, float size, float gap)
        {
            var row = UIKit.Node("Stars", parent);
            for (int i = 0; i < 3; i++)
            {
                var img = UIKit.Panel(row, "Star", i < count ? Palette.Accent : Palette.A(Palette.PanelLine, 1f), StarSprite);
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * (size + gap), 0), new Vector2(size, size));
            }
            return row;
        }

        /// <summary>A round badge with a short glyph and (optionally) its name underneath.</summary>
        public static RectTransform BadgeChip(Transform parent, BadgeDef b, bool earned, float size, bool showName)
        {
            var node = UIKit.Node("Badge " + b.name, parent);
            var ring = UIKit.Panel(node, "Ring", earned ? b.tint : Palette.A(Palette.PanelLine, 0.9f), UIKit.Circle);
            ring.raycastTarget = false;
            ring.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(size, size));
            var inner = UIKit.Panel(ring.transform, "Inner", earned ? Palette.A(b.tint, 0.85f) : Palette.A(Palette.Panel, 0.95f), UIKit.Circle);
            inner.raycastTarget = false;
            inner.rectTransform.Fill(3);
            var g = UIKit.Text(inner.transform, earned ? b.glyph : "?", size * 0.36f, earned ? Palette.Panel : Palette.TextDim, TextAlignmentOptions.Center, FontStyles.Bold);
            g.rectTransform.Fill();
            if (showName)
            {
                var l = UIKit.Text(node, L.T(b.name), 11, earned ? Palette.Text : Palette.TextDim, TextAlignmentOptions.Top, FontStyles.Bold);
                l.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(-6, -size - 32), new Vector2(6, -size - 3));
            }
            return node;
        }

        /// <summary>A button with an optional number chip on the left. width/height 0 = no LayoutElement.</summary>
        public static Button KeyBtn(Transform parent, int key, string label, bool primary, Action act, float width, float height, float fontSize = 20)
        {
            Color fill = primary ? Palette.Accent : Palette.PanelRaised;
            Color text = primary ? Palette.Panel : Palette.Text;
            var b = UIKit.Btn(parent, "", fill, text, fontSize, act, out var t);
            if (width > 0 || height > 0)
            {
                var le = b.gameObject.AddComponent<LayoutElement>();
                if (width > 0) { le.preferredWidth = width; le.minWidth = width * 0.7f; }
                if (height > 0) le.preferredHeight = height;
            }
            t.text = label;
            t.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(key > 0 ? 50 : 14, 4), new Vector2(-14, -4));
            if (key > 0)
            {
                var chip = UIKit.Panel(b.transform, "Key", primary ? Palette.A(Palette.Panel, 0.85f) : Palette.A(Palette.Accent, 0.9f), UIKit.Circle);
                chip.raycastTarget = false;
                chip.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 30));
                var kt = UIKit.Text(chip.transform, key.ToString(), 15, primary ? Palette.Accent : Palette.Panel, TextAlignmentOptions.Center, FontStyles.Bold);
                kt.rectTransform.Fill();
            }
            return b;
        }

        // ================================================================== TITLE AND REPORT BLOCKS

        /// <summary>Career summary and badge cabinet for the title screen (right side, vertically centred).</summary>
        public static RectTransform CareerPanel(Transform parent)
        {
            var s = Campaign.Save;
            var panel = UIKit.Panel(parent, "Career", Palette.A(Palette.Panel, 0.78f));
            panel.rectTransform.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-90, -40), new Vector2(560, 700));
            var line = UIKit.Panel(panel.transform, "Line", Palette.A(Palette.Accent, 0.8f), UIKit.RoundedSmall);
            line.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -6), new Vector2(-30, -2));
            var t = panel.transform;

            var kick = UIKit.Text(t, L.T("YOUR CAREER"), 14, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            kick.characterSpacing = 6;
            kick.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -50), new Vector2(-30, -26));

            if (s.started)
            {
                var rank = UIKit.Text(t, Campaign.CareerRank(Campaign.TotalStars), 34, Palette.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                rank.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -96), new Vector2(-30, -52));
                string state = Campaign.WeekFinished ? L.T("Week complete") : L.F("Next: night {0} of {1}", Campaign.NextNight, Campaign.Nights);
                var sub = UIKit.Text(t, L.F("{0}   ·   {1} stars   ·   EUR {2}", state, Campaign.TotalStars, s.budget), 16, Palette.TextDim, TextAlignmentOptions.TopLeft);
                sub.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -124), new Vector2(-30, -100));
                for (int i = 0; i < Campaign.Nights; i++)
                {
                    var d = Campaign.Def(i + 1);
                    bool played = i < s.night - 1;
                    float y = -140 - i * 33;
                    var l = UIKit.Text(t, $"<color={UIKit.Hex(Palette.TextDim)}>{Campaign.DayShort(i + 1)}</color>  {L.T(d.title)}", 16, played ? Palette.Text : Palette.A(Palette.TextDim, 0.7f), TextAlignmentOptions.MidlineLeft);
                    l.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, y - 30), new Vector2(-130, y));
                    var st = Stars(t, played ? s.stars[i] : 0, 22, 3);
                    st.At(new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-30, y - 15), new Vector2(3 * 25, 24));
                }
            }
            else
            {
                var intro = UIKit.Text(t, "<b>" + L.T("Your first week in charge") + "</b>\n" + L.T("Seven nights on Ward 4B, Monday to Sunday. A story that remembers what you did. Earn stars and ward budget, buy upgrades for your ward, and see how your week ends."), 18, Palette.A(Palette.Text, 0.85f), TextAlignmentOptions.TopLeft);
                intro.lineSpacing = 6;
                intro.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -380), new Vector2(-30, -62));
            }

            int have = 0;
            foreach (var b in Campaign.Badges) if (Campaign.HasBadge(b.id)) have++;
            var bk = UIKit.Text(t, L.T("BADGES") + $"  <color={UIKit.Hex(Palette.Text)}>{have} / {Campaign.Badges.Length}</color>", 14, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            bk.characterSpacing = 5;
            bk.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 218), new Vector2(-30, 240));
            for (int i = 0; i < Campaign.Badges.Length; i++)
            {
                var b = Campaign.Badges[i];
                int col = i % 6, rowi = i / 6;
                var chip = BadgeChip(t, b, Campaign.HasBadge(b.id), 46, true);
                chip.At(new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(30 + 41 + col * 83, 204 - rowi * 96), new Vector2(80, 90));
            }
            return panel.rectTransform;
        }

        /// <summary>Stars, rank, budget and new badges at the top of the morning report.</summary>
        public static void ReportBlock(Transform content, NightResult r)
        {
            var block = UIKit.Panel(content, "Career result", Palette.A(Palette.PanelRaised, 0.9f));
            block.gameObject.AddComponent<LayoutElement>().preferredHeight = 214;
            var t = block.transform;

            // stars and rank
            var st = Stars(t, r.stars, 52, 8);
            st.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -26), new Vector2(3 * 60, 52));
            var rk = UIKit.Text(t, $"<size=13><color={UIKit.Hex(Palette.TextDim)}>{L.T("TONIGHT'S RATING")}</color></size>\n{r.rank}", 28, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            rk.rectTransform.Place(new Vector2(0, 1), new Vector2(0.33f, 1), new Vector2(30, -204), new Vector2(0, -90));
            rk.enableAutoSizing = true; rk.fontSizeMin = 16; rk.fontSizeMax = 28;

            if (r.night > 0)
            {
                var head = UIKit.Text(t, L.F("<size=13><color={0}>WARD BUDGET</color></size>\n+EUR {1}   <size=16><color={0}>total EUR {2}</color></size>", UIKit.Hex(Palette.TextDim), r.earned, r.budget), 30, Palette.Good, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                head.rectTransform.Place(new Vector2(0.34f, 1), new Vector2(0.68f, 1), new Vector2(0, -84), new Vector2(0, -18));
                var lines = UIKit.Text(t, string.Join("\n", r.earnLines), 14, Palette.A(Palette.Text, 0.75f), TextAlignmentOptions.TopLeft);
                lines.lineSpacing = 2;
                lines.rectTransform.Place(new Vector2(0.34f, 0), new Vector2(0.68f, 1), new Vector2(0, 12), new Vector2(0, -90));
            }
            else
            {
                var free = UIKit.Text(t, "<size=13><color=" + UIKit.Hex(Palette.TextDim) + ">" + L.T("FREE SHIFT") + "</color></size>\n" + L.T("Play a career to earn ward budget, buy upgrades and follow the story."), 18, Palette.Text, TextAlignmentOptions.TopLeft);
                free.rectTransform.Place(new Vector2(0.34f, 0), new Vector2(0.68f, 1), new Vector2(0, 16), new Vector2(0, -18));
            }

            // badges
            var bt = UIKit.Text(t, r.newBadges.Count > 0 ? L.T("NEW BADGES") : L.T("NO NEW BADGES TONIGHT"), 13, r.newBadges.Count > 0 ? Palette.Accent : Palette.TextDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            bt.characterSpacing = 4;
            bt.rectTransform.Place(new Vector2(0.7f, 1), new Vector2(1, 1), new Vector2(0, -40), new Vector2(-20, -18));
            if (r.newBadges.Count == 0)
            {
                int have = 0;
                foreach (var b in Campaign.Badges) if (Campaign.HasBadge(b.id)) have++;
                var hint = UIKit.Text(t, L.F("{0} of {1} collected. Try for one you don't have yet:", have, Campaign.Badges.Length) + $"\n<color={UIKit.Hex(Palette.Text)}>{NextBadgeHint()}</color>", 15, Palette.TextDim, TextAlignmentOptions.TopLeft);
                hint.rectTransform.Place(new Vector2(0.7f, 0), new Vector2(1, 1), new Vector2(0, 16), new Vector2(-20, -46));
            }
            for (int i = 0; i < r.newBadges.Count && i < 8; i++)
            {
                var b = Campaign.Badge(r.newBadges[i]);
                if (b == null) continue;
                var chip = BadgeChip(t, b, true, 50, true);
                int col = i % 4, row = i / 4;
                chip.At(new Vector2(0.7f, 1), new Vector2(0.5f, 1), new Vector2(42 + col * 84, -52 - row * 86), new Vector2(82, 84));
            }

            if (r.inspection)
            {
                var ins = UIKit.Text(content, r.inspectionPassed
                    ? $"<color={UIKit.Hex(Palette.Good)}><b>{L.T("INSPECTION PASSED.")}</b></color>  " + L.T("Mr. de Wit's report: \"An honest, safe ward with a team that speaks up.\"")
                    : $"<color={UIKit.Hex(Palette.Critical)}><b>" + L.T("INSPECTION: REQUIRES IMPROVEMENT.") + "</b></color>  " + L.T("Mr. de Wit's report lists concerns about safety, honesty or staffing on 4B."), 18, Palette.Text, TextAlignmentOptions.TopLeft);
                ins.rectTransform.sizeDelta = new Vector2(0, 30);
            }
        }

        static string NextBadgeHint()
        {
            foreach (var b in Campaign.Badges)
                if (!Campaign.HasBadge(b.id)) return L.T(b.name) + ": " + L.T(b.desc);
            return L.T("You have them all. Matron would be proud.");
        }
    }
}
