using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NurseShift
{
    /// <summary>
    /// Rigged Quaternius (CC0) people for patients and staff. The base bodies come in underwear, so clothing
    /// (scrubs, hospital gowns, non-slip socks) is painted into a copy of the skin texture per body part, using the skin weights.
    /// </summary>
    public static class CharacterFactory
    {
        public enum Outfit { Scrubs, Gown }

        static bool tried, ok;
        static GameObject female, male;
        static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        public static bool Available { get { Load(); return ok; } }

        static void Load()
        {
            if (tried) return;
            tried = true;
            female = Resources.Load<GameObject>("Characters/Superhero_Female_FullBody");
            male = Resources.Load<GameObject>("Characters/Superhero_Male_FullBody");
            foreach (var c in Resources.LoadAll<AnimationClip>("Characters/UAL1_Standard"))
                if (!c.name.StartsWith("__preview__")) clips[c.name] = c;
            ok = female != null && male != null && clips.ContainsKey("Idle_Loop");
            if (!ok) Debug.Log("[NurseShift] Character models not found, using simple bodies.");
        }

        public static AnimationClip Clip(string name) { Load(); return clips.TryGetValue(name, out var c) ? c : null; }

        // ------------------------------------------------------------------ build

        public static GameObject Create(Transform parent, bool isFemale, Color skin, Outfit outfit, Color cloth, string hair, Color hairColor, float height)
        {
            Load();
            if (!ok) return null;
            var go = Object.Instantiate(isFemale ? female : male, parent, false);
            go.name = "Character";
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = parent.gameObject.layer;
            var anim = go.GetComponent<Animator>();
            if (anim) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.runtimeAnimatorController = null; }

            bool dark = skin.r * 0.3f + skin.g * 0.59f + skin.b * 0.11f < 0.45f;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>()) bones[t.name] = t;

            float h = 1.8f;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                string n = smr.name.ToLower();
                if (n.Contains("eye") && !n.Contains("brow")) smr.sharedMaterial = TexMat("Characters/T_Eye_Brown", Color.white, 0.8f);
                else if (n.Contains("brow")) smr.sharedMaterial = HairMat(hairColor);
                else
                {
                    smr.sharedMaterial = BodyMat(smr, isFemale, dark, outfit, cloth);
                    h = smr.sharedMesh.bounds.size.y * smr.transform.lossyScale.y / Mathf.Max(0.0001f, go.transform.lossyScale.y);
                }
            }
            if (!string.IsNullOrEmpty(hair)) AddHair(go, bones, hair, hairColor);
            // the free bodies are "superhero" proportions: slim them a little and set the height
            float s = h > 0.1f ? height / h : 1f;
            go.transform.localScale = new Vector3(s * 0.9f, s, s * 0.9f);
            return go;
        }

        static void AddHair(GameObject body, Dictionary<string, Transform> bones, string hair, Color color)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + hair);
            if (!prefab) return;
            var h = Object.Instantiate(prefab, body.transform, false);
            h.name = hair;
            foreach (var smr in h.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var nb = new Transform[smr.bones.Length];
                for (int i = 0; i < nb.Length; i++)
                    nb[i] = smr.bones[i] != null && bones.TryGetValue(smr.bones[i].name, out var b) ? b : smr.bones[i];
                smr.bones = nb;
                if (smr.rootBone && bones.TryGetValue(smr.rootBone.name, out var rb)) smr.rootBone = rb;
                smr.updateWhenOffscreen = true;
                smr.sharedMaterial = HairMat(color);
            }
            foreach (var mr in h.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterial = HairMat(color);
            // hide the hair file's own skeleton
            foreach (var a in h.GetComponentsInChildren<Animator>()) Object.Destroy(a);
        }

        static Material TexMat(string tex, Color tint, float smooth)
        {
            string key = tex + tint;
            if (matCache.TryGetValue(key, out var m)) return m;
            m = new Material(Mats.Lit);
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>(tex));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            matCache[key] = m;
            return m;
        }

        static Material HairMat(Color c)
        {
            string key = "hair" + c;
            if (matCache.TryGetValue(key, out var m)) return m;
            m = new Material(Mats.Lit);
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Characters/T_Hair_1_BaseColor"));
            m.SetColor("_BaseColor", c * 1.6f);
            m.SetFloat("_Smoothness", 0.35f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            matCache[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ clothing painted into the skin texture

        static Material BodyMat(SkinnedMeshRenderer smr, bool isFemale, bool dark, Outfit outfit, Color cloth)
        {
            string key = $"{isFemale}{dark}{outfit}{cloth}";
            if (matCache.TryGetValue(key, out var cached)) return cached;
            string g = isFemale ? "Female" : "Male";
            string baseName = isFemale ? $"T_Superhero_Female_{(dark ? "Dark" : "Light")}_BaseColor" : (dark ? "T_Superhero_Male_Dark" : "T_Superhero_Male_Ligh");
            var src = Resources.Load<Texture2D>("Characters/" + baseName);
            var normal = Resources.Load<Texture2D>($"Characters/T_Superhero_{g}_Normal");
            Texture2D tex = src;
            try { tex = Paint(smr, src, outfit, cloth); }
            catch (System.Exception e) { Debug.LogWarning("[NurseShift] Could not paint clothing: " + e.Message); }
            var m = new Material(Mats.Lit);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.22f);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 0.6f);
                m.EnableKeyword("_NORMALMAP");
            }
            matCache[key] = m;
            return m;
        }

        enum Part { Skin, Top, Bottom, Shoe }

        static Part PartOf(string bone, Outfit o)
        {
            bone = bone.ToLower();
            bool top = bone.StartsWith("spine") || bone.StartsWith("clavicle") || bone.StartsWith("upperarm");
            bool pelvis = bone.StartsWith("pelvis") || bone == "root";
            bool thigh = bone.StartsWith("thigh");
            bool calf = bone.StartsWith("calf");
            bool foot = bone.StartsWith("foot") || bone.StartsWith("ball");
            if (o == Outfit.Scrubs)
            {
                if (top) return Part.Top;
                if (pelvis || thigh || calf) return Part.Bottom;
                if (foot) return Part.Shoe;
                return Part.Skin;
            }
            if (top || pelvis || thigh) return Part.Top;
            if (foot) return Part.Shoe;
            return Part.Skin;
        }

        static Texture2D Paint(SkinnedMeshRenderer smr, Texture2D src, Outfit o, Color cloth)
        {
            var mesh = smr.sharedMesh;
            var px = src.GetPixels32();
            int W = src.width, H = src.height;
            var uv = mesh.uv;
            var bw = mesh.boneWeights;
            var tris = mesh.triangles;
            var names = new string[smr.bones.Length];
            for (int i = 0; i < names.Length; i++) names[i] = smr.bones[i] ? smr.bones[i].name : "";
            var vpart = new Part[uv.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                int b = bw.Length > i ? bw[i].boneIndex0 : 0;
                vpart[i] = PartOf(b < names.Length ? names[b] : "", o);
            }
            Color top = cloth, bottom = o == Outfit.Scrubs ? Color.Lerp(cloth, Color.black, 0.18f) : cloth;
            Color shoe = o == Outfit.Scrubs ? new Color(0.92f, 0.93f, 0.95f) : new Color(0.55f, 0.6f, 0.68f);
            var rng = new System.Random(7);
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                Part p = vpart[a] == vpart[b] || vpart[a] == vpart[c] ? vpart[a] : vpart[b];
                if (p == Part.Skin) continue;
                Color col = p == Part.Top ? top : p == Part.Bottom ? bottom : shoe;
                Vector2 A = new Vector2(uv[a].x * W, uv[a].y * H), B = new Vector2(uv[b].x * W, uv[b].y * H), C = new Vector2(uv[c].x * W, uv[c].y * H);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x))) - 2), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))) + 2);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y))) - 2), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))) + 2);
                float area = (B.x - A.x) * (C.y - A.y) - (C.x - A.x) * (B.y - A.y);
                if (Mathf.Abs(area) < 1e-6f) continue;
                float pad = 2.5f / Mathf.Sqrt(Mathf.Abs(area));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px_ = x + 0.5f, py_ = y + 0.5f;
                    float w0 = ((B.x - px_) * (C.y - py_) - (C.x - px_) * (B.y - py_)) / area;
                    float w1 = ((C.x - px_) * (A.y - py_) - (A.x - px_) * (C.y - py_)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -pad || w1 < -pad || w2 < -pad) continue;
                    int idx = y * W + x;
                    var orig = (Color)px[idx];
                    float lum = orig.r * 0.3f + orig.g * 0.59f + orig.b * 0.11f;
                    float shade = Mathf.Clamp(0.82f + lum * 0.35f, 0.85f, 1.08f) * (0.97f + ((x * 7 + y * 13) % 5) * 0.012f);
                    px[idx] = (Color32)(col * shade);
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }
    }

    /// <summary>Plays and cross-fades Quaternius animation clips with the Playables API (no controller asset needed).</summary>
    public class CharacterAnimator : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] slots = new AnimationClipPlayable[2];
        int active;
        float blend = 1f, fade = 0.25f;
        string current;
        public float speed = 1f;
        public Transform chest;

        public static CharacterAnimator Attach(GameObject character)
        {
            var anim = character.GetComponent<Animator>();
            if (!anim) return null;
            var ca = character.AddComponent<CharacterAnimator>();
            ca.graph = PlayableGraph.Create("NurseShift character");
            ca.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(ca.graph, "Animation", anim);
            ca.mixer = AnimationMixerPlayable.Create(ca.graph, 2);
            output.SetSourcePlayable(ca.mixer);
            ca.graph.Play();
            if (anim.isHuman) ca.chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
            return ca;
        }

        public void Play(string clip, float fadeTime = 0.25f, float startTime = 0f)
        {
            if (clip == current) return;
            var c = CharacterFactory.Clip(clip);
            if (c == null) return;
            current = clip;
            int next = 1 - active;
            if (slots[next].IsValid()) { mixer.DisconnectInput(next); slots[next].Destroy(); }
            slots[next] = AnimationClipPlayable.Create(graph, c);
            slots[next].SetTime(startTime);
            mixer.ConnectInput(next, slots[next], 0);
            active = next;
            fade = Mathf.Max(0.01f, fadeTime);
            blend = 0f;
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            blend = Mathf.Min(1f, blend + Time.deltaTime / fade);
            mixer.SetInputWeight(active, blend);
            mixer.SetInputWeight(1 - active, 1f - blend);
            if (slots[active].IsValid()) slots[active].SetSpeed(speed);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
