using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NurseShift.EditorTools
{
    /// <summary>
    /// Creates the NurseShift scene, its base materials and build settings automatically the
    /// first time the project compiles. Menu: NurseShift > Set Up Scene / Open Scene.
    /// </summary>
    [InitializeOnLoad]
    public static class NurseShiftSetup
    {
        const string Root = "Assets/NurseShift";
        const string ScenePath = Root + "/Scenes/NurseShift.unity";
        const string MatDir = Root + "/Materials";

        static NurseShiftSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            if (SessionState.GetBool("NurseShift.AutoSetup", false)) return;
            SessionState.SetBool("NurseShift.AutoSetup", true);
            SetUp();
        }

        [MenuItem("NurseShift/Open Scene", priority = 0)]
        public static void OpenScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { SetUp(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("NurseShift/Set Up Scene (rebuild)", priority = 1)]
        public static void SetUp()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Folder("Assets", "NurseShift");
            Folder(Root, "Scenes");
            Folder(Root, "Materials");

            var lit = Mat("NS_Lit", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.25f); });
            var litEm = Mat("NS_LitEmissive", "Universal Render Pipeline/Lit", m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            var unlit = Mat("NS_Unlit", "Universal Render Pipeline/Unlit", m => { });
            var unlitT = Mat("NS_UnlitAdditive", "Universal Render Pipeline/Unlit", MakeAdditive);
            var particle = Mat("NS_Particle", "Universal Render Pipeline/Particles/Unlit", MakeAdditive);

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/SourceFiles/Fonts/Inter-Variable SDF.asset");
            if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/SourceFiles/SoundFX/Music_Ethereal.ogg");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("NurseShift");
            var boot = go.AddComponent<GameBootstrap>();
            boot.litMaterial = lit;
            boot.litEmissiveMaterial = litEm;
            boot.unlitMaterial = unlit;
            boot.unlitTransparentMaterial = unlitT;
            boot.particleMaterial = particle;
            boot.font = font;
            boot.music = music;
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[NurseShift] Scene ready: " + ScenePath + ". Press Play to start the night shift.");
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        static Material Mat(string name, string shaderName, System.Action<Material> setup)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[NurseShift] Shader '{shaderName}' not found. Is URP the active render pipeline?");
                return null;
            }
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeAdditive(Material m)
        {
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 2f);     // additive
            m.SetFloat("_Cull", 0f);      // double sided
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
    }
}
