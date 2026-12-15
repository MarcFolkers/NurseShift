using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NurseShift.EditorTools
{
    /// <summary>Import settings for the Quaternius CC0 characters: Humanoid rigs, readable meshes and textures, looping clips.</summary>
    public class CharacterImport : AssetPostprocessor
    {
        static bool Ours(string path) => path.Replace('\\', '/').Contains("NurseShift/Resources/Characters/");

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool body = file.Contains("FullBody") || file.StartsWith("UAL");
            if (body)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.Generic;
            }
            mi.importAnimation = file.StartsWith("UAL");
        }

        void OnPreprocessAnimation()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                bool loop = c.name.Contains("Loop") || c.name.Contains("Idle");
                c.loopTime = loop;
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!Ours(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            ti.isReadable = true;
            if (assetPath.Contains("Normal")) ti.textureType = TextureImporterType.NormalMap;
            ti.maxTextureSize = 2048;
        }
    }
}
