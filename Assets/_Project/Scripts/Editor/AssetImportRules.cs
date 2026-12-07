using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Regras automáticas de importação para os assets de terceiros (CC0).
    /// Assim a configuração fica no código, e não depende de cliques no Inspector:
    /// - Personagens (Art/Characters): rig Humanoid, clipes "_Loop" em loop.
    /// - Texturas: normal maps, máscaras lineares, tamanho máximo.
    /// - HDRI: cubemap.
    /// - Áudio: ambiente em streaming, SFX mono e descompactado ao carregar.
    /// </summary>
    public class AssetImportRules : AssetPostprocessor
    {
        private const string CharactersPath = "Assets/_Project/Art/Characters/";
        private const string ArtPath = "Assets/_Project/Art/";
        private const string GunsPath = "Assets/_Project/Art/Models/Quaternius_Guns/";
        private const string AudioPath = "Assets/_Project/Audio/";

        private bool IsNewImport => assetImporter.importSettingsMissing;

        // ---------- Modelos / animações ----------

        private void OnPreprocessModel()
        {
            if (assetPath.StartsWith(GunsPath) && IsNewImport)
            {
                // Armas low-poly da Quaternius: modelo estático, cores nos materiais (as skins leem essas cores).
                var gun = (ModelImporter)assetImporter;
                gun.animationType = ModelImporterAnimationType.None;
                gun.importAnimation = false;
                gun.importCameras = false;
                gun.importLights = false;
                gun.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                return;
            }
            if (!assetPath.StartsWith(CharactersPath) || !IsNewImport) return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(CharactersPath) || !IsNewImport) return;

            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                bool loop = clip.name.EndsWith("_Loop");
                // Clipes "_RM" usam root motion; os demais ficam presos ao lugar,
                // porque a locomoção é dirigida pelo CharacterController.
                bool rootMotion = clip.name.EndsWith("_RM");
                clip.loopTime = loop;
                clip.loopPose = loop;
                clip.lockRootRotation = !rootMotion;
                clip.lockRootHeightY = !rootMotion;
                clip.lockRootPositionXZ = !rootMotion;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }

        // ---------- Texturas ----------

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtPath) || !IsNewImport) return;

            var importer = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            if (assetPath.Contains("/HDRI/"))
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.sRGBTexture = false;
                importer.maxTextureSize = 2048;
                return;
            }

            importer.maxTextureSize = 1024;

            if (file.EndsWith("_NormalGL") || file.Contains("_nor_gl"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (file.EndsWith("_MetallicSmoothness") || file.Contains("_arm") ||
                     file.EndsWith("_Roughness") || file.EndsWith("_Opacity"))
            {
                importer.sRGBTexture = false;
            }

            if (file.EndsWith("_BaseColorAlpha") || file.EndsWith("_MetallicSmoothness"))
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = file.EndsWith("_BaseColorAlpha");
            }
        }

        // ---------- Áudio ----------

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioPath) || !IsNewImport) return;

            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;

            if (assetPath.Contains("/Ambience/") || assetPath.Contains("/Music/"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.quality = 0.5f;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.quality = 0.7f;
                importer.forceToMono = true;
            }
            importer.defaultSampleSettings = settings;
        }
    }
}
