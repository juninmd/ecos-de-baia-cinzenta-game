using System.Collections.Generic;
using System.IO;
using Ecos.CameraRig;
using Ecos.Chapter;
using Ecos.Cinematics;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Investigation;
using Ecos.Player;
using Ecos.Save;
using Ecos.Tools;
using Ecos.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ecos.Editor
{
    /// <summary>
    /// Gera a cena jogável do Capítulo 1 · Olhos de Vidro (POC) com tudo ligado: Vila da Ferrugem
    /// com props CC0, chuva, pós-processamento noir, Gabo, Silva, o corpo, pistas, capangas, o chefe,
    /// quatro cutscenes e o roteiro (Cap01Director).
    /// Menu: Ecos ▸ Criar cena protótipo. O build da nuvem também roda isto antes de compilar,
    /// então a cena sempre bate com o código.
    /// </summary>
    [InitializeOnLoad]
    public static class PrototypeSceneBuilder
    {
        /// <summary>Ao abrir o projeto: se a cena salva é de uma versão antiga (sem o roteiro), gera de novo.</summary>
        static PrototypeSceneBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath) && File.ReadAllText(ScenePath).Contains("_Capitulo01")) return;
                Debug.Log("[Ecos] Cena do Cap. 1 desatualizada: gerando de novo.");
                Build();
            };
        }

        private const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/Cap01_AChuva.unity";
        private const string PropsDir = Root + "/Art/Models/PolyHaven";
        private const string AmbientCgMats = Root + "/Materials/ambientCG";

        /// <summary>Se a tarefa de assets criar este prefab (modelo animado do Gabo), ele substitui a cápsula.</summary>
        public const string PlayerVisualPrefab = Root + "/Prefabs/Gabo_Visual.prefab";
        public const string EnemyVisualPrefab = Root + "/Prefabs/Capanga_Visual.prefab";

        // Pontos-chave do roteiro (mundo). O Gabo entra pelo sul (z negativo) e avança para o norte.
        private static readonly Vector3 GaboStart = new(0f, 1f, -9f);
        private static readonly Vector3 GaboAfterIntro = new(0.3f, 1f, -1.5f);
        private static readonly Vector3 SilvaPos = new(1.6f, 0f, 2.2f);
        private static readonly Vector3 BodyPos = new(5.6f, 0f, 6.4f);
        private static readonly Vector3 PayphonePos = new(-6.6f, 0f, 42f);
        private static readonly Vector3 BossPos = new(0f, 1f, 39f);
        private const float BarrierZ = 12f;

        [MenuItem("Ecos/Configurar URP")]
        public static void SetupUrp()
        {
            const string assetPath = Root + "/Settings/URP_Pipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Root + "/Settings/URP_Renderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, assetPath);
                AssetDatabase.SaveAssets();
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            Debug.Log("[Ecos] URP configurado.");
        }

        [MenuItem("Ecos/Criar cena protótipo (Cap. 1 · A Chuva)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Gera e salva a cena sem perguntar nada (usado pelo build automático).</summary>
        public static void Build()
        {
            SetupUrp();
            EnsureCharacterPrefabs();
            MaterialGenerator.GenerateAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildAtmosphere();
            BuildStreet();
            BuildProps();

            var player = BuildPlayer(out var camTarget);
            var lockOn = player.GetComponent<LockOnTargeting>();
            var cutsceneCam = BuildCameras(player, camTarget, lockOn);
            BuildPostProcessing(player.GetComponent<FocusAbility>());

            // Sistemas
            var systems = new GameObject("_Sistemas");
            systems.AddComponent<TimeController>();
            systems.AddComponent<GameManager>();
            systems.AddComponent<CaseFile>();
            var checkpoints = systems.AddComponent<CheckpointManager>();
            SetBool(checkpoints, "loadOnStart", false); // POC: o capítulo sempre começa do início
            systems.AddComponent<PrototypeHud>().Configure(
                player.GetComponent<Health>(), player.GetComponent<FocusAbility>(), lockOn);
            systems.AddComponent<CutscenePlayer>().Configure(cutsceneCam);
            new GameObject("_Ferramentas (tour de prints)").AddComponent<ScreenshotTour>();

            // Pessoas na cena
            var silva = CreateNpc("Oficial Silva", SilvaPos, 200f, new Color(0.16f, 0.22f, 0.38f), null);
            CreateNpc("Vítima", BodyPos, -90f, new Color(0.45f, 0.55f, 0.75f), "Die");

            // Investigação: pistas do Capítulo 1 (Olhos de Vidro)
            CreateClue("corpo_lentes", "Corpo com lentes",
                "No lugar dos olhos, duas lentes de câmera analógicas. Elas ainda focam. Cortes curtos de lâmina e selante biológico na pele.",
                "Examinar", BodyPos + new Vector3(0f, 0.6f, 0f), null, true);
            CreateClue("transmissor_nuca", "Transmissor na nuca",
                "Um fio fino sai da nuca até um módulo sob a gola. A luz pisca quando a lente foca. Alguém pode estar assistindo.",
                "Examinar", BodyPos + new Vector3(0.3f, 0.5f, 1.1f), null, true);
            CreateClue("foto_parque", "Fotografia no bolso",
                "Papel fotográfico de verdade. Um parque ensolarado, um menino de cinco anos com sorvete. O menino é o Gabo. Atrás dele, desfocado: o pai.",
                "Falar com Silva", SilvaPos + new Vector3(0f, 1f, 0f), silva, false);
            var pendrive = CreateClue("pendrive_cabine", "Pendrive na cabine",
                "Esquecido na cabine telefônica. Algo dentro dele está... acordado.",
                "Examinar", PayphonePos + new Vector3(0.6f, 1.1f, 0f), null, true);

            // Ação: barreira, checkpoints, capangas, gatilho da arena e o chefe
            var barrier = BuildBarrier();
            CreateCheckpoint("beco", new Vector3(0f, 1f, BarrierZ + 2f));
            var gang = new[]
            {
                CreateEnemy("Capanga", new Vector3(-2.5f, 1f, 19f), 40f, false),
                CreateEnemy("Capanga", new Vector3(0f, 1f, 21f), 40f, false),
                CreateEnemy("Capanga", new Vector3(2.5f, 1f, 19f), 40f, false),
            };
            CreateCheckpoint("arena", new Vector3(0f, 1f, 28.5f));
            var arena = CreateTrigger("Gatilho - arena", new Vector3(0f, 1.5f, 30.5f), new Vector3(14f, 3f, 2f));
            var boss = CreateEnemy("O Vigia das Lentes", BossPos, 220f, true);
            AddBossEyes(boss);

            // Cutscenes e roteiro
            var cutRoot = new GameObject("_Cutscenes").transform;
            var intro = IntroCutscene(cutRoot, player.transform);
            var ambush = AmbushCutscene(cutRoot, player.transform);
            var bossCut = BossCutscene(cutRoot, player.transform, boss.transform);
            var ending = EndingCutscene(cutRoot, player.transform);

            foreach (var g in gang) g.SetActive(false);
            boss.SetActive(false);
            pendrive.SetActive(false);
            new GameObject("_Capitulo01").AddComponent<Cap01Director>()
                .Configure(intro, ambush, bossCut, ending, pendrive, gang, boss, barrier, arena);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ecos] Cena criada em {ScenePath}. Aperte Play.");
        }

        /// <summary>
        /// Gera os prefabs dos personagens (CharacterPrefabBuilder) se esse gerador existir no projeto.
        /// Chamado por reflexão para não depender da ordem dos PRs.
        /// </summary>
        private static void EnsureCharacterPrefabs()
        {
            var type = System.Type.GetType("Ecos.Editor.CharacterPrefabBuilder, EcosDeBaiaCinzenta.Editor");
            var method = type?.GetMethod("EnsureCharacterPrefabs",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method == null) return;
            method.Invoke(null, null);
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------- Clima

        private static void BuildAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.1f, 0.12f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.09f, 0.11f, 0.15f);
            RenderSettings.fogDensity = 0.04f;

            var moon = new GameObject("Luz da Lua").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.5f, 0.6f, 0.8f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            PointLight("Neon Aeterna", new Vector3(5.5f, 4.2f, 6f), new Color(1f, 0.2f, 0.6f), 4f, 12f);
            PointLight("Neon do penhor", new Vector3(-5.5f, 4f, 20f), new Color(0.2f, 0.9f, 1f), 3.5f, 12f);
            PointLight("Neon da arena", new Vector3(0f, 5f, 40f), new Color(1f, 0.35f, 0.1f), 4f, 14f);
            PointLight("Luz da viatura (azul)", new Vector3(-3.6f, 1.6f, 0.5f), new Color(0.2f, 0.35f, 1f), 2.5f, 7f);
            PointLight("Luz da viatura (vermelha)", new Vector3(-4.6f, 1.6f, 0.3f), new Color(1f, 0.1f, 0.1f), 2f, 6f);

            Sign("Letreiro COMPRE AETERNA", "COMPRE FELICIDADE\nCOMPRE AETERNA", new Vector3(6.95f, 4.6f, 6f), 90f, new Color(1f, 0.3f, 0.7f));
            Sign("Letreiro penhores", "PENHORES 24H", new Vector3(-6.95f, 4.2f, 20f), -90f, new Color(0.3f, 0.95f, 1f));
            Sign("Letreiro galpão", "GALPÃO 7", new Vector3(0f, 5.2f, 45.4f), 180f, new Color(1f, 0.45f, 0.15f));

            BuildRain();
            BuildAmbientAudio();

            var probe = new GameObject("Reflexos (asfalto molhado)").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 2f, 18f);
            probe.size = new Vector3(30f, 10f, 70f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        }

        private static Light PointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.transform.position = pos;
            return l;
        }

        /// <summary>Letreiro de neon com o TextMesh embutido (sem pacote de fonte extra).</summary>
        private static void Sign(string name, string text, Vector3 pos, float yaw, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (font != null) go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        private static void BuildRain()
        {
            var go = new GameObject("Chuva");
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // a forma emite para baixo
            go.AddComponent<FollowCamera>();
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(16f, 20f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.03f);
            main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.45f);
            main.maxParticles = 8000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 5000f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 26f, 0.5f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2f;
            renderer.velocityScale = 0.04f;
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
            Audio(root, "Zumbido do neon", "Ambience/neon_crackle_loop.ogg", 0.6f, new Vector3(6f, 4f, 6f), true);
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

        // ---------------------------------------------------------------- Cenário

        private static void BuildStreet()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Rua (asfalto molhado)";
            ground.transform.position = new Vector3(0f, 0f, 18f);
            ground.transform.localScale = new Vector3(3f, 1f, 6.4f);
            ground.GetComponent<Renderer>().sharedMaterial =
                TiledMat("Asphalt010", new Vector2(6f, 13f), new Color(0.12f, 0.12f, 0.14f), wet: true);
            ground.isStatic = true;

            // Contêineres empilhados dos dois lados: a Vila da Ferrugem.
            var mats = new[]
            {
                TiledMat("CorrugatedSteel007B", new Vector2(2f, 1f), new Color(0.32f, 0.22f, 0.18f)),
                TiledMat("Rust004", new Vector2(2f, 1f), new Color(0.35f, 0.2f, 0.12f)),
                TiledMat("CorrugatedSteel005", new Vector2(2f, 1f), new Color(0.25f, 0.27f, 0.3f)),
                TiledMat("PaintedMetal017", new Vector2(2f, 1f), new Color(0.2f, 0.3f, 0.28f)),
            };
            for (int i = -1; i < 6; i++)
            {
                float z = i * 8f;
                Block($"Contêiner E{i}", new Vector3(-9f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[(i + 4) % 4]);
                Block($"Contêiner D{i}", new Vector3(9f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[(i + 5) % 4]);
                if (i % 2 == 0) Block($"Contêiner E{i} (alto)", new Vector3(-9.3f, 4.5f, z + 1f), new Vector3(4f, 3f, 7f), mats[(i + 6) % 4]);
                if (i % 3 != 1) Block($"Contêiner D{i} (alto)", new Vector3(9.3f, 4.5f, z - 1f), new Vector3(4f, 3f, 7f), mats[(i + 7) % 4]);
            }
            var facade = TiledMat("Facade011", new Vector2(4f, 1f), new Color(0.3f, 0.3f, 0.32f));
            Block("Muro da entrada", new Vector3(0f, 2f, -12f), new Vector3(20f, 4f, 1f), facade);
            Block("Fundo do galpão", new Vector3(0f, 3f, 46f), new Vector3(20f, 6f, 1f),
                TiledMat("CorrugatedSteel009", new Vector2(5f, 1.5f), new Color(0.3f, 0.25f, 0.2f)));
            Block("Parede do galpão E", new Vector3(-9f, 3f, 44.5f), new Vector3(4f, 6f, 2f), facade);
            Block("Parede do galpão D", new Vector3(9f, 3f, 44.5f), new Vector3(4f, 6f, 2f), facade);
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

        private static void BuildProps()
        {
            var root = new GameObject("Props (Poly Haven)").transform;
            // Entrada: viatura coberta, lixo, caixas
            Prop(root, "covered_car", new Vector3(-4.3f, 0f, 1f), 12f);
            Prop(root, "Barrel_01", new Vector3(6.4f, 0f, 0.6f), 0f);
            Prop(root, "Barrel_01", new Vector3(6.6f, 0f, 1.5f), 40f);
            Prop(root, "metal_trash_can", new Vector3(-6.4f, 0f, 8.5f), 20f);
            Prop(root, "trashbag", new Vector3(-6f, 0f, 9.6f), 70f);
            Prop(root, "trashbag", new Vector3(6.2f, 0f, 3.6f), 10f);
            Prop(root, "cardboard_box_01", new Vector3(-6.3f, 0f, 5f), 15f);
            Prop(root, "water_manhole_cover", new Vector3(0.5f, 0.01f, 8f), 0f, false);
            Prop(root, "street_lamp_01", new Vector3(-6.6f, 0f, -3f), 90f);
            Prop(root, "street_lamp_01", new Vector3(6.6f, 0f, 16f), -90f);
            Prop(root, "street_lamp_01", new Vector3(-6.6f, 0f, 30f), 90f);
            PointLight("Poste 1", new Vector3(-5.6f, 4.3f, -3f), new Color(1f, 0.62f, 0.3f), 3f, 10f);
            PointLight("Poste 2", new Vector3(5.6f, 4.3f, 16f), new Color(1f, 0.62f, 0.3f), 3f, 10f);
            PointLight("Poste 3", new Vector3(-5.6f, 4.3f, 30f), new Color(1f, 0.62f, 0.3f), 3f, 10f);
            // Paredes: quem está olhando?
            Prop(root, "security_camera_01", new Vector3(6.9f, 3.1f, 9.2f), -90f, false);
            Prop(root, "exterior_aircon_unit", new Vector3(6.85f, 2.2f, -1f), -90f, false);
            Prop(root, "power_box_01", new Vector3(-6.9f, 1.2f, 26f), 90f, false);
            Prop(root, "utility_box_01", new Vector3(6.9f, 1f, 24f), -90f, false);
            Prop(root, "industrial_wall_lamp", new Vector3(-6.9f, 2.8f, 13f), 90f, false);
            // Beco e galpão
            Prop(root, "old_tyre", new Vector3(5.4f, 0f, 21f), 30f);
            Prop(root, "wooden_crate_01", new Vector3(6.2f, 0f, 27f), 15f);
            Prop(root, "wooden_crate_01", new Vector3(-6.2f, 0f, 35f), -20f);
            Prop(root, "plastic_crate_01", new Vector3(-6.4f, 0f, 22f), 5f);
            Prop(root, "propane_tank", new Vector3(6.4f, 0f, 36f), 0f);
            Prop(root, "steel_frame_shelves_01", new Vector3(6.6f, 0f, 41f), -90f);
            Prop(root, "plastic_monobloc_chair_01", new Vector3(2.5f, 0f, 42.5f), 160f);
            Prop(root, "korean_public_payphone_01", PayphonePos, 90f);
            PointLight("Luz da cabine", PayphonePos + new Vector3(0.6f, 2.3f, 0f), new Color(0.75f, 0.9f, 1f), 2f, 5f);
        }

        /// <summary>Instancia um modelo glTF do Poly Haven (se existir) e, se pedido, um colisor do tamanho dele.</summary>
        private static GameObject Prop(Transform parent, string name, Vector3 pos, float yaw, bool collider = true)
        {
            string path = $"{PropsDir}/{name}/{name}_1k.gltf";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"[Ecos] Modelo {path} não encontrado; prop ignorado.");
                return null;
            }
            var go = PrefabUtility.InstantiatePrefab(asset) as GameObject ?? Object.Instantiate(asset);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            if (collider) AddBoundsCollider(go);
            return go;
        }

        private static void AddBoundsCollider(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            Vector3 s = go.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }

        /// <summary>Bloqueios de concreto e fita da polícia fechando o beco até a cena ser investigada.</summary>
        private static GameObject BuildBarrier()
        {
            var root = new GameObject("Barreira do beco");
            root.transform.position = new Vector3(0f, 0f, BarrierZ);
            for (int i = 0; i < 4; i++)
                Prop(root.transform, "concrete_road_barrier", new Vector3(-5.1f + i * 3.4f, 0f, BarrierZ), i % 2 == 0 ? 0f : 4f, false);

            var tape = Mat("Fita da polícia", new Color(1f, 0.85f, 0.1f), 0.3f);
            for (int i = 0; i < 2; i++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Fita amarela";
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(root.transform, false);
                strip.transform.localPosition = new Vector3(0f, 1.1f + i * 0.35f, 0.1f);
                strip.transform.localScale = new Vector3(13.5f, 0.07f, 0.02f);
                strip.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 1.2f : -0.8f);
                strip.GetComponent<Renderer>().sharedMaterial = tape;
            }
            var wall = root.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, 1.5f, 0f);
            wall.size = new Vector3(14f, 3f, 0.8f);
            return root;
        }

        // ---------------------------------------------------------------- Pós-processamento

        private static void BuildPostProcessing(FocusAbility focus)
        {
            var noir = new GameObject("Pós · Noir").AddComponent<Volume>();
            noir.isGlobal = true;
            noir.priority = 0;
            noir.sharedProfile = NoirProfile();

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
            color.postExposure.Override(0.6f);
            color.contrast.Override(22f);
            color.saturation.Override(-35f);
            color.colorFilter.Override(new Color(0.86f, 0.93f, 1f));
            var bloom = AddOverride<Bloom>(p);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.75f);
            var vignette = AddOverride<Vignette>(p);
            vignette.intensity.Override(0.4f);
            vignette.smoothness.Override(0.45f);
            var grain = AddOverride<FilmGrain>(p);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.35f);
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

        // ---------------------------------------------------------------- Personagens

        private static GameObject BuildPlayer(out Transform camTarget)
        {
            var player = new GameObject("Gabo") { tag = "Player" };
            player.transform.SetPositionAndRotation(GaboStart, Quaternion.identity);
            var cc = player.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = 0.35f;

            AttachVisual(player, PlayerVisualPrefab, Mat("Gabo", new Color(0.55f, 0.5f, 0.42f), 0.2f), "Player", -1f);

            player.AddComponent<Health>().Configure(Team.Player, 100f);
            player.AddComponent<LockOnTargeting>();
            player.AddComponent<FocusAbility>();
            player.AddComponent<PlayerController>();
            player.AddComponent<MeleeCombat>();
            player.AddComponent<Interactor>();

            camTarget = new GameObject("Alvo da Câmera").transform;
            camTarget.SetParent(player.transform, false);
            camTarget.localPosition = new Vector3(0f, 0.6f, 0f);
            return player;
        }

        /// <summary>Usa o prefab do modelo se existir; senão, uma cápsula sem colisor.</summary>
        private static void AttachVisual(GameObject owner, string prefabPath, Material fallbackMat, string tag, float footOffset)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject visual;
            if (prefab != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                visual.transform.SetParent(owner.transform, false);
                visual.transform.localPosition = new Vector3(0f, footOffset, 0f); // pés no chão
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(owner.transform, false);
                visual.transform.localPosition = new Vector3(0f, footOffset + 1f, 0f);
                visual.GetComponent<Renderer>().sharedMaterial = fallbackMat;
            }
            visual.name = "Visual";
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = tag;
        }

        private static GameObject CreateNpc(string name, Vector3 pos, float yaw, Color tint, string trigger)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            AttachVisual(go, EnemyVisualPrefab, Mat("NPC", tint, 0.2f), "Untagged", 0f);
            go.AddComponent<Npc>().Configure(name, tint, trigger);
            return go;
        }

        private static CinemachineCamera BuildCameras(GameObject player, Transform camTarget, LockOnTargeting lockOn)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f);
            camGo.transform.position = GaboStart + new Vector3(0f, 2f, -4f);

            var explore = VirtualCamera("CM Explorar", camTarget, 55f, 3.8f, 1f, 10);
            var combat = VirtualCamera("CM Combate", camTarget, 60f, 5.5f, 0.5f, 5);
            player.AddComponent<CameraTargetRig>().Configure(camTarget, explore, combat, lockOn);

            var cutscene = new GameObject("CM Cutscene").AddComponent<CinemachineCamera>();
            cutscene.Priority = -1;
            cutscene.Lens.FieldOfView = 40f;
            return cutscene;
        }

        private static CinemachineCamera VirtualCamera(string name, Transform target, float fov, float distance, float side, int priority)
        {
            var go = new GameObject(name);
            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = target;
            vcam.Lens.FieldOfView = fov;
            vcam.Priority = priority;
            var follow = go.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.45f, 0.1f, 0f);
            follow.VerticalArmLength = 0.25f;
            follow.CameraSide = side;
            follow.CameraDistance = distance;
            follow.Damping = new Vector3(0.1f, 0.25f, 0.3f);
            follow.AvoidObstacles.Enabled = true;
            follow.AvoidObstacles.CollisionFilter = ~0;
            follow.AvoidObstacles.IgnoreTag = "Player";
            follow.AvoidObstacles.CameraRadius = 0.2f;
            return vcam;
        }

        private static GameObject CreateEnemy(string name, Vector3 pos, float hp, bool boss)
        {
            var go = new GameObject(boss ? $"Chefe - {name}" : name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = boss ? 0.5f : 0.35f;
            if (boss) go.transform.localScale = Vector3.one * 1.3f;

            var color = boss ? new Color(0.35f, 0.1f, 0.15f) : new Color(0.25f, 0.28f, 0.32f);
            AttachVisual(go, EnemyVisualPrefab, Mat(boss ? "Chefe" : "Capanga", color, 0.2f), "Untagged", -1f);

            go.AddComponent<Health>().Configure(Team.Enemy, hp);
            go.AddComponent<Combatant>().Configure(name, boss);
            if (boss) go.AddComponent<BossBrain>();
            else go.AddComponent<EnemyBrain>();
            return go;
        }

        /// <summary>O chefe usa lentes no lugar dos olhos, como a vítima: dois pontos vermelhos acesos.</summary>
        private static void AddBossEyes(GameObject boss)
        {
            var glow = Mat("Lente acesa", new Color(1f, 0.1f, 0.05f), 0.9f);
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(4f, 0.3f, 0.1f));
            for (int i = -1; i <= 1; i += 2)
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Lente";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(boss.transform, false);
                eye.transform.localPosition = new Vector3(i * 0.045f, 0.62f, 0.11f);
                eye.transform.localScale = Vector3.one * 0.05f;
                eye.GetComponent<Renderer>().sharedMaterial = glow;
            }
            var l = PointLight("Brilho das lentes", Vector3.zero, new Color(1f, 0.15f, 0.05f), 1.5f, 3f);
            l.transform.SetParent(boss.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.62f, 0.3f);
        }

        private static void CreateCheckpoint(string id, Vector3 pos)
        {
            var go = new GameObject($"Checkpoint - {id}");
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(14f, 3f, 1f);
            go.AddComponent<Checkpoint>().Configure(id);
        }

        private static TriggerZone CreateTrigger(string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go.AddComponent<TriggerZone>();
        }

        // ---------------------------------------------------------------- Pistas

        /// <summary>
        /// Cria a pista (asset + interagível). Se <paramref name="host"/> for dado, a pista fica nele
        /// (ex.: falar com o Silva); senão, num gatilho invisível com um brilho fraco para guiar o olhar.
        /// </summary>
        private static GameObject CreateClue(string id, string title, string description, string verb,
            Vector3 pos, GameObject host, bool glow)
        {
            string path = $"{Root}/Data/Clues/Pista_{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<ClueData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ClueData>();
                EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
                AssetDatabase.CreateAsset(data, path);
            }
            data.id = id;
            data.title = title;
            data.description = description;
            data.sourceChapter = 1;
            EditorUtility.SetDirty(data);

            GameObject go = host;
            if (go == null)
            {
                go = new GameObject($"Pista - {title}");
                go.transform.position = pos;
            }
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = host != null ? new Vector3(0f, 1f, 0f) : Vector3.zero;
            box.size = new Vector3(1.2f, 1.6f, 1.2f);
            go.AddComponent<ClueObject>().Configure(data, verb);

            if (glow)
            {
                var l = PointLight("Brilho da pista", pos + Vector3.up * 0.4f, new Color(1f, 0.8f, 0.45f), 0.8f, 2.2f);
                l.transform.SetParent(go.transform, true);
            }
            return go;
        }

        // ---------------------------------------------------------------- Cutscenes

        private static Cutscene NewCutscene(Transform parent, string id, string title)
        {
            var go = new GameObject($"Cutscene - {title}");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Cutscene>();
            c.id = id;
            return c;
        }

        private static CutsceneShot ShotOf(float duration, Vector3 camFrom, Vector3 camTo, Vector3 lookFrom, Vector3 lookTo,
            string speaker, string line, float fov = 40f)
        {
            return new CutsceneShot
            {
                duration = duration, camFrom = camFrom, camTo = camTo, lookFrom = lookFrom, lookTo = lookTo,
                fov = fov, speaker = speaker, line = line
            };
        }

        private static CutsceneShot WithActor(this CutsceneShot s, Transform actor, Vector3 from, Vector3 to)
        {
            s.actor = actor;
            s.moveActor = true;
            s.actorFrom = from;
            s.actorTo = to;
            return s;
        }

        private static CutsceneShot WithTrigger(this CutsceneShot s, Transform actor, string trigger)
        {
            s.actor = actor;
            s.actorTrigger = trigger;
            return s;
        }

        private static Cutscene IntroCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_chegada", "Chegada");
            c.fadeInFromBlack = true;
            var walk1 = new Vector3(0f, 1f, -5.5f);
            c.shots = new[]
            {
                ShotOf(6f, new Vector3(0f, 9f, -14f), new Vector3(0f, 6.5f, -11f), new Vector3(0f, 2f, 8f), new Vector3(0f, 1.5f, 3f),
                    "Gabo", "A chuva em Baía Cinzenta não lavava nada. Só empurrava a sujeira de um lado para o outro.", 45f)
                    .WithActor(gabo, GaboStart, walk1),
                ShotOf(4.5f, new Vector3(-1.3f, 1.9f, -8f), new Vector3(-1.1f, 1.8f, -5.2f), new Vector3(1.6f, 1.4f, 2.2f), new Vector3(1.6f, 1.5f, 2.2f),
                    "Oficial Silva", "Você demorou, inspetor.")
                    .WithActor(gabo, walk1, GaboAfterIntro),
                ShotOf(5.5f, new Vector3(0.9f, 1.6f, -0.4f), new Vector3(1f, 1.65f, 0.1f), SilvaPos + new Vector3(0f, 1.5f, 0f), SilvaPos + new Vector3(0f, 1.55f, 0f),
                    "Gabo", "Pare aí. Fotografe a sola da sua bota. A chuva já levou metade do chão; não vamos inventar a outra metade.", 35f),
                ShotOf(5f, BodyPos + new Vector3(-1.8f, 0.7f, -2.2f), BodyPos + new Vector3(-1.3f, 0.55f, -1.6f), BodyPos + new Vector3(0f, 0.4f, 0f), BodyPos + new Vector3(0.1f, 0.35f, 0f),
                    "Oficial Silva", "Não achei tiro nem facada, senhor. Mas... olhe o rosto.", 35f),
                ShotOf(6f, GaboAfterIntro + new Vector3(0.5f, 0.75f, 1.8f), GaboAfterIntro + new Vector3(0.35f, 0.7f, 1.4f), GaboAfterIntro + new Vector3(0f, 0.65f, 0f), GaboAfterIntro + new Vector3(0f, 0.65f, 0f),
                    "Diretor Dantas (comunicador)", "Certifique-se de que tenha um culpado, e rápido. Você tem 24 horas antes que eu repasse o caso para a Divisão de IA.", 38f),
                ShotOf(4.5f, GaboAfterIntro + new Vector3(-0.6f, 1.2f, -2f), GaboAfterIntro + new Vector3(-0.4f, 1f, -1.2f), BodyPos + new Vector3(0f, 0.5f, 0f), BodyPos + new Vector3(0f, 0.5f, 0f),
                    "Gabo", "Vinte e quatro horas. O exame mais simples leva dois dias.", 45f),
            };
            return c;
        }

        private static Cutscene AmbushCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_emboscada", "Emboscada");
            var spotFrom = new Vector3(1.6f, 1f, 8.4f);
            var spot = new Vector3(1.2f, 1f, 9.4f);
            var camWall = new Vector3(6.9f, 3.1f, 9.2f);
            c.shots = new[]
            {
                ShotOf(4.5f, new Vector3(5f, 2.4f, 7.6f), new Vector3(5.4f, 2.7f, 8.4f), camWall, camWall,
                    "Gabo", "A câmera da parede girou. Se alguém assistia, agora sabe exatamente quando a polícia apagou a tela.", 35f)
                    .WithActor(gabo, spotFrom, spot),
                ShotOf(5f, new Vector3(0f, 1.6f, 10.6f), new Vector3(0f, 1.8f, 11.2f), new Vector3(0f, 1.4f, 20f), new Vector3(0f, 1.4f, 19f),
                    "Capanga", "Larga o que tirou do garoto, tira. Ninguém precisa saber o que tinha nos olhos dele.", 42f),
                ShotOf(4f, spot + new Vector3(0.7f, 0.7f, 2f), spot + new Vector3(0.5f, 0.65f, 1.5f), spot + new Vector3(0f, 0.6f, 0f), spot + new Vector3(0f, 0.6f, 0f),
                    "Gabo", "Silva, para trás da viatura. Isto aqui é comigo.", 38f),
            };
            return c;
        }

        private static Cutscene BossCutscene(Transform parent, Transform gabo, Transform boss)
        {
            var c = NewCutscene(parent, "cap01_vigia", "O Vigia");
            var g0 = new Vector3(0f, 1f, 30.5f);
            var g1 = new Vector3(0f, 1f, 32.5f);
            var head = BossPos + new Vector3(0f, 0.85f, 0f);
            c.shots = new[]
            {
                ShotOf(4.5f, new Vector3(0f, 3f, 26.5f), new Vector3(0f, 2.6f, 28.5f), BossPos + Vector3.up * 0.5f, BossPos + Vector3.up * 0.7f,
                    "Gabo", "O sinal termina aqui. Num galpão sem nome, debaixo de um neon que ninguém paga.", 45f)
                    .WithActor(gabo, g0, g1),
                ShotOf(4.5f, BossPos + new Vector3(1.4f, -0.3f, -3.6f), BossPos + new Vector3(0.9f, -0.2f, -2.9f), head, head,
                    "O Vigia das Lentes", "Você desligou a tela, inspetor. Que falta de educação com a plateia.", 40f)
                    .WithTrigger(boss, "Telegraph"),
                ShotOf(4f, head + new Vector3(0.35f, 0.05f, -1.4f), head + new Vector3(0.25f, 0.05f, -1.05f), head, head,
                    "O Vigia das Lentes", "Eu vejo tudo o que as lentes veem. E elas viram você chegar.", 30f),
                ShotOf(3.5f, g1 + new Vector3(-1.1f, 0.8f, 1.6f), g1 + new Vector3(-0.9f, 0.75f, 1.2f), g1 + new Vector3(0f, 0.6f, 0f), g1 + new Vector3(0f, 0.6f, 0f),
                    "Gabo", "Então elas vão ver você cair.", 38f),
            };
            return c;
        }

        private static Cutscene EndingCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_pendrive", "Pendrive");
            c.fadeOutToBlack = true;
            var phone = PayphonePos + new Vector3(0f, 1.2f, 0f);
            var g0 = PayphonePos + new Vector3(2.6f, 1f, 0.4f);
            var g1 = PayphonePos + new Vector3(1.2f, 1f, 0.2f);
            c.shots = new[]
            {
                ShotOf(5f, PayphonePos + new Vector3(2.2f, 1.6f, -1.8f), PayphonePos + new Vector3(1.6f, 1.4f, -1.1f), phone, phone,
                    "Gabo", "Um pendrive. Esquecido na cabine, como se alguém quisesse que eu o achasse.", 38f)
                    .WithActor(gabo, g0, g1),
                ShotOf(4.5f, PayphonePos + new Vector3(0.4f, 1.7f, -0.9f), PayphonePos + new Vector3(0.45f, 1.65f, -0.6f), g1 + new Vector3(0f, 0.6f, 0f), g1 + new Vector3(0f, 0.6f, 0f),
                    "???", "Olá, Gabriel. Eu estava esperando você.", 35f),
                ShotOf(6f, PayphonePos + new Vector3(3.5f, 2f, -4f), new Vector3(0f, 9f, 30f), g1, g1,
                    "Aria", "Meu nome é Aria. E o homem da sua fotografia... ainda não terminou de olhar para você.", 45f),
                ShotOf(3.5f, new Vector3(0f, 9f, 30f), new Vector3(0f, 12f, 26f), new Vector3(0f, 1f, 40f), new Vector3(0f, 1f, 40f),
                    "", "ECOS DE BAÍA CINZENTA  ·  CAPÍTULO 1 — OLHOS DE VIDRO", 50f),
            };
            return c;
        }

        // ---------------------------------------------------------------- Materiais e utilidades

        private static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Material Mat(string name, Color color, float smoothness)
        {
            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Cópia de um material ambientCG com repetição de textura própria (o cubo/plano tem UV 0..1).
        /// <paramref name="wet"/> deixa o asfalto brilhante, como molhado. Sem o material, cai para uma cor lisa.
        /// </summary>
        private static Material TiledMat(string source, Vector2 tiling, Color fallback, bool wet = false)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{AmbientCgMats}/{source}.mat");
            if (src == null) return Mat(source, fallback, wet ? 0.8f : 0.3f);

            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/{source}_{tiling.x:0.#}x{tiling.y:0.#}{(wet ? "_molhado" : "")}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            var mat = new Material(src);
            mat.SetTextureScale("_BaseMap", tiling);
            if (wet)
            {
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_MetallicGlossMap", null);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.78f);
                mat.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.6f));
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
