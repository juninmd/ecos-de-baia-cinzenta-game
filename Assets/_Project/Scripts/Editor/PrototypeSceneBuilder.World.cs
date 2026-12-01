using System.IO;
using Ecos.Fx;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Editor
{
    /// <summary>
    /// Cenário do Capítulo 1: clima, rua alagada, contêineres, fachadas, galpão,
    /// passarela e a parafernália de neon. Tudo gerado por código, sem cena editada à mão.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // ---------------------------------------------------------------- Clima

        private static void BuildAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.22f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.08f, 0.1f, 0.14f);
            RenderSettings.fogDensity = 0.032f;

            var moon = new GameObject("Luz da Lua").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.5f, 0.6f, 0.8f);
            moon.intensity = 0.78f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            Flicker(PointLight("Neon Aeterna", new Vector3(9.5f, 4.2f, 6f), new Color(1f, 0.2f, 0.6f), 4f, 13f));
            Flicker(PointLight("Neon do penhor", new Vector3(-9.5f, 4f, 20f), new Color(0.2f, 0.9f, 1f), 3.5f, 13f));
            Flicker(PointLight("Neon da arena", new Vector3(0f, 5.2f, 39f), new Color(1f, 0.35f, 0.1f), 4f, 15f));
            PointLight("Luz da viatura (azul)", new Vector3(-5.8f, 1.6f, 0.5f), new Color(0.2f, 0.35f, 1f), 2.5f, 8f);
            PointLight("Luz da viatura (vermelha)", new Vector3(-6.8f, 1.6f, 0.3f), new Color(1f, 0.1f, 0.1f), 2f, 7f);
            PointLight("Luz da cabine", PayphonePos + new Vector3(0.7f, 2.3f, 0f), new Color(0.75f, 0.9f, 1f), 2f, 5f);
            PointLight("Luz do galpão (fundo)", new Vector3(0f, 4.4f, 43f), new Color(1f, 0.6f, 0.32f), 3.4f, 12f);
            PointLight("Luz do galpão (porta)", new Vector3(0f, 3.6f, 30f), new Color(0.9f, 0.5f, 0.28f), 2.2f, 9f);

            // Focos: dão volume e separam os personagens do fundo (chave quente + contraluz frio).
            Spot("Foco da cena do crime", new Vector3(2.5f, 7f, 5f), Quaternion.Euler(70f, 10f, 0f),
                new Color(1f, 0.82f, 0.6f), 120f, 20f, 55f);
            Spot("Foco do galpão", new Vector3(0f, 7.4f, 36f), Quaternion.Euler(90f, 0f, 0f),
                new Color(1f, 0.6f, 0.3f), 240f, 22f, 60f);
            Spot("Contraluz do beco", new Vector3(0f, 5.2f, 18f), Quaternion.Euler(55f, 180f, 0f),
                new Color(0.35f, 0.55f, 1f), 90f, 18f, 45f);

            Sign("Letreiro COMPRE AETERNA", "COMPRE FELICIDADE\nCOMPRE AETERNA", new Vector3(10.12f, 4.7f, 6f), 90f, new Color(1f, 0.3f, 0.7f));
            Sign("Letreiro penhores", "PENHORES 24H", new Vector3(-10.12f, 4.2f, 20f), -90f, new Color(0.3f, 0.95f, 1f));
            Block("Fundo do letreiro do galpão", new Vector3(0f, 4.55f, 27.62f), new Vector3(3.8f, 0.95f, 0.06f),
                Mat("Chapa do letreiro", new Color(0.06f, 0.06f, 0.07f), 0.3f));
            Sign("Letreiro galpão", "GALPÃO 7", new Vector3(0f, 4.55f, 27.4f), 0f, new Color(1f, 0.45f, 0.15f));
            Sign("Letreiro da torre", "AETERNA CORP", new Vector3(14.9f, 10.5f, 24f), 90f, new Color(0.95f, 0.25f, 0.5f), 0.14f);
            Sign("Letreiro do beco", "SEM SAÍDA", new Vector3(-14.9f, 8.4f, 34f), -90f, new Color(0.55f, 0.2f, 1f), 0.1f);
            Sign("Placa da cabine", "SÓ MOEDAS", new Vector3(-8.55f, 2.7f, 42f), -90f, new Color(0.75f, 0.9f, 1f), 0.045f);

            BuildRain();
            BuildRainSplash();
            BuildAmbientAudio();

            var probe = new GameObject("Reflexos (asfalto molhado)").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 2f, 20f);
            probe.size = new Vector3(44f, 12f, 92f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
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
        private static void BuildRainSplash()
        {
            var go = new GameObject("Respingos da chuva");
            go.transform.position = new Vector3(0f, 0.06f, 22f);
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
            main.maxParticles = 1600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 1200f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(21f, 86f, 0.1f);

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
            Audio(root, "Chuva", "Ambience/rain_loop_01.ogg", 0.55f, Vector3.zero, false);
            Audio(root, "Vento e trovão", "Ambience/storm_wind_thunder.ogg", 0.22f, Vector3.zero, false);
            Audio(root, "Zumbido do neon", "Ambience/neon_crackle_loop.ogg", 0.6f, new Vector3(9f, 4f, 6f), true);
            Audio(root, "Estalo elétrico do galpão", "Ambience/electric_snap_loop.ogg", 0.5f, new Vector3(0f, 4f, 42f), true);
        }

        private static void Audio(Transform parent, string name, string clipPath, float volume, Vector3 pos, bool spatial)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{clipPath}");
            if (clip == null) return;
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
        }

        // ---------------------------------------------------------------- Rua e galpão

        private static void BuildStreet()
        {
            Plane("Rua (asfalto molhado)", new Vector3(0f, 0f, 20f), new Vector3(3.2f, 1f, 8.8f),
                TiledMat("Asphalt013", new Vector2(8f, 24f), new Color(0.1f, 0.1f, 0.12f), wet: true));

            var concrete = TiledMat("Concrete022", new Vector2(4f, 20f), new Color(0.32f, 0.32f, 0.34f));
            Block("Calçada Leste", new Vector3(9.4f, 0.06f, 2f), new Vector3(2.8f, 0.12f, 52f), concrete);
            Block("Calçada Oeste", new Vector3(-9.4f, 0.06f, 2f), new Vector3(2.8f, 0.12f, 52f), concrete);
            Block("Guia Leste", new Vector3(8.05f, 0.07f, 2f), new Vector3(0.16f, 0.14f, 52f),
                Mat("Guia de calçada", new Color(0.42f, 0.42f, 0.44f), 0.35f));
            Block("Guia Oeste", new Vector3(-8.05f, 0.07f, 2f), new Vector3(0.16f, 0.14f, 52f),
                Mat("Guia de calçada", new Color(0.42f, 0.42f, 0.44f), 0.35f));

            // Poças: planos lisos que pegam o neon como espelho sujo.
            var puddle = Mat("Poça d'água", new Color(0.14f, 0.16f, 0.19f), 0.9f);
            Puddle(new Vector2(-4.4f, -3.2f), new Vector2(3.2f, 1.8f), puddle);
            Puddle(new Vector2(3.4f, 2.4f), new Vector2(2.4f, 1.2f), puddle);
            Puddle(new Vector2(-1.2f, 13.4f), new Vector2(4.4f, 2.2f), puddle);
            Puddle(new Vector2(4.6f, 23.6f), new Vector2(2.6f, 1.6f), puddle);
            Puddle(new Vector2(-5.2f, 33.2f), new Vector2(3.4f, 2.0f), puddle);
            Puddle(new Vector2(1.6f, 44.2f), new Vector2(2.8f, 1.4f), puddle);

            // Contêineres-casa dos dois lados (a Vila da Ferrugem).
            var mats = new[]
            {
                TiledMat("CorrugatedSteel007B", new Vector2(2f, 1f), new Color(0.32f, 0.22f, 0.18f)),
                TiledMat("Rust004", new Vector2(2f, 1f), new Color(0.35f, 0.2f, 0.12f)),
                TiledMat("CorrugatedSteel005", new Vector2(2f, 1f), new Color(0.25f, 0.27f, 0.3f)),
                TiledMat("PaintedMetal017", new Vector2(2f, 1f), new Color(0.2f, 0.3f, 0.28f)),
            };
            for (int i = 0; i < 5; i++)
            {
                float z = -8f + i * 8f;
                Block($"Contêiner E{i}", new Vector3(-12.2f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[i % 4]);
                Block($"Contêiner D{i}", new Vector3(12.2f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[(i + 1) % 4]);
                if (i % 2 == 0) Block($"Contêiner E{i} (alto)", new Vector3(-12.5f, 4.5f, z + 1f), new Vector3(4f, 3f, 7f), mats[(i + 2) % 4]);
                if (i % 3 != 1) Block($"Contêiner D{i} (alto)", new Vector3(12.5f, 4.5f, z - 1f), new Vector3(4f, 3f, 7f), mats[(i + 3) % 4]);
            }

            // Torres de fundo: fecham o cânion e recebem janelas acesas.
            var towerMat = TiledMat("Concrete022", new Vector2(5f, 10f), new Color(0.26f, 0.27f, 0.3f));
            Block("Torre Leste", new Vector3(18.5f, 8f, 20f), new Vector3(7f, 16f, 88f), towerMat);
            Block("Torre Oeste", new Vector3(-18.5f, 8f, 20f), new Vector3(7f, 16f, 88f), towerMat);
            Block("Muro da entrada", new Vector3(0f, 2f, -12f), new Vector3(24f, 4f, 1f),
                TiledMat("Facade011", new Vector2(5f, 1f), new Color(0.3f, 0.3f, 0.32f)));
            Block("Muro lateral E", new Vector3(-11.4f, 2f, -11f), new Vector3(1.2f, 4f, 6f), towerMat);
            Block("Muro lateral D", new Vector3(11.4f, 2f, -11f), new Vector3(1.2f, 4f, 6f), towerMat);

            BuildWindows();

            // Galpão 7: fachada com porta, paredes, colunas e vigas.
            var facade = TiledMat("CorrugatedSteel009", new Vector2(4f, 1f), new Color(0.3f, 0.3f, 0.32f));
            var warehouseWall = TiledMat("CorrugatedSteel009", new Vector2(6f, 2f), new Color(0.3f, 0.25f, 0.2f));
            Block("Fachada do galpão E", new Vector3(-6.8f, 2.5f, 28f), new Vector3(6.8f, 5f, 0.8f), facade);
            Block("Fachada do galpão D", new Vector3(6.8f, 2.5f, 28f), new Vector3(6.8f, 5f, 0.8f), facade);
            Block("Viga da porta", new Vector3(0f, 4.2f, 28f), new Vector3(6.8f, 1.6f, 0.8f), facade);
            Block("Parede do galpão E", new Vector3(-11f, 3f, 38f), new Vector3(1.6f, 6f, 20f), warehouseWall);
            Block("Parede do galpão D", new Vector3(11f, 3f, 38f), new Vector3(1.6f, 6f, 20f), warehouseWall);
            Block("Fundo do galpão", new Vector3(0f, 3f, 48.4f), new Vector3(22f, 6f, 1f), warehouseWall);
            Block("Coluna E1", new Vector3(-7f, 3f, 33.5f), new Vector3(0.55f, 6f, 0.55f), warehouseWall);
            Block("Coluna E2", new Vector3(-7f, 3f, 43f), new Vector3(0.55f, 6f, 0.55f), warehouseWall);
            Block("Coluna D1", new Vector3(7f, 3f, 33.5f), new Vector3(0.55f, 6f, 0.55f), warehouseWall);
            Block("Coluna D2", new Vector3(7f, 3f, 43f), new Vector3(0.55f, 6f, 0.55f), warehouseWall);
            Block("Viga do teto 1", new Vector3(0f, 5.5f, 35f), new Vector3(20f, 0.35f, 0.35f), warehouseWall);
            Block("Viga do teto 2", new Vector3(0f, 5.5f, 42f), new Vector3(20f, 0.35f, 0.35f), warehouseWall);

            BuildCatwalk();

            // Chão do galpão: concreto mais claro para separar da rua.
            Plane("Chão do galpão", new Vector3(0f, 0.005f, 38.2f), new Vector3(1.9f, 1f, 1.9f),
                TiledMat("Concrete015", new Vector2(6f, 6f), new Color(0.3f, 0.3f, 0.32f)));
        }

        private static void BuildCatwalk()
        {
            var steel = TiledMat("MetalWalkway002", new Vector2(2f, 6f), new Color(0.3f, 0.32f, 0.34f));
            Block("Passarela", new Vector3(8.3f, 2.55f, 39f), new Vector3(3.6f, 0.2f, 12f), steel);

            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Rampa da passarela";
            ramp.transform.SetPositionAndRotation(new Vector3(8.3f, 1.3f, 31.35f), Quaternion.Euler(-26.6f, 0f, 0f));
            ramp.transform.localScale = new Vector3(2.4f, 0.2f, 5.9f);
            ramp.GetComponent<Renderer>().sharedMaterial = steel;
            ramp.isStatic = true;

            var railMat = Mat("Corrimão", new Color(0.32f, 0.34f, 0.36f), 0.5f);
            for (int i = 0; i <= 5; i++)
            {
                float z = 33.2f + i * 2.3f;
                Block($"Poste do corrimão {i}", new Vector3(6.55f, 3.2f, z), new Vector3(0.08f, 1.2f, 0.08f), railMat);
            }
            Block("Corrimão", new Vector3(6.55f, 3.78f, 39.1f), new Vector3(0.08f, 0.08f, 12f), railMat);
            Block("Rodapé do corrimão", new Vector3(6.55f, 2.8f, 39.1f), new Vector3(0.06f, 0.06f, 12f), railMat);
        }

        private static void BuildWindows()
        {
            var warm = Emissive("Janela quente", new Color(1f, 0.72f, 0.38f), new Color(2.2f, 1.3f, 0.55f));
            var cold = Emissive("Janela fria", new Color(0.55f, 0.8f, 1f), new Color(0.6f, 1.4f, 2.4f));
            var lit = new[]
            {
                new Vector4(-14.95f, 6.4f, 4f, 0f), new Vector4(-14.95f, 9.4f, 14f, 0f),
                new Vector4(-14.95f, 7.6f, 23f, 1f), new Vector4(-14.95f, 11f, 31f, 0f),
                new Vector4(14.95f, 6.8f, 0f, 1f), new Vector4(14.95f, 9.8f, 11f, 0f),
                new Vector4(14.95f, 7.2f, 19f, 1f), new Vector4(14.95f, 11.2f, 27f, 0f),
                new Vector4(14.95f, 8.6f, 37f, 0f), new Vector4(-14.95f, 8.2f, 41f, 1f),
            };
            foreach (var w in lit)
            {
                var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pane.name = "Janela acesa";
                Object.DestroyImmediate(pane.GetComponent<Collider>());
                pane.transform.position = new Vector3(w.x, w.y, w.z);
                pane.transform.localScale = new Vector3(0.05f, 1.1f, 0.9f);
                pane.GetComponent<Renderer>().sharedMaterial = w.w > 0.5f ? cold : warm;
                pane.isStatic = true;
            }
        }

        private static Material Emissive(string name, Color color, Color emission)
        {
            var mat = Mat(name, color, 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Puddle(Vector2 center, Vector2 size, Material mat)
        {
            Plane("Poça", new Vector3(center.x, 0.015f, center.y), new Vector3(size.x * 0.1f, 1f, size.y * 0.1f), mat);
        }

        private static GameObject Plane(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (name.StartsWith("Poça")) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        private static void Block(string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        }
    }
}
