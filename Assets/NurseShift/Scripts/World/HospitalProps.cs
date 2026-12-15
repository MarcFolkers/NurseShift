using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NurseShift
{
    /// <summary>
    /// Reusable hospital prop builders (stylised, low-poly, no colliders, no lights).
    /// Convention for every builder: the prop root sits at <c>pos</c> and its front faces <c>face</c>.
    /// In the prop's local space -Z is the front (into the room) and +Z points into the wall; y = 0 is the given pos.
    /// Wall props: pass a point on the wall surface. Floor props: pass a point on the floor.
    /// </summary>
    public static class HospitalProps
    {
        static readonly Dictionary<Color, Material> glowCache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> shinyCache = new Dictionary<Color, Material>();
        static Texture2D vinyl, ceiling;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            glowCache.Clear();
            shinyCache.Clear();
            vinyl = null;
            ceiling = null;
        }

        // ------------------------------------------------------------------ colours
        public static readonly Color Plastic = new Color(0.88f, 0.91f, 0.95f);
        public static readonly Color Steel = new Color(0.72f, 0.77f, 0.84f);
        public static readonly Color Oxygen = new Color(0.30f, 0.80f, 0.55f);
        public static readonly Color Suction = new Color(1.00f, 0.80f, 0.25f);
        public static readonly Color BinBlack = new Color(0.16f, 0.18f, 0.22f);
        public static readonly Color Glass = new Color(0.62f, 0.74f, 0.86f);

        // ------------------------------------------------------------------ helpers

        public static float YawFor(Vector3 face) => Quaternion.LookRotation(-face).eulerAngles.y;

        public static Transform Root(Transform parent, string name, Vector3 pos, Vector3 face)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = new Vector3(0, YawFor(face), 0);
            return t;
        }

        /// <summary>Emissive material shared per colour*intensity (small lights, LEDs, screens).</summary>
        public static Material GlowMat(Color c, float intensity)
        {
            var key = new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
            if (glowCache.TryGetValue(key, out var m) && m) return m;
            m = Mats.Glow(c, intensity);
            glowCache[key] = m;
            return m;
        }

        /// <summary>Glossy (glass, mirror, screen-off) material.</summary>
        public static Material Shiny(Color c)
        {
            if (shinyCache.TryGetValue(c, out var m) && m) return m;
            m = new Material(Mats.Lit);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.92f);
            m.SetFloat("_Metallic", 0f);
            shinyCache[c] = m;
            return m;
        }

        static GameObject B(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, float smooth = 0.3f)
            => Build.Box(p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, default, smooth);

        static GameObject BR(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, Vector3 euler)
            => Build.Box(p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, euler);

        public static GameObject Led(Transform p, Vector3 pos, Vector3 size, Color c, float intensity)
        {
            var go = Build.Prim(PrimitiveType.Cube, p, pos, size, GlowMat(c, intensity));
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Disc facing -Z (front). Centre z is the middle of its thickness.</summary>
        static GameObject Disc(Transform p, float x, float y, float z, float diameter, float thickness, Color c)
            => Build.Cyl(p, new Vector3(x, y, z), new Vector3(diameter, thickness / 2f, diameter), c, new Vector3(90, 0, 0));

        static GameObject Small(GameObject go)
        {
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ textures

        /// <summary>Neutral speckled sheet vinyl (tint it with _BaseColor). One texture = 2 m with a faint weld seam.</summary>
        public static Texture2D VinylTexture()
        {
            if (vinyl) return vinyl;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "Vinyl" };
            var px = new Color[n * n];
            var rnd = new System.Random(19);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0.9f + (float)rnd.NextDouble() * 0.025f;
                // soft cloudy variation
                v += (Mathf.PerlinNoise(x * 0.05f, y * 0.05f) - 0.5f) * 0.05f;
                double r = rnd.NextDouble();
                if (r < 0.035) v = 1.0f;          // light fleck
                else if (r < 0.06) v = 0.76f;     // dark fleck
                if (x == 0 || y == 0) v *= 0.86f; // weld seam
                px[y * n + x] = new Color(v, v, v * 1.01f, 1f);
            }
            t.SetPixels(px);
            t.Apply(true);
            vinyl = t;
            return t;
        }

        /// <summary>One suspended-ceiling tile with its grid edge. Tile it to the tile count.</summary>
        public static Texture2D CeilingTileTexture()
        {
            if (ceiling) return ceiling;
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2, name = "CeilingTile" };
            var px = new Color[n * n];
            var rnd = new System.Random(5);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0.95f + (float)rnd.NextDouble() * 0.03f;
                if (rnd.NextDouble() < 0.05) v -= 0.07f;           // fissured mineral fibre
                int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                if (e == 0) v = 0.62f;                               // grid T-bar
                else if (e == 1) v = 0.78f;
                else if (e == 2) v *= 0.93f;                         // tile bevel shadow
                px[y * n + x] = new Color(v, v, v, 1f);
            }
            t.SetPixels(px);
            t.Apply(true);
            ceiling = t;
            return t;
        }

        // ------------------------------------------------------------------ wall props

        /// <summary>Wall clock; the hands follow the shift clock. <paramref name="pos"/> is the centre on the wall.</summary>
        public static Transform Clock(Transform parent, Vector3 pos, Vector3 face, float r = 0.15f)
        {
            var t = Root(parent, "Wall clock", pos, face);
            Disc(t, 0, 0, -0.02f, 2 * r + 0.035f, 0.04f, Palette.MetalDark);
            Disc(t, 0, 0, -0.045f, 2 * r, 0.012f, Palette.Linen);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad, rr = r * 0.8f;
                Small(BR(t, Mathf.Sin(a) * rr, Mathf.Cos(a) * rr, -0.053f, 0.012f, i % 3 == 0 ? 0.045f : 0.022f, 0.004f, Palette.Panel, new Vector3(0, 0, -i * 30f)));
            }
            var hour = new GameObject("Hour").transform;
            hour.SetParent(t, false);
            hour.localPosition = new Vector3(0, 0, -0.056f);
            Small(B(hour, 0, r * 0.26f, 0, 0.02f, r * 0.55f, 0.004f, Palette.Panel));
            var minute = new GameObject("Minute").transform;
            minute.SetParent(t, false);
            minute.localPosition = new Vector3(0, 0, -0.06f);
            Small(B(minute, 0, r * 0.36f, 0, 0.013f, r * 0.78f, 0.004f, Palette.Panel));
            Small(Disc(t, 0, 0, -0.063f, 0.025f, 0.006f, Palette.Critical));
            var wc = t.gameObject.AddComponent<WallClock>();
            wc.hour = hour;
            wc.minute = minute;
            wc.Apply(0f);
            return t;
        }

        /// <summary>Alcohol hand-rub dispenser. pos = centre on the wall.</summary>
        public static Transform HandGel(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Hand gel", pos, face);
            B(t, 0, 0, -0.045f, 0.11f, 0.22f, 0.09f, Plastic);
            B(t, 0, 0.03f, -0.091f, 0.07f, 0.09f, 0.004f, Palette.Cyan * 0.8f);
            B(t, 0, -0.1f, -0.06f, 0.06f, 0.04f, 0.06f, Palette.MetalDark);
            Led(t, new Vector3(0, 0.085f, -0.092f), new Vector3(0.03f, 0.012f, 0.004f), Palette.Good, 1.6f);
            return t;
        }

        /// <summary>Three-box glove dispenser (S/M/L). pos = centre on the wall.</summary>
        public static Transform GloveDispenser(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Glove dispenser", pos, face);
            B(t, 0, 0, -0.01f, 0.44f, 0.2f, 0.02f, Steel, 0.5f);
            var cols = new[] { Palette.Calm, Palette.CurtainAlt, Palette.Blankets[0] };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.14f + i * 0.14f;
                B(t, x, 0, -0.07f, 0.125f, 0.15f, 0.1f, cols[i]);
                Small(B(t, x, 0.03f, -0.121f, 0.06f, 0.025f, 0.004f, Palette.Panel));
                Small(B(t, x, -0.045f, -0.121f, 0.1f, 0.02f, 0.004f, Palette.Linen));
            }
            return t;
        }

        /// <summary>Sharps bin (yellow body, orange lid). pos = bottom centre at the back.</summary>
        public static Transform SharpsBin(Transform parent, Vector3 pos, Vector3 face, float scale = 1f)
        {
            var t = Root(parent, "Sharps bin", pos, face);
            t.localScale = Vector3.one * scale;
            B(t, 0, 0.12f, -0.09f, 0.22f, 0.24f, 0.18f, Palette.Warn);
            B(t, 0, 0.255f, -0.09f, 0.235f, 0.04f, 0.195f, Palette.High);
            Small(B(t, 0, 0.278f, -0.1f, 0.12f, 0.008f, 0.04f, Palette.Panel));
            Small(B(t, 0, 0.12f, -0.181f, 0.14f, 0.06f, 0.004f, Palette.Linen));
            return t;
        }

        /// <summary>Pedal bin. pos = floor point at the wall.</summary>
        public static Transform PedalBin(Transform parent, Vector3 pos, Vector3 face, Color body, Color lid)
        {
            var t = Root(parent, "Bin", pos, face);
            B(t, 0, 0.26f, -0.17f, 0.32f, 0.52f, 0.3f, body);
            B(t, 0, 0.54f, -0.17f, 0.34f, 0.05f, 0.32f, lid);
            Small(B(t, 0, 0.03f, -0.34f, 0.12f, 0.025f, 0.07f, Palette.MetalDark));
            Small(B(t, 0, 0.36f, -0.321f, 0.16f, 0.1f, 0.004f, Palette.Linen * 0.9f));
            return t;
        }

        /// <summary>Clinical (yellow/orange) and general (black) bins side by side. pos = floor point at the wall, centre of the pair.</summary>
        public static void BinPair(Transform parent, Vector3 pos, Vector3 face)
        {
            var right = Vector3.Cross(Vector3.up, face).normalized; // to the right when looking at the front
            PedalBin(parent, pos - right * 0.2f, face, Palette.Warn, Palette.High);
            PedalBin(parent, pos + right * 0.2f, face, BinBlack, BinBlack * 0.8f);
        }

        /// <summary>PPE station: apron roll, glove boxes, hand rub. pos = centre on the wall.</summary>
        public static Transform PpeStation(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "PPE station", pos, face);
            B(t, 0, 0, -0.01f, 0.5f, 0.8f, 0.02f, Plastic, 0.4f);
            B(t, 0, 0.37f, -0.022f, 0.5f, 0.06f, 0.01f, Palette.Good);
            // apron roll with a hanging apron
            Build.Cyl(t, new Vector3(0, 0.22f, -0.08f), new Vector3(0.11f, 0.2f, 0.11f), Palette.Linen, new Vector3(0, 0, 90));
            B(t, 0.04f, 0.08f, -0.14f, 0.3f, 0.22f, 0.006f, Color.Lerp(Palette.Linen, Palette.Warn, 0.25f));
            // gloves
            var cols = new[] { Palette.Calm, Palette.CurtainAlt, Palette.Blankets[0] };
            for (int i = 0; i < 3; i++)
            {
                B(t, -0.15f + i * 0.15f, -0.18f, -0.065f, 0.13f, 0.14f, 0.09f, cols[i]);
                Small(B(t, -0.15f + i * 0.15f, -0.15f, -0.111f, 0.06f, 0.02f, 0.004f, Palette.Panel));
            }
            HandGel(t, new Vector3(0.34f, -0.05f, 0f), Vector3.back);
            return t;
        }

        /// <summary>Fire extinguisher on a wall bracket with its ID sign. pos = floor point at the wall.</summary>
        public static Transform FireExtinguisher(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Fire extinguisher", pos, face);
            B(t, 0, 0.95f, -0.01f, 0.12f, 0.35f, 0.02f, Palette.MetalDark);
            Build.Cyl(t, new Vector3(0, 0.86f, -0.1f), new Vector3(0.15f, 0.26f, 0.15f), Palette.Critical);
            Build.Ball(t, new Vector3(0, 1.12f, -0.1f), new Vector3(0.15f, 0.08f, 0.15f), Palette.Critical);
            B(t, 0, 1.2f, -0.1f, 0.05f, 0.08f, 0.05f, Palette.MetalDark);
            B(t, 0.05f, 1.22f, -0.11f, 0.1f, 0.02f, 0.03f, Palette.Shadow);
            B(t, -0.065f, 0.95f, -0.12f, 0.02f, 0.4f, 0.02f, Palette.Shadow); // hose
            Small(B(t, 0, 0.88f, -0.176f, 0.1f, 0.12f, 0.004f, Palette.Linen));
            // red sign with a white panel above
            B(t, 0, 1.55f, -0.008f, 0.2f, 0.26f, 0.016f, Palette.Critical);
            Small(B(t, 0, 1.53f, -0.018f, 0.12f, 0.1f, 0.004f, Palette.Linen));
            return t;
        }

        /// <summary>Cork notice board with pinned papers. pos = centre on the wall.</summary>
        public static Transform NoticeBoard(Transform parent, Vector3 pos, Vector3 face, float w, float h, Color frame, int seed)
        {
            var t = Root(parent, "Notice board", pos, face);
            B(t, 0, 0, -0.015f, w, h, 0.03f, frame, 0.4f);
            B(t, 0, 0, -0.02f, w - 0.06f, h - 0.06f, 0.03f, Color.Lerp(Palette.Wood, Palette.Shadow, 0.15f), 0.1f);
            var rnd = new System.Random(seed);
            var paper = new[] { Palette.Linen, Palette.Linen, Color.Lerp(Palette.Linen, Palette.Warn, 0.45f), Color.Lerp(Palette.Linen, Palette.Calm, 0.4f), Color.Lerp(Palette.Linen, Palette.Good, 0.35f), Color.Lerp(Palette.Linen, Palette.Critical, 0.35f) };
            int count = Mathf.Clamp(Mathf.RoundToInt(w * h * 14f), 3, 12);
            for (int i = 0; i < count; i++)
            {
                float pw = 0.12f + (float)rnd.NextDouble() * 0.1f, ph = 0.14f + (float)rnd.NextDouble() * 0.12f;
                float x = ((float)rnd.NextDouble() - 0.5f) * (w - 0.12f - pw);
                float y = ((float)rnd.NextDouble() - 0.5f) * (h - 0.12f - ph);
                var c = paper[rnd.Next(paper.Length)];
                Small(BR(t, x, y, -0.037f - i * 0.0008f, pw, ph, 0.003f, c, new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 8f)));
                Small(B(t, x, y + ph / 2 - 0.02f, -0.043f - i * 0.0008f, 0.018f, 0.018f, 0.006f, Palette.Blankets[rnd.Next(7)]));
            }
            return t;
        }

        /// <summary>Swing-arm TV. pos = wall plate centre, the screen ends up <paramref name="reach"/> in front of the wall facing <paramref name="screenFace"/>.</summary>
        public static Transform TvArm(Transform parent, Vector3 pos, Vector3 wallFace, Vector3 screenFace, float reach = 0.5f)
        {
            var t = Root(parent, "TV arm", pos, wallFace);
            B(t, 0, 0, -0.015f, 0.12f, 0.2f, 0.03f, Palette.MetalDark);
            B(t, 0, 0, -reach * 0.5f, 0.05f, 0.05f, reach, Steel, 0.5f);
            Build.Cyl(t, new Vector3(0, 0, -reach), new Vector3(0.07f, 0.06f, 0.07f), Palette.MetalDark);
            var s = Root(parent, "TV", pos + wallFace.normalized * (reach + 0.03f), screenFace);
            B(s, 0, 0, 0, 0.6f, 0.38f, 0.04f, Palette.Shadow, 0.4f);
            Build.Prim(PrimitiveType.Cube, s, new Vector3(0, 0.01f, -0.021f), new Vector3(0.55f, 0.31f, 0.004f), Shiny(Color.Lerp(Palette.Panel, Palette.NightHorizon, 0.35f)));
            Led(s, new Vector3(0.24f, -0.165f, -0.022f), new Vector3(0.012f, 0.008f, 0.004f), Palette.Critical, 2f);
            return t;
        }

        /// <summary>Wash-hand basin with elbow tap, splashback, soap and towel dispensers, optional mirror. pos = floor point at the wall.</summary>
        public static Transform Sink(Transform parent, Vector3 pos, Vector3 face, bool mirror)
        {
            var t = Root(parent, "Sink", pos, face);
            B(t, 0, 1.08f, -0.006f, 0.62f, 0.4f, 0.012f, Color.Lerp(Palette.Linen, Palette.Calm, 0.12f), 0.6f); // splashback
            B(t, 0, 0.82f, -0.2f, 0.5f, 0.14f, 0.4f, Palette.Linen, 0.7f);
            Small(B(t, 0, 0.885f, -0.21f, 0.38f, 0.02f, 0.27f, Color.Lerp(Palette.Trim, Palette.Shadow, 0.25f), 0.8f));
            B(t, 0, 0.38f, -0.07f, 0.2f, 0.76f, 0.12f, Palette.Linen); // boxed trap
            Build.Cyl(t, new Vector3(0, 0.99f, -0.05f), new Vector3(0.035f, 0.08f, 0.035f), Steel);
            B(t, 0, 1.08f, -0.11f, 0.03f, 0.03f, 0.15f, Steel, 0.7f);
            B(t, 0, 1.06f, -0.18f, 0.025f, 0.05f, 0.025f, Steel, 0.7f);
            B(t, 0.07f, 1.0f, -0.05f, 0.12f, 0.02f, 0.02f, Steel, 0.7f); // elbow lever
            // soap and towels
            B(t, -0.37f, 1.22f, -0.045f, 0.1f, 0.18f, 0.08f, Plastic);
            Small(B(t, -0.37f, 1.25f, -0.086f, 0.06f, 0.06f, 0.004f, Palette.Blankets[5]));
            B(t, 0.46f, 1.4f, -0.07f, 0.28f, 0.34f, 0.13f, Plastic);
            Small(B(t, 0.46f, 1.24f, -0.12f, 0.2f, 0.015f, 0.04f, Palette.Panel));
            Small(B(t, 0.46f, 1.215f, -0.13f, 0.17f, 0.04f, 0.004f, Palette.Linen));
            if (mirror)
            {
                B(t, 0, 1.58f, -0.01f, 0.48f, 0.6f, 0.02f, Steel, 0.6f);
                Build.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.58f, -0.021f), new Vector3(0.44f, 0.56f, 0.004f), Shiny(Color.Lerp(Palette.Calm, Palette.Linen, 0.35f) * 0.62f));
            }
            else
            {
                // clinical basin: hand-wash poster instead of a mirror
                B(t, 0, 1.6f, -0.006f, 0.3f, 0.4f, 0.006f, Palette.Linen);
                for (int i = 0; i < 6; i++)
                    Small(B(t, -0.07f + (i % 2) * 0.14f, 1.71f - (i / 2) * 0.11f, -0.011f, 0.1f, 0.08f, 0.004f, Color.Lerp(Palette.Calm, Palette.Linen, 0.35f)));
            }
            return t;
        }

        /// <summary>
        /// Bedhead service unit (vertical trunking). With gases: oxygen outlet + flowmeter and a suction regulator + canister.
        /// Without: power sockets, data, an aneroid BP gauge with a cuff basket. pos = wall point at floor level.
        /// </summary>
        public static Transform BedheadUnit(Transform parent, Vector3 pos, Vector3 face, bool gases)
        {
            var t = Root(parent, gases ? "Bedhead gases" : "Bedhead sockets", pos, face);
            B(t, 0, 1.55f, -0.03f, 0.26f, 0.96f, 0.06f, Color.Lerp(Palette.Linen, Palette.Trim, 0.35f), 0.45f);
            Small(B(t, 0, 2.03f, -0.035f, 0.27f, 0.02f, 0.065f, Palette.Metal));
            Small(B(t, 0, 1.07f, -0.035f, 0.27f, 0.02f, 0.065f, Palette.Metal));
            if (gases)
            {
                // oxygen: outlet, flowmeter, float
                B(t, 0, 1.86f, -0.066f, 0.12f, 0.12f, 0.012f, Palette.Linen);
                Small(Disc(t, 0, 1.86f, -0.075f, 0.075f, 0.01f, Oxygen));
                Small(B(t, 0, 1.79f, -0.09f, 0.025f, 0.06f, 0.035f, Steel));
                Build.Cyl(t, new Vector3(0, 1.66f, -0.1f), new Vector3(0.05f, 0.08f, 0.05f), Glass);
                Build.Cyl(t, new Vector3(0, 1.75f, -0.1f), new Vector3(0.055f, 0.015f, 0.055f), Oxygen);
                Small(Build.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.64f, -0.1f), Vector3.one * 0.022f, GlowMat(Oxygen, 1.4f)));
                Small(B(t, 0, 1.56f, -0.1f, 0.018f, 0.04f, 0.018f, Steel));
                // suction: outlet, regulator gauge, canister
                B(t, 0, 1.4f, -0.066f, 0.12f, 0.12f, 0.012f, Palette.Linen);
                Small(Disc(t, 0, 1.4f, -0.075f, 0.075f, 0.01f, Suction));
                Disc(t, 0, 1.28f, -0.09f, 0.09f, 0.04f, Palette.MetalDark);
                Small(Disc(t, 0, 1.28f, -0.112f, 0.07f, 0.005f, Palette.Linen));
                Small(BR(t, 0.01f, 1.29f, -0.116f, 0.004f, 0.03f, 0.003f, Palette.Critical, new Vector3(0, 0, -40)));
                Build.Cyl(t, new Vector3(0, 1.13f, -0.12f), new Vector3(0.12f, 0.08f, 0.12f), Color.Lerp(Glass, Palette.Linen, 0.3f));
                Build.Cyl(t, new Vector3(0, 1.215f, -0.12f), new Vector3(0.125f, 0.012f, 0.125f), Suction);
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    B(t, 0, 1.25f + i * 0.13f, -0.065f, 0.1f, 0.1f, 0.012f, Palette.Linen);
                    Small(B(t, -0.018f, 1.25f + i * 0.13f, -0.072f, 0.008f, 0.03f, 0.004f, Palette.Panel));
                    Small(B(t, 0.018f, 1.25f + i * 0.13f, -0.072f, 0.008f, 0.03f, 0.004f, Palette.Panel));
                }
                Led(t, new Vector3(0.08f, 1.32f, -0.064f), new Vector3(0.015f, 0.015f, 0.004f), Palette.Good, 1.4f);
                // aneroid sphyg + cuff basket
                Disc(t, 0, 1.8f, -0.08f, 0.15f, 0.04f, Palette.MetalDark);
                Small(Disc(t, 0, 1.8f, -0.102f, 0.125f, 0.005f, Palette.Linen));
                Small(BR(t, 0.015f, 1.81f, -0.106f, 0.004f, 0.05f, 0.003f, Palette.Panel, new Vector3(0, 0, -60)));
                B(t, 0, 1.6f, -0.1f, 0.2f, 0.1f, 0.12f, Steel, 0.5f);
                B(t, 0, 1.65f, -0.1f, 0.16f, 0.06f, 0.09f, Palette.Calm * 0.85f);
            }
            return t;
        }

        // ------------------------------------------------------------------ floor props

        /// <summary>Pleated curtain bunched on a ceiling rail. pos = floor point under the bunch centre, <paramref name="along"/> = rail direction.</summary>
        public static Transform CurtainBunch(Transform parent, Vector3 pos, Vector3 along, float len, Color cloth, float railY = 2.4f)
        {
            var t = new GameObject("Curtain").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = new Vector3(0, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg - 90f, 0);
            const int n = 5;
            float bottom = 0.42f, meshH = 0.36f, top = railY - meshH - 0.02f;
            for (int i = 0; i < n; i++)
            {
                float x = -len / 2 + (i + 0.5f) * len / n;
                var c = i % 2 == 0 ? cloth : cloth * 0.9f;
                Build.Box(t, new Vector3(x, (bottom + top) / 2, 0), new Vector3(len / n * 1.15f, top - bottom, 0.035f), c, new Vector3(0, i % 2 == 0 ? 32f : -32f, 0), 0.1f);
            }
            Build.Box(t, new Vector3(0, top + meshH / 2, 0), new Vector3(len, meshH, 0.03f), Color.Lerp(Palette.Linen, cloth, 0.2f), default, 0.05f);
            Small(Build.Box(t, new Vector3(0, top + 0.005f, 0), new Vector3(len + 0.02f, 0.025f, 0.05f), cloth * 0.8f));
            return t;
        }

        /// <summary>Linen trolley with stacked sheets and a cover. pos = floor centre at the back edge.</summary>
        public static Transform LinenTrolley(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Linen trolley", pos, face);
            const float w = 0.9f, d = 0.46f, h = 1.12f;
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { 0.02f, d - 0.02f })
            {
                Build.Cyl(t, new Vector3(sx * (w / 2 - 0.02f), h / 2 + 0.06f, -sz), new Vector3(0.03f, h / 2 - 0.03f, 0.03f), Steel);
                Small(Build.Ball(t, new Vector3(sx * (w / 2 - 0.04f), 0.04f, -sz), Vector3.one * 0.07f, Palette.Shadow));
            }
            for (int i = 0; i < 3; i++)
            {
                float y = 0.14f + i * 0.4f;
                B(t, 0, y, -d / 2, w, 0.025f, d, Steel, 0.5f);
                if (i < 2)
                    for (int k = 0; k < 3; k++)
                        B(t, -0.28f + k * 0.28f, y + 0.08f, -d / 2, 0.26f, 0.14f, d - 0.08f, k == 1 && i == 0 ? Palette.Blankets[2] : Palette.Linen, 0.05f);
            }
            B(t, 0, 0.7f, -d - 0.005f, w - 0.04f, 0.9f, 0.012f, Color.Lerp(Palette.Calm, Palette.Shadow, 0.35f), 0.05f); // front cover
            Small(B(t, 0, 0.98f, -d - 0.013f, 0.3f, 0.08f, 0.004f, Palette.Linen));
            return t;
        }

        /// <summary>Observation machine (vital signs monitor on a wheeled stand). pos = floor centre.</summary>
        public static Transform ObsMachine(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Obs machine", pos, face);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Build.Box(t, dir * 0.13f + Vector3.up * 0.07f, new Vector3(0.04f, 0.03f, 0.26f), Palette.MetalDark, new Vector3(0, a, 0));
                Small(Build.Ball(t, dir * 0.25f + Vector3.up * 0.035f, Vector3.one * 0.06f, Palette.Shadow));
            }
            Build.Cyl(t, new Vector3(0, 0.62f, 0), new Vector3(0.04f, 0.55f, 0.04f), Steel);
            B(t, 0, 0.7f, -0.02f, 0.26f, 0.1f, 0.2f, Palette.MetalDark, 0.3f); // basket
            B(t, 0, 0.76f, -0.02f, 0.2f, 0.05f, 0.14f, Palette.Calm * 0.85f); // cuff
            B(t, 0, 1.25f, 0, 0.32f, 0.26f, 0.14f, Palette.Linen, 0.5f);
            B(t, 0, 1.25f, -0.071f, 0.27f, 0.2f, 0.004f, Palette.Panel, 0.8f);
            Led(t, new Vector3(-0.03f, 1.28f, -0.074f), new Vector3(0.17f, 0.11f, 0.004f), Palette.Screen, 1.1f);
            Led(t, new Vector3(0.09f, 1.29f, -0.075f), new Vector3(0.05f, 0.03f, 0.004f), Palette.Good, 1.4f);
            Led(t, new Vector3(0.09f, 1.23f, -0.075f), new Vector3(0.05f, 0.03f, 0.004f), Palette.Warn, 1.2f);
            B(t, 0.19f, 1.2f, 0, 0.05f, 0.14f, 0.05f, Palette.Linen); // thermometer
            B(t, -0.2f, 1.18f, 0, 0.04f, 0.04f, 0.04f, Palette.Blankets[0]); // SpO2 probe
            Build.Cyl(t, new Vector3(-0.1f, 0.95f, 0.06f), new Vector3(0.012f, 0.22f, 0.012f), Palette.Shadow); // cable
            return t;
        }

        /// <summary>Medication trolley (locked). pos = floor centre.</summary>
        public static Transform MedTrolley(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Medicine trolley", pos, face);
            var body = Color.Lerp(Palette.Calm, Palette.ScrubCharge, 0.45f);
            B(t, 0, 0.56f, 0, 0.55f, 0.9f, 0.45f, body, 0.35f);
            B(t, 0, 1.03f, 0, 0.6f, 0.04f, 0.5f, Palette.Linen, 0.5f);
            for (int i = 0; i < 4; i++) Small(B(t, 0, 0.3f + i * 0.2f, -0.226f, 0.48f, 0.012f, 0.004f, Palette.Shadow));
            for (int i = 0; i < 4; i++) Small(B(t, 0, 0.38f + i * 0.2f, -0.23f, 0.12f, 0.02f, 0.02f, Palette.Linen));
            Small(Disc(t, 0.2f, 0.92f, -0.23f, 0.04f, 0.01f, Steel));
            B(t, 0, 0.95f, 0.27f, 0.45f, 0.03f, 0.03f, Steel, 0.6f); // push bar
            foreach (var sx in new[] { -0.22f, 0.22f })
            foreach (var sz in new[] { -0.17f, 0.17f })
                Small(Build.Ball(t, new Vector3(sx, 0.05f, sz), Vector3.one * 0.09f, Palette.Shadow));
            return t;
        }

        public static Transform Plant(Transform parent, Vector3 pos, float size = 1f)
        {
            var t = new GameObject("Plant").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * size;
            Build.Cyl(t, new Vector3(0, 0.2f, 0), new Vector3(0.34f, 0.2f, 0.34f), Palette.Trim);
            Build.Ball(t, new Vector3(0, 0.62f, 0), new Vector3(0.5f, 0.6f, 0.5f), Palette.Plant);
            Build.Ball(t, new Vector3(0.1f, 0.9f, -0.05f), new Vector3(0.32f, 0.4f, 0.32f), Palette.PlantDark);
            return t;
        }

        /// <summary>Low bookshelf with books. pos = floor point at the wall.</summary>
        public static Transform Bookshelf(Transform parent, Vector3 pos, Vector3 face, float w = 0.85f)
        {
            var t = Root(parent, "Bookshelf", pos, face);
            B(t, 0, 0.6f, -0.15f, w, 1.2f, 0.3f, Palette.Wood * 0.85f, 0.35f);
            var rnd = new System.Random(41);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.1f + s * 0.38f;
                Small(B(t, 0, y + 0.15f, -0.301f, w - 0.06f, 0.3f, 0.004f, Palette.Shadow * 1.4f));
                float x = -w / 2 + 0.06f;
                while (x < w / 2 - 0.1f)
                {
                    float bw = 0.035f + (float)rnd.NextDouble() * 0.03f, bh = 0.18f + (float)rnd.NextDouble() * 0.08f;
                    Small(B(t, x + bw / 2, y + bh / 2 + 0.02f, -0.29f, bw, bh, 0.02f, Palette.Blankets[rnd.Next(7)]));
                    x += bw + 0.006f;
                }
            }
            return t;
        }

        /// <summary>Water cooler with a bottle. pos = floor point at the wall.</summary>
        public static Transform WaterCooler(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Water cooler", pos, face);
            B(t, 0, 0.5f, -0.17f, 0.3f, 1.0f, 0.3f, Plastic, 0.5f);
            Build.Cyl(t, new Vector3(0, 1.2f, -0.17f), new Vector3(0.26f, 0.2f, 0.26f), Color.Lerp(Palette.Calm, Palette.Cyan, 0.4f));
            Small(B(t, 0, 0.78f, -0.33f, 0.2f, 0.08f, 0.03f, Palette.Panel));
            Small(B(t, -0.05f, 0.85f, -0.335f, 0.03f, 0.04f, 0.03f, Palette.Calm));
            Small(B(t, 0.05f, 0.85f, -0.335f, 0.03f, 0.04f, 0.03f, Palette.Critical));
            Build.Cyl(t, new Vector3(0.2f, 0.9f, -0.1f), new Vector3(0.07f, 0.12f, 0.07f), Palette.Linen); // cup tube
            return t;
        }

        public static Transform Microwave(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Microwave", pos, face);
            B(t, 0, 0.14f, -0.17f, 0.46f, 0.28f, 0.34f, Plastic, 0.5f);
            Build.Prim(PrimitiveType.Cube, t, new Vector3(-0.05f, 0.14f, -0.342f), new Vector3(0.3f, 0.2f, 0.004f), Shiny(Palette.Panel));
            Led(t, new Vector3(0.16f, 0.21f, -0.343f), new Vector3(0.07f, 0.025f, 0.004f), Palette.Good, 1.6f);
            return t;
        }

        /// <summary>Hopper-style macerator. pos = floor centre.</summary>
        public static Transform Macerator(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Macerator", pos, face);
            B(t, 0, 0.45f, 0, 0.62f, 0.9f, 0.62f, Plastic, 0.55f);
            BR(t, 0, 0.93f, 0.03f, 0.6f, 0.05f, 0.56f, Steel, new Vector3(-8, 0, 0));
            Small(B(t, 0, 0.5f, -0.312f, 0.5f, 0.004f, 0.004f, Palette.Trim)); // door seam
            B(t, 0, 0.8f, -0.315f, 0.5f, 0.12f, 0.01f, Palette.Panel, 0.6f);
            Led(t, new Vector3(-0.15f, 0.8f, -0.321f), new Vector3(0.05f, 0.03f, 0.004f), Palette.Good, 1.8f);
            Led(t, new Vector3(0f, 0.8f, -0.321f), new Vector3(0.05f, 0.03f, 0.004f), Palette.Calm, 1.2f);
            Led(t, new Vector3(0.15f, 0.8f, -0.321f), new Vector3(0.05f, 0.03f, 0.004f), Palette.Warn, 0.6f);
            Small(B(t, 0.2f, 0.42f, -0.32f, 0.04f, 0.12f, 0.03f, Steel));
            return t;
        }

        /// <summary>Bedpan washer-disinfector. pos = floor centre.</summary>
        public static Transform BedpanWasher(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Bedpan washer", pos, face);
            B(t, 0, 0.6f, 0, 0.66f, 1.2f, 0.6f, Steel, 0.55f);
            Disc(t, 0, 0.62f, -0.3f, 0.42f, 0.03f, Palette.MetalDark);
            Build.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.62f, -0.318f), new Vector3(0.34f, 0.004f, 0.34f), Shiny(Color.Lerp(Palette.Panel, Palette.Calm, 0.25f)), new Vector3(90, 0, 0));
            B(t, 0.26f, 0.62f, -0.33f, 0.04f, 0.2f, 0.04f, Palette.Linen);
            B(t, 0, 1.08f, -0.302f, 0.5f, 0.14f, 0.01f, Palette.Panel, 0.6f);
            Led(t, new Vector3(-0.1f, 1.08f, -0.309f), new Vector3(0.18f, 0.06f, 0.004f), Palette.Screen, 1.2f);
            Led(t, new Vector3(0.15f, 1.08f, -0.309f), new Vector3(0.04f, 0.04f, 0.004f), Palette.Good, 1.6f);
            return t;
        }

        /// <summary>Laundry bag holder with red (infected) and white (used) bags. pos = floor centre.</summary>
        public static Transform LaundryBags(Transform parent, Vector3 pos, Vector3 face)
        {
            var t = Root(parent, "Laundry bags", pos, face);
            foreach (var sx in new[] { -0.3f, 0f, 0.3f })
                Build.Cyl(t, new Vector3(sx, 0.45f, 0), new Vector3(0.03f, 0.45f, 0.03f), Steel);
            B(t, 0, 0.9f, 0, 0.66f, 0.03f, 0.03f, Steel, 0.6f);
            Build.Pill(t, new Vector3(-0.15f, 0.5f, -0.05f), new Vector3(0.28f, 0.38f, 0.28f), Palette.Linen);
            Build.Pill(t, new Vector3(0.15f, 0.48f, -0.05f), new Vector3(0.28f, 0.36f, 0.28f), Palette.Critical * 0.9f);
            return t;
        }
    }

    /// <summary>Clock hands that follow the shift clock (ShiftSim minute 0 = 23:00).</summary>
    public class WallClock : MonoBehaviour
    {
        public Transform hour, minute;
        float lastMinute = -1f;

        public void Apply(float simMinute)
        {
            float total = simMinute + ShiftSim.StartHour * 60f;
            float m = total % 60f;
            float h = (total / 60f) % 12f;
            if (hour) hour.localRotation = Quaternion.Euler(0, 0, -h * 30f);
            if (minute) minute.localRotation = Quaternion.Euler(0, 0, -m * 6f);
        }

        void Update()
        {
            var g = GameBootstrap.Instance;
            if (g == null || g.Sim == null) return;
            float now = g.Sim.minute;
            if (Mathf.Abs(now - lastMinute) < 0.05f) return;
            lastMinute = now;
            Apply(now);
        }
    }
}
