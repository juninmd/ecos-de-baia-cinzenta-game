using Ecos.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Editor
{
    /// <summary>
    /// Efeitos do Capítulo 1: liga o <see cref="EffectsDirector"/> (impacto por material, sangue,
    /// cápsulas, cano, bala lenta, explosão, chuva reativa), relâmpagos, cenário que reage a tiro,
    /// vidros quebráveis, vapor de bueiro, poeira no facho, névoa e zonas de reverberação.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void BuildEffects(GameObject systems)
        {
            var alpha = ParticleMat("Fx particula alfa", false);
            var additive = ParticleMat("Fx particula aditiva", true);
            systems.AddComponent<EffectsDirector>().Configure(alpha, additive);

            var moon = GameObject.Find("Luz da Lua");
            systems.AddComponent<LightningStorm>().Configure(moon != null ? moon.GetComponent<Light>() : null);

        }

        /// <summary>O que reage a tiro e a acústica do Capítulo 1.</summary>
        private static void BuildCap01Effects()
        {
            var root = new GameObject("Efeitos do cenário").transform;

            // Cenário que reage a bala (os props desses pontos não têm collider próprio).
            var pawnNeon = GameObject.Find("Neon do penhor");
            ReactiveZone(root, "Caixa de força (faísca no tiro)", new Vector3(-9.95f, 1.6f, 21.9f), new Vector3(0.35f, 1f, 0.8f),
                ShotReactiveProp.Reaction.Sparks, SurfaceKind.Metal, pawnNeon != null ? pawnNeon.GetComponent<Light>() : null);
            ReactiveZone(root, "Canos (vazam vapor no tiro)", new Vector3(9.95f, 2f, 21.1f), new Vector3(0.4f, 2f, 0.8f),
                ShotReactiveProp.Reaction.Steam, SurfaceKind.Metal, null);
            ReactiveZone(root, "Ar-condicionado (vaza água no tiro)", new Vector3(9.8f, 2.4f, -1f), new Vector3(0.6f, 0.8f, 1f),
                ShotReactiveProp.Reaction.Water, SurfaceKind.Metal, null);

            // Vidros nas janelas dos contêineres-casa: quebram no primeiro tiro.
            var glass = GlassMat();
            GlassPane(root, new Vector3(-10.16f, 1.6f, 1.5f), new Vector3(0.04f, 1.1f, 1.5f), glass);
            GlassPane(root, new Vector3(10.16f, 1.6f, 10.6f), new Vector3(0.04f, 1.1f, 1.4f), glass);
            GlassPane(root, new Vector3(-10.16f, 1.6f, 18f), new Vector3(0.04f, 1.1f, 1.4f), glass);

            // Estalo do neon e do quadro elétrico, perto de quem faz o barulho.
            Audio(root, "Zumbido do neon", "Ambience/neon_crackle_loop.ogg", 0.6f, new Vector3(9f, 4f, 6f), true);
            Audio(root, "Estalo elétrico do galpão", "Ambience/electric_snap_loop.ogg", 0.5f, new Vector3(0f, 4f, 42f), true);

            // Reverberação: rua estreita (beco) e galpão de metal.
            Reverb(root, "Reverb da rua", new Vector3(0f, 2f, 8f), 10f, 22f, AudioReverbPreset.Alley);
            Reverb(root, "Reverb do galpão", new Vector3(0f, 3f, 38f), 7f, 13f, AudioReverbPreset.Hangar);
        }

        private static void ReactiveZone(Transform parent, string name, Vector3 center, Vector3 size,
            ShotReactiveProp.Reaction reaction, SurfaceKind surface, Light light)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            go.AddComponent<SurfaceTag>().Configure(surface);
            go.AddComponent<ShotReactiveProp>().Configure(reaction, light);
        }

        private static void GlassPane(Transform parent, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Vidro da janela";
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<SurfaceTag>().Configure(SurfaceKind.Glass);
            go.AddComponent<BreakableGlass>().Configure(1);
        }

        private static void Ambient(Transform parent, string name, Vector3 pos, AmbientVfx.Kind kind, Vector3 area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<AmbientVfx>().Configure(kind, area);
        }

        private static void Reverb(Transform parent, string name, Vector3 pos, float min, float max, AudioReverbPreset preset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var zone = go.AddComponent<AudioReverbZone>();
            zone.minDistance = min;
            zone.maxDistance = max;
            zone.reverbPreset = preset;
        }

        /// <summary>
        /// Material de partícula transparente salvo como asset: garante o shader e a variante
        /// (alfa ou aditiva) no build. Os efeitos clonam e põem a textura procedural.
        /// </summary>
        private static Material ParticleMat(string name, bool additive)
        {
            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            bool created = mat == null;
            if (created) mat = new Material(shader);
            else if (shader != null && mat.shader != shader) mat.shader = shader;
            mat.SetColor("_BaseColor", Color.white);
            FxAssets.MakeTransparent(mat, additive);
            if (created) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Vidro: Lit transparente, liso, levemente azulado (reflete o neon).</summary>
        private static Material GlassMat()
        {
            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/Vidro.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = mat == null;
            if (created) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.75f, 0.22f));
            mat.SetFloat("_Smoothness", 0.96f);
            mat.SetFloat("_Metallic", 0.1f);
            FxAssets.MakeTransparent(mat, false);
            if (created) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
