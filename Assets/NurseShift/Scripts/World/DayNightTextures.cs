using UnityEngine;

namespace NurseShift
{
    /// <summary>Procedural daytime textures: a bright sky with clouds, a hazy city skyline and park trees.</summary>
    public static class DayNightTextures
    {
        static Texture2D daySky;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { daySky = null; }

        static readonly Color Zenith = new Color(0.40f, 0.64f, 0.92f);
        static readonly Color Horizon = new Color(0.82f, 0.90f, 0.97f);
        static readonly Color Haze = new Color(0.70f, 0.78f, 0.87f);
        static readonly Color CityNear = new Color(0.58f, 0.66f, 0.76f);
        static readonly Color CityFar = new Color(0.68f, 0.76f, 0.86f);
        static readonly Color Leaf = new Color(0.40f, 0.62f, 0.40f);
        static readonly Color LeafLight = new Color(0.62f, 0.80f, 0.48f);
        static readonly Color LeafDark = new Color(0.24f, 0.42f, 0.30f);

        /// <summary>Daytime window backdrop (same layout as Tex.NightSky: horizon low, sky above). Cached.</summary>
        public static Texture2D DaySky()
        {
            if (daySky) return daySky;
            const int w = 192, h = 240;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "DaySky" };
            var px = new Color[w * h];
            var rnd = new System.Random(11);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                // sky gradient
                var c = Color.Lerp(Horizon, Zenith, Mathf.SmoothStep(0.2f, 1f, v));
                // soft sun glow towards the upper left
                float sd = Vector2.Distance(new Vector2(u * 1.2f, v), new Vector2(0.18f, 0.95f));
                c = Color.Lerp(c, new Color(1f, 0.97f, 0.88f), Mathf.Clamp01(0.55f - sd) * 0.9f);
                // fluffy cumulus clouds
                if (v > 0.36f)
                {
                    float n = Fbm(u * 3.2f + 7.1f, v * 5.5f + 1.3f);
                    float cover = Mathf.SmoothStep(0.36f, 0.6f, v) * 0.85f;
                    float cl = Mathf.Clamp01((n - 0.52f) * 5f) * cover;
                    if (cl > 0f)
                    {
                        float shade = Fbm(u * 3.2f + 7.1f, v * 5.5f - 0.35f); // lighter tops, greyer bellies
                        var cloud = Color.Lerp(new Color(0.80f, 0.84f, 0.90f), new Color(1f, 1f, 0.98f), Mathf.Clamp01((n - shade) * 6f + 0.6f));
                        c = Color.Lerp(c, cloud, cl);
                    }
                }
                // haze band on the horizon
                c = Color.Lerp(c, Haze, Mathf.Clamp01(1f - Mathf.Abs(v - 0.3f) / 0.08f) * 0.35f);
                // far skyline
                float farTop = 0.27f + 0.07f * Mathf.PerlinNoise(Mathf.Floor(x / 7f) * 0.9f, 3.7f);
                if (v < farTop) c = Color.Lerp(c, CityFar, 0.85f);
                // near skyline: blocky buildings with rows of windows
                int col = x / 12;
                float nearTop = 0.22f + 0.11f * Mathf.PerlinNoise(col * 0.83f, 9.1f);
                if (col % 4 == 1) nearTop += 0.04f; // the odd tower
                if (v < nearTop)
                {
                    c = CityNear * (0.92f + 0.08f * ((col * 37) % 5) / 4f);
                    if (x % 12 == 0) c *= 0.9f; // edges between blocks
                    if ((x % 4 == 1 || x % 4 == 2) && (y % 6 == 2 || y % 6 == 3)) c = Color.Lerp(c, new Color(0.86f, 0.92f, 0.98f), 0.55f);
                    // sunlit left faces
                    if (x % 12 < 3) c = Color.Lerp(c, new Color(0.95f, 0.92f, 0.85f), 0.25f);
                }
                // tree canopy in the hospital park
                float tree = 0.13f + 0.06f * Fbm(u * 9f, 2.2f) + 0.035f * Mathf.Sin(u * 70f + Mathf.Sin(u * 13f) * 2f);
                if (v < tree)
                {
                    float leafN = Fbm(u * 26f, v * 26f);
                    var lc = Color.Lerp(LeafDark, Leaf, Mathf.Clamp01(leafN * 1.6f - 0.1f));
                    // sunlit crowns
                    lc = Color.Lerp(lc, LeafLight, Mathf.Clamp01((v - (tree - 0.035f)) / 0.035f) * 0.6f);
                    c = Color.Lerp(lc, LeafDark, Mathf.Clamp01((0.05f - v) / 0.05f) * 0.5f);
                }
                // subtle dither so the gradient does not band
                c += new Color(1, 1, 1, 0) * (((float)rnd.NextDouble() - 0.5f) * 0.012f);
                c.a = 1f;
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply(false, false);
            daySky = t;
            return t;
        }

        static float Fbm(float x, float y)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < 4; i++)
            {
                s += a * Mathf.PerlinNoise(x * f, y * f);
                f *= 2.03f; a *= 0.5f;
            }
            return s / 0.9375f;
        }
    }
}
