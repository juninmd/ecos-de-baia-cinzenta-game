using System.IO;
using Ecos.Atmosphere;
using Ecos.Fx;
using Ecos.Level;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Editor
{
    /// <summary>
    /// Clima de qualquer nível: céu, lua, chuva, respingos, som ambiente e reflexo, mais os ajudantes de
    /// luz e letreiro. O cenário em si vem da planta (PrototypeSceneBuilder.Blueprint.cs).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // ---------------------------------------------------------------- Clima

        /// <summary>
        /// Céu, névoa, lua, chuva e som. Os valores são só o primeiro quadro: em jogo quem manda é o
        /// <see cref="AtmosphereDirector"/>, que mistura as zonas da planta.
        /// </summary>
        private static void BuildAtmosphere(LevelBlueprint bp)
        {
            var mood = Moods.Get(bp.BaseMood);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = mood.Ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = mood.Fog;
            RenderSettings.fogDensity = mood.FogDensity;

            var moon = new GameObject("Luz da Lua").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.5f, 0.6f, 0.8f);
            moon.intensity = mood.Moon;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            var ground = GroundBounds(bp);
            BuildRain();
            BuildRainSplash(ground);
            BuildAmbientAudio();

            var probe = new GameObject("Reflexos (asfalto molhado)").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(ground.center.x, 2f, ground.center.z);
            probe.size = new Vector3(ground.size.x + 12f, 12f, ground.size.z + 4f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        }

        /// <summary>Retângulo que cobre todos os pisos da planta.</summary>
        private static Bounds GroundBounds(LevelBlueprint bp)
        {
            var bounds = new Bounds(bp.Spawn, Vector3.zero);
            foreach (var p in bp.Pieces)
                if (p.Kind == PieceKind.Floor)
                    bounds.Encapsulate(new Bounds(p.Position, new Vector3(p.Size.x, 0f, p.Size.z)));
            return bounds;
        }

        private static void Flicker(Light light)
        {
            if (light != null) light.gameObject.AddComponent<FlickerLight>();
        }

        private static Light PointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.transform.position = pos;
            return l;
        }

        /// <summary>Foco (spot) com sombra macia: separa o personagem do fundo e dá volume à cena.</summary>
        private static Light Spot(string name, Vector3 pos, Quaternion rotation, Color color,
            float intensity, float range, float angle)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.55f;
            l.shadows = LightShadows.Soft;
            l.transform.SetPositionAndRotation(pos, rotation);
            return l;
        }

        /// <summary>Letreiro de neon com o TextMesh embutido (sem pacote de fonte extra).</summary>
        private static void Sign(string name, string text, Vector3 pos, float yaw, Color color, float size = 0.06f)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (font != null) go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        private static void BuildRain()
        {
            var go = new GameObject("Chuva");
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // a forma emite para baixo
            go.AddComponent<FollowCamera>().Configure(new Vector3(0f, 10f, 3f));
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(16f, 20f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.022f);
            main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.26f);
            main.maxParticles = 6000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 5000f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 30f, 0.5f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2f;
            renderer.velocityScale = 0.04f;
            renderer.sharedMaterial = RainMaterial();
        }

        /// <summary>Respingos no chão: dão a leitura de asfalto alagado sem custo de decals.</summary>
        private static void BuildRainSplash(Bounds ground)
        {
            var go = new GameObject("Respingos da chuva");
            go.transform.position = new Vector3(ground.center.x, 0.06f, ground.center.z);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = new Color(0.7f, 0.8f, 0.9f, 0.22f);
            main.gravityModifier = 1.4f;
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = Mathf.Clamp(ground.size.x * ground.size.z * 0.6f, 200f, 1800f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(ground.size.x, ground.size.z, 0.1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = RainMaterial();
        }

        private static Material RainMaterial()
        {
            string path = Root + "/Materials/Prototipo/Chuva.mat";
            EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(0.8f, 0.85f, 0.95f, 0.35f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void BuildAmbientAudio()
        {
            var root = new GameObject("Som ambiente").transform;
            var rain = Audio(root, "Chuva (som)", "Ambience/rain_loop_01.ogg", 0.55f, Vector3.zero, false);
            if (rain != null) rain.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 20000f;

            // A mesma chuva, grave e abafada: é ela batendo na chapa do telhado.
            var roof = Audio(root, "Chuva no telhado", "Ambience/rain_loop_01.ogg", 0f, Vector3.zero, false);
            if (roof != null)
            {
                roof.pitch = 0.74f;
                var low = roof.gameObject.AddComponent<AudioLowPassFilter>();
                low.cutoffFrequency = 1500f;
                low.lowpassResonanceQ = 2.2f;
            }
            Audio(root, "Vento e trovão", "Ambience/storm_wind_thunder.ogg", 0.22f, Vector3.zero, false);
        }

        private static AudioSource Audio(Transform parent, string name, string clipPath, float volume, Vector3 pos, bool spatial)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{clipPath}");
            if (clip == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = volume;
            src.spatialBlend = spatial ? 1f : 0f;
            src.minDistance = 2f;
            src.maxDistance = 18f;
            return src;
        }

        private static Material Emissive(string name, Color color, Color emission)
        {
            var mat = Mat(name, color, 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
