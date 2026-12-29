using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ecos.Audio;
using Ecos.CameraRig;
using Ecos.Chapter;
using Ecos.Cinematics;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Dialogue;
using Ecos.Fx;
using Ecos.Investigation;
using Ecos.Items;
using Ecos.Level;
using Ecos.Player;
using Ecos.Save;
using Ecos.Tools;
using Ecos.UI;
using Ecos.Weapons;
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
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Marca no YAML da cena; subir quando o layout mudar para regenerar sozinho.</summary>
        private const string SceneMarker = "_Capitulo01_v21";

        static PrototypeSceneBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath) && File.ReadAllText(ScenePath).Contains(SceneMarker)) return;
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
        public const string BossVisualPrefab = Root + "/Prefabs/Chefe_Visual.prefab";

        // Pontos-chave do roteiro (mundo). O Gabo entra pelo sul (z negativo) e avança para o norte.
        private static readonly Vector3 GaboStart = new(0f, 1f, -9f);
        private static readonly Vector3 GaboAfterIntro = new(0.3f, 1f, -1.5f);
        private static readonly Vector3 SilvaPos = new(1.6f, 0f, 2.2f);
        private static readonly Vector3 BodyPos = new(5.6f, 0f, 6.4f);
        private static readonly Vector3 PayphonePos = Cap01Blueprint.Payphone;
        private static readonly Vector3 BossPos = new(0f, 1.3f, 39f);
        private const float BarrierZ = 12f;

        [MenuItem("Ecos/Configurar URP")]
        public static void SetupUrp()
        {
            const string assetPath = Root + "/Settings/URP_Pipeline.asset";
            const string rendererPath = Root + "/Settings/URP_Renderer.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, assetPath);
            }

            // O Create() e o asset já commitado deixam duas coisas no padrão errado: sem o
            // PostProcessData o URP desliga o pós-processamento inteiro (o noir e o Foco não
            // renderizam), e sem estas flags os spots do cenário não projetam sombra.
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (data != null && data.postProcessData == null)
            {
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                EditorUtility.SetDirty(data);
            }
            if (!pipeline.supportsAdditionalLightShadows || !pipeline.supportsSoftShadows)
            {
                var so = new SerializedObject(pipeline);
                so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                so.FindProperty("m_SoftShadowsSupported").boolValue = true;
                so.FindProperty("m_AnyShadowsSupported").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            // Espaço Linear: em Gamma as luzes somam errado e o contraste noir vira cinza chapado.
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            // Rua com poste, neon e viatura juntos: com 4 luzes por objeto alguma apagava de repente.
            if (pipeline.maxAdditionalLightsCount < 8)
            {
                pipeline.maxAdditionalLightsCount = 8;
                EditorUtility.SetDirty(pipeline);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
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
            var player = BuildPlayable(Cap01Blueprint.Build(), out var scene, out _);
            BuildCap01Effects();
            new GameObject("_Ferramentas (tour de prints)").AddComponent<ScreenshotTour>();

            // Pessoas na cena
            var silva = CreateNpc("Oficial Silva", SilvaPos, 200f, new Color(0.16f, 0.22f, 0.38f), null);
            CreateNpc("Vítima", BodyPos, -90f, new Color(0.45f, 0.55f, 0.75f), "Die");

            // Investigação: pistas do Capítulo 1 (Olhos de Vidro)
            CreateClue("corpo_lentes", "Corpo com lentes",
                "No lugar dos olhos, duas lentes de câmera analógicas. Elas ainda focam. Cortes curtos de lâmina e selante biológico na pele.",
                "Examinar", BodyPos + new Vector3(0f, 0.6f, 0f), null, true, BodyLines);
            CreateClue("transmissor_nuca", "Transmissor na nuca",
                "Um fio fino sai da nuca até um módulo sob a gola. A luz pisca quando a lente foca. Alguém pode estar assistindo.",
                "Examinar", BodyPos + new Vector3(0.3f, 0.5f, 1.1f), null, true, TransmitterLines);
            CreateClue("foto_parque", "Fotografia no bolso",
                "Papel fotográfico de verdade. Um parque ensolarado, um menino de cinco anos com sorvete. O menino é o Gabo. Atrás dele, desfocado: o pai.",
                "Falar com Silva", SilvaPos + new Vector3(0f, 1f, 0f), silva, false, PhotoLines);
            var pendrive = CreateClue("pendrive_cabine", "Pendrive na cabine",
                "Esquecido na cabine telefônica. Algo dentro dele está... acordado.",
                "Examinar", PayphonePos + new Vector3(0.6f, 1.1f, 0f), null, true);

            // Primeiros socorros: um item por trecho do capítulo (cena do crime, beco, antes e dentro da arena)
            CreatePickup(FirstAidItem.Painkiller, 1, new Vector3(-4.2f, 0f, 7.2f));
            CreatePickup(FirstAidItem.Bandage, 1, new Vector3(5.5f, 0f, 15.5f));
            CreatePickup(FirstAidItem.Painkiller, 2, new Vector3(-5f, 0f, 27.5f));
            CreatePickup(FirstAidItem.Bandage, 1, new Vector3(6.5f, 0f, 38.5f));

            // Munição: uma caixa por arma, onde a luta pede aquela arma.
            CreateAmmo("Munição da escopeta (beco)", new Vector3(3.6f, 0f, 16f), 1, 10);
            CreateAmmo("Munição da submetralhadora (beco)", new Vector3(-3.4f, 0f, 18.5f), 2, 45);
            CreateAmmo("Munição da pistola (galpão)", new Vector3(3.3f, 0f, 33.6f), 0, 24);
            CreateAmmo("Munição da escopeta (galpão)", new Vector3(-4.4f, 0f, 40.5f), 1, 10);

            // Armas achadas: brancas no começo, de fogo onde a luta aperta (PrototypeSceneBuilder.Weapons.cs).
            PlaceWeaponPickups();

            // Ação: barreira, checkpoints, capangas, gatilho da arena e o chefe
            var barrier = BuildBarrier();
            CreateCheckpoint("beco", new Vector3(0f, 1f, BarrierZ + 2f));
            var gang = new[]
            {
                CreateEnemy("Capanga", new Vector3(-2.5f, 1f, 19f), 40f, false),
                CreateEnemy("Capanga", new Vector3(0f, 1f, 21f), 40f, false),
                CreateEnemy("Capanga armado", new Vector3(2.5f, 1f, 23.5f), 55f, false, gunner: true),
            };
            // Segunda onda: o galpão é a aula de cobertura, e o chefe só entra quando ela cai.
            var warehouse = new[]
            {
                CreateEnemy("Capanga armado", new Vector3(-5.4f, 1f, 34.5f), 55f, false, gunner: true),
                CreateEnemy("Capanga armado", new Vector3(4.6f, 1f, 38f), 55f, false, gunner: true),
                CreateEnemy("Capanga armado", new Vector3(-1.4f, 1f, 43.2f), 55f, false, gunner: true),
            };
            CreateCoverSpots();
            CreateCheckpoint("arena", new Vector3(0f, 1f, 28.5f));
            var arena = CreateTrigger("Gatilho - arena", new Vector3(0f, 1.5f, 30.5f), new Vector3(20.4f, 3f, 2f)); // largura do galpão: não dá para contornar
            var boss = CreateEnemy("O Vigia das Lentes", BossPos, 220f, true);
            AddBossEyes(boss);

            // Mecânicas abertas: vitrine opcional (itens, portas, quebra-cabeças, furtividade, pistas extras)
            BuildMechanicsShowcase(player);

            // Cutscenes e roteiro
            var cutRoot = new GameObject("_Cutscenes").transform;
            var intro = IntroCutscene(cutRoot, player.transform);
            var ambush = AmbushCutscene(cutRoot, player.transform);
            var bossCut = BossCutscene(cutRoot, player.transform, boss.transform);
            var ending = EndingCutscene(cutRoot, player.transform);

            foreach (var g in gang) g.SetActive(false);
            boss.SetActive(false);
            pendrive.SetActive(false);
            new GameObject(SceneMarker).AddComponent<Cap01Director>()
                .Configure(intro, ambush, bossCut, ending, pendrive, gang, boss, barrier, arena, warehouse);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ecos] Cena criada em {ScenePath}. Aperte Play.");
        }

        /// <summary>Cena jogável só com a planta e a base do jogo (ver <see cref="LevelTemplates"/>).</summary>
        public static UnityEngine.SceneManagement.Scene BuildLevel(LevelBlueprint bp)
        {
            BuildPlayable(bp, out var scene, out _);
            return scene;
        }

        /// <summary>
        /// Base de qualquer nível: cenário da planta, clima, Gabo com câmera e arsenal, HUD, efeitos e som.
        /// Falta só o que é da história (gente, pistas, inimigos, roteiro).
        /// </summary>
        private static GameObject BuildPlayable(LevelBlueprint bp, out UnityEngine.SceneManagement.Scene scene, out GameObject systems)
        {
            SetupUrp();
            EnsureCharacterPrefabs();
            MaterialGenerator.GenerateAll();
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildAtmosphere(bp);
            WriteBlueprint(bp);

            var player = BuildPlayer(bp, out var camTarget);
            var (tracerMat, sparkMat, holeMat) = BuildFxMaterials();
            player.GetComponent<Arsenal>().Configure(tracerMat);
            var lockOn = player.GetComponent<LockOnTargeting>();
            var cutsceneCam = BuildCameras(player, camTarget, lockOn);
            BuildPostProcessing(player.GetComponent<FocusAbility>());

            // Sistemas
            systems = new GameObject("_Sistemas");
            systems.AddComponent<TimeController>();
            systems.AddComponent<GameManager>();
            systems.AddComponent<CaseFile>();
            systems.AddComponent<DialogueRunner>();
            var checkpoints = systems.AddComponent<CheckpointManager>();
            SetBool(checkpoints, "loadOnStart", false); // POC: o capítulo sempre começa do início
            var hud = systems.AddComponent<PrototypeHud>();
            hud.Configure(
                player.GetComponent<Health>(), player.GetComponent<FocusAbility>(), lockOn,
                player.GetComponent<Interactor>(), player.GetComponent<Arsenal>());
            hud.ConfigureFirstAid(player.GetComponent<FirstAidKit>());
            hud.ConfigureLastStand(player.GetComponent<LastStand>());
            hud.ConfigureCover(player.GetComponent<PlayerCover>());
            hud.ConfigureGrenades(player.GetComponent<GrenadeThrower>());
            hud.ConfigurePortrait(AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Sprites/Portrait_Gabo.png"));
            systems.AddComponent<Impacts>().Configure(sparkMat);
            systems.AddComponent<Tracers>().Configure(tracerMat);
            systems.AddComponent<BulletHoles>().Configure(holeMat);
            systems.AddComponent<SlowMotionAudio>();
            BuildEffects(systems);
            BuildClimate(systems, bp);
            systems.AddComponent<TutorialHints>();
            systems.AddComponent<HintDirector>().Configure(
                player.GetComponent<Health>(), player.GetComponent<FocusAbility>(), player.GetComponent<PlayerCover>());
            systems.AddComponent<CutscenePlayer>().Configure(cutsceneCam);
            systems.AddComponent<SfxBank>().Configure(
                Clips("Audio/SFX/Foley/knifeSlice.ogg", "Audio/SFX/Foley/knifeSlice2.ogg",
                    "Audio/SFX/Foley/drawKnife1.ogg", "Audio/SFX/Foley/drawKnife2.ogg"),
                Clips("Audio/SFX/Foley/chop.ogg", "Audio/SFX/Foley/metalPot1.ogg",
                    "Audio/SFX/Foley/metalPot2.ogg", "Audio/SFX/Foley/metalPot3.ogg"),
                Clips("Audio/SFX/Foley/metalLatch.ogg", "Audio/SFX/Foley/metalClick.ogg"),
                Clips("Audio/SFX/Foley/cloth1.ogg", "Audio/SFX/Foley/cloth2.ogg", "Audio/SFX/Foley/cloth3.ogg"),
                Clips("Audio/SFX/Foley/bookFlip1.ogg", "Audio/SFX/Foley/bookFlip2.ogg", "Audio/SFX/Foley/metalClick.ogg"),
                Clips("Audio/SFX/Weapons/gunshot_01.ogg", "Audio/SFX/Weapons/gunfire_burst.ogg"),
                Clips("Audio/SFX/Foley/metalLatch.ogg", "Audio/SFX/Foley/metalClick.ogg"));
            AddMechanicSystems(systems);
            return player;
        }

        /// <summary>
        /// Gera os prefabs dos personagens (CharacterPrefabBuilder) se esse gerador existir no projeto.
        /// Chamado por reflexão para não depender da ordem dos PRs.
        /// </summary>
        private static void EnsureCharacterPrefabs()
        {
            var type = System.Type.GetType("Ecos.Editor.CharacterPrefabBuilder, EcosDeBaiaCinzenta.Editor");
            var method = type?.GetMethod("Build",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method == null) return;
            method.Invoke(null, null);
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------- Personagens

        private static GameObject BuildPlayer(LevelBlueprint bp, out Transform camTarget)
        {
            var player = new GameObject("Gabo") { tag = "Player" };
            player.transform.SetPositionAndRotation(bp.Spawn, Quaternion.Euler(0f, bp.SpawnYaw, 0f));
            var cc = player.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = 0.35f;
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            AttachVisual(player, PlayerVisualPrefab, Mat("Gabo", new Color(0.64f, 0.56f, 0.44f), 0.18f), "Player", -1f);
            AttachWeapon(player.transform.Find("Visual")?.gameObject, "hand_r", "service_pistol");

            var rim = PointLight("Recorte do Gabo", Vector3.zero, new Color(0.5f, 0.72f, 1f), 1f, 2.8f);
            rim.transform.SetParent(player.transform, false);
            rim.transform.localPosition = new Vector3(0f, 0.35f, -0.7f);

            player.AddComponent<Health>().Configure(Team.Player, 100f);
            player.AddComponent<LockOnTargeting>();
            player.AddComponent<FocusAbility>();
            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerFootsteps>().Configure(
                Clips("Audio/SFX/Foley/footstep00.ogg", "Audio/SFX/Foley/footstep01.ogg",
                    "Audio/SFX/Foley/footstep02.ogg", "Audio/SFX/Foley/footstep03.ogg",
                    "Audio/SFX/Foley/footstep04.ogg", "Audio/SFX/Foley/footstep05.ogg",
                    "Audio/SFX/Foley/footstep06.ogg", "Audio/SFX/Foley/footstep07.ogg",
                    "Audio/SFX/Foley/footstep08.ogg", "Audio/SFX/Foley/footstep09.ogg"),
                Clips("Audio/SFX/Footsteps/metal_steps_08.ogg", "Audio/SFX/Footsteps/metal_steps_12.ogg",
                    "Audio/SFX/Footsteps/metal_steps_16.ogg", "Audio/SFX/Footsteps/metal_steps_20.ogg",
                    "Audio/SFX/Footsteps/metal_steps_24.ogg"));
            player.AddComponent<MeleeWeaponHolder>();
            player.AddComponent<MeleeCombat>();
            player.AddComponent<Arsenal>();
            SetLoadout(player.GetComponent<Arsenal>(), EnsureWeaponData());
            player.AddComponent<Interactor>();
            player.AddComponent<FirstAidKit>();
            player.AddComponent<LastStand>();
            player.AddComponent<PlayerCover>();
            player.AddComponent<GrenadeThrower>();
            AddPlayerMechanics(player);

            camTarget = new GameObject("Alvo da Câmera").transform;
            camTarget.SetParent(player.transform, false);
            camTarget.localPosition = new Vector3(0f, 0.72f, 0f);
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
                // O pivô do manequim fica no quadril: mede o ponto mais baixo para assentar os pés no chão.
                visual.transform.localPosition = new Vector3(0f, footOffset - LowestPoint(prefab), 0f);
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
            visual.AddComponent<VisualFootAlign>();
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = tag;
        }

        /// <summary>Ponto mais baixo do prefab, para compensar o pivô no quadril.</summary>
        private static float LowestPoint(GameObject prefab)
        {
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return 0f;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.min.y;
        }

        /// <summary>Coloca a pistola na mão direita do modelo animado (se o osso existir).</summary>
        private static void AttachWeapon(GameObject visualRoot, string boneName, string modelName)
        {
            if (visualRoot == null) return;
            var bone = visualRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == boneName);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDir}/{modelName}/{modelName}_1k.gltf");
            if (bone == null || asset == null) return;

            var gun = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            gun.name = "Pistola (mão)";
            gun.transform.SetParent(bone, false);
            gun.transform.localPosition = Vector3.zero;
            gun.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            gun.transform.localScale = Vector3.one;
            foreach (var c in gun.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in gun.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Player";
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
            cam.farClipPlane = 130f;
            cam.nearClipPlane = 0.08f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<CameraShake>();
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f);
            camGo.transform.position = player.transform.TransformPoint(new Vector3(0f, 2f, -4f));

            var explore = VirtualCamera("CM Explorar", camTarget, 50f, 4.3f, 0.85f, 10);
            var combat = VirtualCamera("CM Combate", camTarget, 47f, 5.1f, 0.65f, 5);
            player.AddComponent<CameraTargetRig>().Configure(camTarget, explore, combat, lockOn, player.GetComponent<Arsenal>());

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
            follow.ShoulderOffset = new Vector3(0.5f, 0.15f, 0f);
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

        private static GameObject CreateEnemy(string name, Vector3 pos, float hp, bool boss, bool gunner = false)
        {
            var go = new GameObject(boss ? $"Chefe - {name}" : name);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = boss ? 0.5f : 0.35f;
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            if (boss) go.transform.localScale = Vector3.one * 1.3f;

            var color = boss ? new Color(0.35f, 0.1f, 0.15f) : new Color(0.25f, 0.28f, 0.32f);
            AttachVisual(go, boss ? BossVisualPrefab : EnemyVisualPrefab, Mat(boss ? "Chefe" : "Capanga", color, 0.2f), "Untagged", -1f);

            go.AddComponent<Health>().Configure(Team.Enemy, hp);
            go.AddComponent<Combatant>().Configure(name, boss);
            if (boss) go.AddComponent<BossBrain>();
            else if (gunner) go.AddComponent<EnemyGunner>();
            else go.AddComponent<EnemyBrain>();
            AddEnemyMechanics(go, boss);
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
            box.size = new Vector3(16f, 3f, 1f);
            go.AddComponent<Checkpoint>().Configure(id);
        }

        /// <summary>Pontos de cobertura atrás dos caixotes e barreiras do galpão e do beco.</summary>
        private static void CreateCoverSpots()
        {
            Vector3[] spots =
            {
                new(-4.6f, 0f, 38.2f),  // atrás do caixote da esquerda
                new(4.6f, 0f, 33.5f),   // atrás do caixote da direita
                new(-4.0f, 0f, 34.3f),  // atrás da barreira esquerda
                new(4.0f, 0f, 37.3f),   // atrás da barreira direita
                new(5.4f, 0f, 44.1f),   // atrás do caixote plástico do fundo
                new(4.6f, 0f, 17.5f),   // beco: pilha da direita
                new(-4.6f, 0f, 23.2f),  // beco: pilha da esquerda
            };
            foreach (var pos in spots)
            {
                var go = new GameObject("Cobertura");
                go.transform.position = pos;
                go.AddComponent<CoverSpot>();
            }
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
            Vector3 pos, GameObject host, bool glow, DialogueLine[] lines = null)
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
            go.AddComponent<ClueObject>().Configure(data, verb, lines);

            if (glow)
            {
                var l = PointLight("Brilho da pista", pos + Vector3.up * 0.4f, new Color(1f, 0.8f, 0.45f), 0.8f, 2.2f);
                l.transform.SetParent(go.transform, true);
            }
            return go;
        }

        // ---------------------------------------------------------------- Utilidades

        private static AudioClip[] Clips(params string[] relativePaths)
        {
            var list = new List<AudioClip>(relativePaths.Length);
            foreach (var relative in relativePaths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/{relative}");
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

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

        /// <summary>As três armas do capítulo, em assets ajustáveis sem recompilar.</summary>
        private static WeaponData[] EnsureWeaponData()
        {
            var pistol = WeaponAsset("Pistola45", w =>
            {
                w.displayName = "Pistola .45";
                w.shortName = "PST";
                w.damage = 26f; w.pellets = 1; w.range = 60f; w.roundsPerMinute = 270f;
                w.automatic = false; w.magazineSize = 12; w.reloadSeconds = 1.35f; w.startReserve = 60;
                w.baseSpreadDegrees = 0.7f; w.spreadPerShot = 0.9f; w.maxSpreadDegrees = 6f;
                w.spreadRecoveryPerSecond = 8f; w.recoilPitch = 1.4f; w.recoilYaw = 0.35f;
                w.impactForce = 5f; w.shake = 0.045f;
                w.falloffStart = 25f; w.falloffEnd = 55f; w.falloffFloor = 0.72f;
            });

            var shotgun = WeaponAsset("Escopeta", w =>
            {
                w.displayName = "Escopeta curta";
                w.shortName = "ESC";
                w.damage = 15f; w.pellets = 8; w.range = 26f; w.roundsPerMinute = 68f;
                w.automatic = false; w.magazineSize = 6; w.reloadSeconds = 2.4f; w.startReserve = 18;
                w.baseSpreadDegrees = 3.4f; w.spreadPerShot = 1.8f; w.maxSpreadDegrees = 9f;
                w.spreadRecoveryPerSecond = 5f; w.recoilPitch = 4.4f; w.recoilYaw = 1.1f;
                w.impactForce = 14f; w.shake = 0.09f;
                w.falloffStart = 6f; w.falloffEnd = 20f; w.falloffFloor = 0.25f;
            });

            var smg = WeaponAsset("Submetralhadora", w =>
            {
                w.displayName = "Submetralhadora";
                w.shortName = "SMG";
                w.damage = 15f; w.pellets = 1; w.range = 45f; w.roundsPerMinute = 780f;
                w.automatic = true; w.magazineSize = 30; w.reloadSeconds = 1.9f; w.startReserve = 90;
                w.baseSpreadDegrees = 1.4f; w.spreadPerShot = 0.5f; w.maxSpreadDegrees = 7f;
                w.spreadRecoveryPerSecond = 9f; w.recoilPitch = 0.85f; w.recoilYaw = 0.45f;
                w.impactForce = 3f; w.shake = 0.035f;
                w.falloffStart = 10f; w.falloffEnd = 34f; w.falloffFloor = 0.45f;
            });

            ConfigureStarterWeapons(pistol, shotgun, smg);
            AssetDatabase.SaveAssets();
            return new[] { pistol, shotgun, smg };
        }

        /// <summary>Cria ou reescreve o asset da arma (o gerador é a fonte da verdade).</summary>
        private static WeaponData WeaponAsset(string file, System.Action<WeaponData> setup)
        {
            string dir = Root + "/Data/Weapons";
            EnsureFolder(dir);
            string path = $"{dir}/{file}.asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(data, path);
            }
            setup(data);
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>Grava o arsenal no componente do jogador (array serializado na cena).</summary>
        private static void SetLoadout(Arsenal arsenal, WeaponData[] loadout)
        {
            var so = new SerializedObject(arsenal);
            var prop = so.FindProperty("loadout");
            if (prop == null) return;
            prop.arraySize = loadout.Length;
            for (int i = 0; i < loadout.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = loadout[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static (Material tracer, Material spark, Material hole) BuildFxMaterials() =>
            (UnlitMat("Traco do tiro", new Color(1f, 0.86f, 0.55f), "Universal Render Pipeline/Unlit"),
             UnlitMat("Faisca do impacto", new Color(1f, 0.78f, 0.42f), "Universal Render Pipeline/Particles/Unlit"),
             UnlitMat("Buraco de bala", new Color(0.02f, 0.02f, 0.02f), "Universal Render Pipeline/Unlit"));

        /// <summary>Material simples cujo shader fica referenciado pela cena (não é removido no build).</summary>
        private static Material UnlitMat(string name, Color color, string shaderName)
        {
            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                // Shader e cor são do gerador: reaproveitar sem reaplicar escondia a mudança
                // (trocava a cor no MaterialGenerator, rebuildava e o jogo ficava igual).
                var wanted = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
                if (wanted != null && mat.shader != wanted) mat.shader = wanted;
                mat.SetColor("_BaseColor", color);
                mat.SetColor("_Color", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }
            var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material Mat(string name, Color color, float smoothness)
        {
            string dir = Root + "/Materials/Prototipo";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                EditorUtility.SetDirty(mat);
                return mat;
            }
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
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader != null)
            {
                // O clone vem do material ambientCG: se o gerador mudou a textura ou o brilho,
                // o clone tem de acompanhar (antes só o tiling era reaplicado).
                if (src.HasProperty("_BaseMap")) existing.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                if (src.HasProperty("_BumpMap")) existing.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                if (src.HasProperty("_Smoothness")) existing.SetFloat("_Smoothness", src.GetFloat("_Smoothness"));
                existing.SetTextureScale("_BaseMap", tiling);
                if (wet) Wet(existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var mat = new Material(src);
            mat.SetTextureScale("_BaseMap", tiling);
            if (wet) Wet(mat);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Asfalto molhado: sem mapa metálico, liso e claro o bastante para espelhar o neon.</summary>
        private static void Wet(Material mat)
        {
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_MetallicGlossMap", null);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.78f);
            mat.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.6f));
        }
    }
}
