using System.IO;
using Ecos.CameraRig;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using Ecos.Player;
using Ecos.Save;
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
    /// Gera a cena protótipo "A Chuva" (Parte I) com tudo ligado: URP, Gabo, câmeras
    /// Cinemachine, sistemas, pistas, capangas e um chefe de teste.
    /// Menu: Ecos ▸ Criar cena protótipo. O build da nuvem também roda isto antes de compilar,
    /// então a cena sempre bate com o código.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/Cap01_AChuva.unity";

        /// <summary>Se a tarefa de assets criar este prefab (modelo animado do Gabo), ele substitui a cápsula.</summary>
        public const string PlayerVisualPrefab = Root + "/Prefabs/Gabo_Visual.prefab";
        public const string EnemyVisualPrefab = Root + "/Prefabs/Capanga_Visual.prefab";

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
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildAtmosphere();
            BuildStreet();

            var player = BuildPlayer(out var camTarget);
            var lockOn = player.GetComponent<LockOnTargeting>();
            BuildCameras(player, camTarget, lockOn);

            // Sistemas
            var systems = new GameObject("_Sistemas");
            systems.AddComponent<TimeController>();
            systems.AddComponent<GameManager>();
            systems.AddComponent<CaseFile>();
            systems.AddComponent<CheckpointManager>();
            systems.AddComponent<PrototypeHud>().Configure(
                player.GetComponent<Health>(), player.GetComponent<FocusAbility>(), lockOn);

            // Investigação: pistas do Capítulo 1
            CreateClue("corpo_lentes", "Corpo com lentes",
                "No lugar dos olhos, duas lentes de vidro. Alguém queria que ela continuasse vendo.",
                new Vector3(3f, 0.25f, 5f), PrimitiveType.Cube);
            CreateClue("pendrive_cabine", "Pendrive na cabine",
                "Esquecido na cabine telefônica. Algo dentro dele está... acordado.",
                new Vector3(-4f, 1f, 7f), PrimitiveType.Cylinder);

            // Ação: checkpoint, capangas e um chefe de teste (não canônico, só para testar a luta)
            CreateCheckpoint("beco", new Vector3(0f, 1f, 12f));
            CreateEnemy("Capanga", new Vector3(-3f, 1f, 20f), 40f, false);
            CreateEnemy("Capanga", new Vector3(0f, 1f, 22f), 40f, false);
            CreateEnemy("Capanga", new Vector3(3f, 1f, 20f), 40f, false);
            CreateCheckpoint("arena", new Vector3(0f, 1f, 28f));
            CreateEnemy("Chefe de teste", new Vector3(0f, 1f, 38f), 220f, true);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ecos] Cena criada em {ScenePath}. Aperte Play.");
        }

        /// <summary>
        /// Gera os prefabs dos personagens (tarefa de assets, CharacterPrefabBuilder) se esse
        /// gerador existir no projeto. Chamado por reflexão para não depender da ordem dos PRs.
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

        private static void BuildAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.18f, 0.2f, 0.24f);
            RenderSettings.fogDensity = 0.035f;

            var moon = new GameObject("Luz da Lua").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 0.8f);
            moon.intensity = 0.4f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Neon("Neon Aeterna", new Vector3(4f, 3f, 6f), new Color(1f, 0.2f, 0.6f));
            Neon("Neon do beco", new Vector3(-4f, 3f, 20f), new Color(0.2f, 0.9f, 1f));
            Neon("Neon da arena", new Vector3(0f, 5f, 38f), new Color(1f, 0.35f, 0.1f));
        }

        private static void Neon(string name, Vector3 pos, Color color)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = 3f;
            l.range = 12f;
            l.transform.position = pos;
        }

        private static void BuildStreet()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Rua (asfalto molhado)";
            ground.transform.position = new Vector3(0f, 0f, 20f);
            ground.transform.localScale = new Vector3(3f, 1f, 6f);
            ground.GetComponent<Renderer>().sharedMaterial = Mat("Asfalto", new Color(0.12f, 0.12f, 0.14f), 0.85f);

            // Contêineres dos dois lados (Vila da Ferrugem em blocos cinza)
            var wallMat = Mat("Conteiner", new Color(0.32f, 0.22f, 0.18f), 0.3f);
            for (int i = 0; i < 6; i++)
            {
                Block($"Contêiner E{i}", new Vector3(-9f, 1.5f, i * 8f), new Vector3(4f, 3f, 7f), wallMat);
                Block($"Contêiner D{i}", new Vector3(9f, 1.5f, i * 8f), new Vector3(4f, 3f, 7f), wallMat);
            }
            Block("Fundo da arena", new Vector3(0f, 2f, 46f), new Vector3(20f, 4f, 1f), wallMat);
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

        private static GameObject BuildPlayer(out Transform camTarget)
        {
            var player = new GameObject("Gabo") { tag = "Player" };
            player.transform.position = new Vector3(0f, 1f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = 0.35f;

            AttachVisual(player, PlayerVisualPrefab, Mat("Gabo", new Color(0.55f, 0.5f, 0.42f), 0.2f), "Player");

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
        private static void AttachVisual(GameObject owner, string prefabPath, Material fallbackMat, string tag)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject visual;
            if (prefab != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                visual.transform.SetParent(owner.transform, false);
                visual.transform.localPosition = new Vector3(0f, -1f, 0f); // pés no chão do CharacterController
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(owner.transform, false);
                visual.GetComponent<Renderer>().sharedMaterial = fallbackMat;
            }
            visual.name = "Visual";
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = tag;
        }

        private static void BuildCameras(GameObject player, Transform camTarget, LockOnTargeting lockOn)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(0f, 3f, -4f);

            var explore = VirtualCamera("CM Explorar", camTarget, 55f, 3.8f, 1f, 10);
            var combat = VirtualCamera("CM Combate", camTarget, 60f, 5.5f, 0.5f, 5);
            player.AddComponent<CameraTargetRig>().Configure(camTarget, explore, combat, lockOn);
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

        private static void CreateEnemy(string name, Vector3 pos, float hp, bool boss)
        {
            var go = new GameObject(boss ? $"Chefe - {name}" : name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = go.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = boss ? 0.5f : 0.35f;
            if (boss) go.transform.localScale = Vector3.one * 1.3f;

            var color = boss ? new Color(0.35f, 0.1f, 0.15f) : new Color(0.25f, 0.28f, 0.32f);
            AttachVisual(go, EnemyVisualPrefab, Mat(boss ? "Chefe" : "Capanga", color, 0.2f), "Untagged");

            go.AddComponent<Health>().Configure(Team.Enemy, hp);
            go.AddComponent<Combatant>().Configure(name, boss);
            if (boss) go.AddComponent<BossBrain>();
            else go.AddComponent<EnemyBrain>();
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

        private static void CreateClue(string id, string title, string description, Vector3 pos, PrimitiveType shape)
        {
            string path = $"{Root}/Data/Clues/Pista_{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<ClueData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ClueData>();
                data.id = id;
                data.title = title;
                data.description = description;
                data.sourceChapter = 1;
                EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
                AssetDatabase.CreateAsset(data, path);
            }

            var go = GameObject.CreatePrimitive(shape);
            go.name = $"Pista - {title}";
            go.transform.position = pos;
            go.transform.localScale = shape == PrimitiveType.Cube ? new Vector3(1.8f, 0.5f, 0.6f) : new Vector3(0.6f, 1f, 0.6f);
            go.GetComponent<Renderer>().sharedMaterial = Mat("Pista", new Color(0.9f, 0.8f, 0.4f), 0.6f);
            var clue = go.AddComponent<ClueObject>();
            var so = new SerializedObject(clue);
            so.FindProperty("clue").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
