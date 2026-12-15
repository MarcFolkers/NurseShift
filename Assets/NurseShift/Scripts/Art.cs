using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>Material factory. Base materials are real assets (assigned by the editor setup) so URP shaders survive builds.</summary>
    public static class Mats
    {
        public static Material Lit, LitEmissive, Unlit, UnlitTransparent, Particle;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static void Init(Material lit, Material litEmissive, Material unlit, Material unlitTransparent, Material particle)
        {
            Lit = lit ? lit : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            LitEmissive = litEmissive ? litEmissive : Lit;
            Unlit = unlit ? unlit : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            UnlitTransparent = unlitTransparent ? unlitTransparent : Unlit;
            Particle = particle ? particle : UnlitTransparent;
            cache.Clear();
        }

        public static Material Get(Color c, float smooth = 0.25f)
        {
            if (cache.TryGetValue(c, out var m)) return m;
            m = new Material(Lit);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            cache[c] = m;
            return m;
        }

        public static Material Glow(Color c, float intensity)
        {
            var m = new Material(LitEmissive);
            m.SetColor("_BaseColor", c * 0.4f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static void SetGlow(Material m, Color c, float intensity)
        {
            m.SetColor("_BaseColor", c * 0.4f);
            m.SetColor("_EmissionColor", c * intensity);
        }

        public static Material Textured(Texture2D t, Vector2 tiling, float smooth = 0.4f)
        {
            var m = new Material(Lit);
            m.SetTexture("_BaseMap", t);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        public static Material UnlitTex(Texture2D t, Color tint)
        {
            var m = new Material(Unlit);
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", tint);
            return m;
        }

        public static Material Additive(Texture2D t, Color tint)
        {
            var m = new Material(UnlitTransparent);
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", tint);
            return m;
        }
    }

    /// <summary>Procedural textures so the project needs no imported art.</summary>
    public static class Tex
    {
        public static Texture2D FloorTiles()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color[n * n];
            var rnd = new System.Random(7);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool alt = ((x / 64) + (y / 64)) % 2 == 0;
                var c = alt ? Palette.Floor : Palette.FloorAlt;
                float grain = (float)rnd.NextDouble() * 0.035f;
                c = Color.Lerp(c, Palette.Trim, grain);
                int gx = x % 64, gy = y % 64;
                if (gx == 0 || gy == 0) c = Color.Lerp(c, Palette.Shadow, 0.35f);
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public static Texture2D NightSky()
        {
            const int w = 128, h = 160;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            var rnd = new System.Random(3);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)h;
                var c = Color.Lerp(Palette.NightHorizon, Palette.Night, Mathf.SmoothStep(0, 1, v));
                // city glow at the horizon
                if (v < 0.25f) c = Color.Lerp(c, Palette.LampWarm, (0.25f - v) * 0.6f);
                // distant buildings
                float bh = 0.12f + 0.1f * Mathf.PerlinNoise(Mathf.Floor(x / 10f) * 0.7f, 0.3f);
                if (v < bh)
                {
                    c = Color.Lerp(Palette.Shadow, Palette.Night, 0.3f);
                    if ((x % 5 == 2) && (y % 6 == 3) && rnd.NextDouble() < 0.35) c = Palette.LampWarm * 0.9f;
                }
                px[y * w + x] = c;
            }
            for (int i = 0; i < 70; i++)
            {
                int sx = rnd.Next(w), sy = rnd.Next(h / 3, h);
                px[sy * w + sx] = Color.Lerp(Palette.Moon, Color.white, 0.5f);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static Texture2D MoonDisc()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float disc = Mathf.Clamp01((0.55f - d) * 20f);
                float halo = Mathf.Clamp01(1f - d) * 0.35f;
                float a = Mathf.Max(disc, halo * halo);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Vertical fade used for fake volumetric light shafts.</summary>
        public static Texture2D Shaft()
        {
            const int w = 32, h = 64;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                float edge = Mathf.Sin(u * Mathf.PI);
                float a = edge * edge * Mathf.Pow(v, 1.5f);
                px[y * w + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Soft rounded-rectangle outline glow, used for selection rings on the floor.</summary>
        public static Texture2D RingGlow()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = RoundRectDist(x + 0.5f, y + 0.5f, n, n, 30f) ; // negative inside
                float ring = Mathf.Exp(-Mathf.Pow((d + 8f) / 5f, 2f));
                float fill = d < -8f ? 0.18f : 0f;
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(ring + fill));
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public static Texture2D SoftDot()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color(1, 1, 1, a * a);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public static float RoundRectDist(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w / 2f) - (w / 2f - r);
            float qy = Mathf.Abs(y - h / 2f) - (h / 2f - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }

    public static class Build
    {
        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material m, Vector3 euler = default, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 euler = default, float smooth = 0.25f)
            => Prim(PrimitiveType.Cube, parent, pos, size, Mats.Get(c, smooth), euler);

        public static GameObject Ball(Transform parent, Vector3 pos, Vector3 size, Color c, float smooth = 0.3f)
            => Prim(PrimitiveType.Sphere, parent, pos, size, Mats.Get(c, smooth));

        public static GameObject Pill(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 euler = default)
            => Prim(PrimitiveType.Capsule, parent, pos, size, Mats.Get(c), euler);

        public static GameObject Cyl(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 euler = default)
            => Prim(PrimitiveType.Cylinder, parent, pos, size, Mats.Get(c), euler);

        public static GameObject Quad(Transform parent, Vector3 pos, Vector2 size, Material m, Vector3 euler = default)
        {
            var q = Prim(PrimitiveType.Quad, parent, pos, new Vector3(size.x, size.y, 1f), m, euler);
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color c, float intensity, float range, bool shadows = false)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }
    }
}
