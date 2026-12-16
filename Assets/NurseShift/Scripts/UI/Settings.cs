using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NurseShift
{
    /// <summary>Player settings (volumes 0-10 and mute), saved in PlayerPrefs. AudioFx reads them every frame.</summary>
    public static class GameSettings
    {
        const string Prefix = "NurseShift.Settings.";
        static bool loaded;
        static int music = 7, ambience = 7, sounds = 8;
        static bool muted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            music = PlayerPrefs.GetInt(Prefix + "Music", 7);
            ambience = PlayerPrefs.GetInt(Prefix + "Ambience", 7);
            sounds = PlayerPrefs.GetInt(Prefix + "Sounds", 8);
            muted = PlayerPrefs.GetInt(Prefix + "Muted", 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;
        }

        static void Save()
        {
            PlayerPrefs.SetInt(Prefix + "Music", music);
            PlayerPrefs.SetInt(Prefix + "Ambience", ambience);
            PlayerPrefs.SetInt(Prefix + "Sounds", sounds);
            PlayerPrefs.SetInt(Prefix + "Muted", muted ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = muted ? 0f : 1f;
            Changed?.Invoke();
        }

        public static event Action Changed;

        public static int Music { get { Load(); return music; } set { Load(); music = Mathf.Clamp(value, 0, 10); Save(); } }
        public static int Ambience { get { Load(); return ambience; } set { Load(); ambience = Mathf.Clamp(value, 0, 10); Save(); } }
        public static int Sounds { get { Load(); return sounds; } set { Load(); sounds = Mathf.Clamp(value, 0, 10); Save(); } }
        public static bool Muted { get { Load(); return muted; } set { Load(); muted = value; Save(); } }

        /// <summary>Volume factor 0-1 with a gentle curve, so the low steps are still audible.</summary>
        public static float Curve(int v) => v <= 0 ? 0f : Mathf.Pow(v / 10f, 1.6f);
    }

    /// <summary>The sound settings card, used in the pause menu and on the title screen.</summary>
    public static class SettingsCard
    {
        public static RectTransform Build(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Action<string> sfx)
        {
            var card = UIKit.Card(parent, "Settings", Palette.A(Palette.Panel, 0.97f), Palette.A(Palette.PanelLine, 1f));
            var outer = (RectTransform)card.transform.parent.parent;
            outer.At(anchor, pivot, pos, new Vector2(420, 330));

            var head = UIKit.Text(card.transform, L.T("SOUND"), 15, Palette.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            head.characterSpacing = 6;
            head.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -44), new Vector2(-26, -18));
            var keyHint = UIKit.Text(card.transform, L.T("M  mutes everything, anytime"), 13, Palette.TextDim, TextAlignmentOptions.TopRight);
            keyHint.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -44), new Vector2(-26, -20));

            Row(card.transform, 0, L.T("Music"), () => GameSettings.Music, v => GameSettings.Music = v, sfx);
            Row(card.transform, 1, L.T("Ward ambience"), () => GameSettings.Ambience, v => GameSettings.Ambience = v, sfx);
            Row(card.transform, 2, L.T("Sounds and alarms"), () => GameSettings.Sounds, v => GameSettings.Sounds = v, sfx);

            TextMeshProUGUI muteLabel = null;
            var mute = UIKit.Btn(card.transform, "", Palette.PanelRaised, Palette.Text, 19, null, out muteLabel);
            ((RectTransform)mute.transform).At(new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 22), new Vector2(358, 52));
            void RefreshMute()
            {
                if (!muteLabel) return;
                muteLabel.text = GameSettings.Muted ? "<color=" + UIKit.Hex(Palette.High) + ">" + L.T("Muted") + "</color>  " + L.T("·  click to unmute") : L.T("Sound on  ·  click to mute");
            }
            mute.onClick.AddListener(() => { GameSettings.Muted = !GameSettings.Muted; RefreshMute(); });
            RefreshMute();
            var watcher = card.gameObject.AddComponent<SettingsWatcher>();
            watcher.onChanged = RefreshMute;
            return outer;
        }

        static void Row(Transform parent, int i, string label, Func<int> get, Action<int> set, Action<string> sfx)
        {
            float y = -80 - i * 64;
            var l = UIKit.Text(parent, label, 18, Palette.Text, TextAlignmentOptions.Left);
            l.rectTransform.At(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, y), new Vector2(160, 30));

            var segs = new Image[10];
            for (int k = 0; k < 10; k++)
            {
                segs[k] = UIKit.Panel(parent, "Seg", Palette.PanelLine, UIKit.RoundedSmall);
                segs[k].rectTransform.At(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(232 + k * 12, y), new Vector2(9, 20));
            }
            void Refresh()
            {
                int v = get();
                for (int k = 0; k < 10; k++) segs[k].color = k < v ? (GameSettings.Muted ? Palette.TextDim : Palette.Accent) : Palette.A(Palette.PanelLine, 1f);
            }
            var minus = UIKit.Btn(parent, "-", Palette.PanelRaised, Palette.Text, 22, () => { set(get() - 1); Refresh(); sfx?.Invoke("click"); }, out _);
            ((RectTransform)minus.transform).At(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(188, y), new Vector2(36, 36));
            var plus = UIKit.Btn(parent, "+", Palette.PanelRaised, Palette.Text, 22, () => { set(get() + 1); Refresh(); sfx?.Invoke("click"); }, out _);
            ((RectTransform)plus.transform).At(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(358, y), new Vector2(36, 36));
            Refresh();
            GameSettings.Changed += Refresh;
            var w = l.gameObject.AddComponent<SettingsWatcher>();
            w.onDestroy = () => GameSettings.Changed -= Refresh;
        }
    }

    /// <summary>Keeps a settings card in step when the settings change elsewhere (the M key), and unhooks on destroy.</summary>
    public class SettingsWatcher : MonoBehaviour
    {
        public Action onChanged, onDestroy;
        void OnEnable() { GameSettings.Changed += Fire; }
        void OnDisable() { GameSettings.Changed -= Fire; }
        void Fire() => onChanged?.Invoke();
        void OnDestroy() => onDestroy?.Invoke();
    }
}
