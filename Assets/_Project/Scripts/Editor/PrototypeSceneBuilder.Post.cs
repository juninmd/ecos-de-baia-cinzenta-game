using Ecos.Combat;
using Ecos.Fx;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ecos.Editor
{
    /// <summary>Pós-processamento URP: noir global e o "Foco" (câmera lenta) do Gabo.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void BuildPostProcessing(FocusAbility focus)
        {
            var noir = new GameObject("Pós · Noir").AddComponent<Volume>();
            noir.isGlobal = true;
            noir.priority = 0;
            noir.sharedProfile = NoirProfile();

            // Peso 0 na rua; o AtmosphereDirector abre conforme a câmera entra num lugar coberto.
            var inside = new GameObject("Pós · Interior").AddComponent<Volume>();
            inside.isGlobal = true;
            inside.priority = 5;
            inside.weight = 0f;
            inside.sharedProfile = InteriorProfile();

            var foco = new GameObject("Pós · Foco").AddComponent<Volume>();
            foco.isGlobal = true;
            foco.priority = 10;
            foco.weight = 0f;
            foco.sharedProfile = FocusProfile();
            foco.gameObject.AddComponent<FocusVolumeDriver>().Configure(foco, focus);
        }

        private static VolumeProfile NewProfile(string name)
        {
            string path = $"{Root}/Settings/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        private static VolumeProfile NoirProfile()
        {
            var p = NewProfile("Volume_Noir");
            var tone = AddOverride<Tonemapping>(p);
            tone.mode.Override(TonemappingMode.ACES);

            var color = AddOverride<ColorAdjustments>(p);
            color.postExposure.Override(0.85f);
            color.contrast.Override(24f);
            color.saturation.Override(-32f);
            color.colorFilter.Override(new Color(0.86f, 0.93f, 1f));

            // Grade cinematográfico: sombras frias, altas luzes quentes — o "noir" com contraste de cor.
            var grade = AddOverride<ShadowsMidtonesHighlights>(p);
            grade.shadows.Override(new Vector4(0.86f, 0.96f, 1.14f, 0f));
            grade.highlights.Override(new Vector4(1.10f, 1.02f, 0.90f, 0f));

            var motion = AddOverride<MotionBlur>(p);
            motion.intensity.Override(0.18f);

            var balance = AddOverride<WhiteBalance>(p);
            balance.temperature.Override(-8f);
            balance.tint.Override(6f);

            var bloom = AddOverride<Bloom>(p);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1f);
            bloom.scatter.Override(0.75f);

            var vignette = AddOverride<Vignette>(p);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.45f);

            var grain = AddOverride<FilmGrain>(p);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.4f);

            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        /// <summary>Dentro de casa o azul da chuva recua: lâmpada quente, preto fechado e cantos mais escuros.</summary>
        private static VolumeProfile InteriorProfile()
        {
            var p = NewProfile("Volume_Interior");
            var color = AddOverride<ColorAdjustments>(p);
            // AddOverride liga todos os campos: o que não for dito aqui volta ao padrão e apaga o noir.
            color.postExposure.Override(0.85f);
            color.contrast.Override(30f);
            color.saturation.Override(-24f);
            color.colorFilter.Override(new Color(1f, 0.95f, 0.87f));
            var balance = AddOverride<WhiteBalance>(p);
            balance.temperature.Override(6f);
            balance.tint.Override(6f);
            var vignette = AddOverride<Vignette>(p);
            vignette.intensity.Override(0.48f);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        private static VolumeProfile FocusProfile()
        {
            var p = NewProfile("Volume_Foco");
            var color = AddOverride<ColorAdjustments>(p);
            color.saturation.Override(-85f);
            color.contrast.Override(30f);
            color.colorFilter.Override(new Color(0.8f, 0.92f, 1f));
            var ca = AddOverride<ChromaticAberration>(p);
            ca.intensity.Override(0.6f);
            var lens = AddOverride<LensDistortion>(p);
            lens.intensity.Override(-0.25f);
            var vignette = AddOverride<Vignette>(p);
            vignette.intensity.Override(0.55f);
            vignette.color.Override(new Color(0.02f, 0.05f, 0.12f));
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }
    }
}
