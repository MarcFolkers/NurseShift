using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// ART BIBLE
    /// Style: Stylised night-ward diorama. Soft, rounded low-poly shapes; cool moonlit blues
    ///        broken by warm pools of lamp light. Clinical status colours are the only saturated hues.
    /// Mood:  03:00 on a hospital ward. Moonlight through tall windows, warm reading lamps,
    ///        glowing monitors. Calm on the surface, tension underneath.
    /// Every colour in the project reads from this file.
    /// </summary>
    public static class Palette
    {
        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Color A(Color c, float a) { c.a = a; return c; }

        // ---------- World ----------
        public static readonly Color Floor = H("#3B4A63");
        public static readonly Color FloorAlt = H("#34425A");
        public static readonly Color Wall = H("#6A7FA3");
        public static readonly Color WallLow = H("#53658A");
        public static readonly Color Trim = H("#B4C3DD");
        public static readonly Color Linen = H("#E9EEF6");
        public static readonly Color Metal = H("#AEB9CC");
        public static readonly Color MetalDark = H("#5D6B85");
        public static readonly Color Wood = H("#C9A27A");
        public static readonly Color Plant = H("#5FA98A");
        public static readonly Color PlantDark = H("#3F7D68");
        public static readonly Color Curtain = H("#8FB8C9");
        public static readonly Color CurtainAlt = H("#A9A3D6");
        public static readonly Color Night = H("#0B1222");
        public static readonly Color NightHorizon = H("#1E3260");
        public static readonly Color Moon = H("#BFD3FF");
        public static readonly Color MoonLight = H("#8FA9F0");
        public static readonly Color LampWarm = H("#FFC98A");
        public static readonly Color Screen = H("#5AD1E6");
        public static readonly Color Shadow = H("#18213A");

        public static readonly Color[] Blankets =
        {
            H("#7FB5B0"), H("#D9A0A6"), H("#9FB4E0"), H("#E3C08D"), H("#B7A3D9"), H("#8FC2A0"), H("#C9B6A0")
        };

        public static readonly Color[] Skin =
        {
            H("#F1C9A5"), H("#C68E65"), H("#8D5A3B"), H("#E0AC85"), H("#F5D6BE")
        };

        public static readonly Color Hair = H("#3A2E2A");
        public static readonly Color HairGrey = H("#C9CCD3");

        // ---------- Staff scrubs ----------
        public static readonly Color ScrubCharge = H("#2D4E8A");
        public static readonly Color ScrubNurse = H("#3FA7A3");
        public static readonly Color ScrubHca = H("#9C7FD0");
        public static readonly Color ScrubAgency = H("#7E9C6E");
        public static readonly Color ScrubFloat = H("#C98B6B");

        // ---------- UI ----------
        public static readonly Color Panel = H("#0F1626");
        public static readonly Color PanelRaised = H("#18223A");
        public static readonly Color PanelLine = H("#2A3A5C");
        public static readonly Color Text = H("#EAF0FA");
        public static readonly Color TextDim = H("#8C9BB8");
        public static readonly Color Accent = H("#FFB547");
        public static readonly Color Cyan = H("#5AD1E6");
        public static readonly Color Black = H("#05080F");

        // ---------- Clinical status ----------
        public static readonly Color Good = H("#4ED6A0");
        public static readonly Color Warn = H("#FFC247");
        public static readonly Color High = H("#FF8A3D");
        public static readonly Color Critical = H("#FF4D6A");
        public static readonly Color Stale = H("#7C8AA5");
        public static readonly Color Calm = H("#9DB8FF");

        public static Color ForNews(int news, bool stale = false)
        {
            if (stale) return Stale;
            if (news >= 7) return Critical;
            if (news >= 5) return High;
            if (news >= 3) return Warn;
            return Good;
        }

        public static Color ForSubScore(int s)
        {
            switch (s)
            {
                case 0: return Text;
                case 1: return Warn;
                case 2: return High;
                default: return Critical;
            }
        }
    }
}
