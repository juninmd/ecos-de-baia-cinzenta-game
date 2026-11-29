using System.IO;
using Ecos.CameraRig;
using Ecos.Core;
using Ecos.Investigation;
using Ecos.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ecos.Editor
{
    /// <summary>
    /// Gera a cena protótipo "A Chuva" (Parte I) com tudo ligado:
    /// URP, jogador, câmera, GameManager, dossiê e duas pistas.
    /// Menu: Ecos ▸ Criar cena protótipo.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/Cap01_AChuva.unity";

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
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SetupUrp();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Clima noir: céu escuro, neblina densa, luz fria.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.18f, 0.2f, 0.24f);
            RenderSettings.fogDensity = 0.04f;

            var moon = new GameObject("Luz da Lua").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 0.8f);
            moon.intensity = 0.4f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var neon = new GameObject("Neon Aeterna").AddComponent<Light>();
            neon.type = LightType.Point;
            neon.color = new Color(1f, 0.2f, 0.6f);
            neon.intensity = 3f;
            neon.range = 10f;
            neon.transform.position = new Vector3(4f, 3f, 6f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Rua (asfalto molhado)";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);

            // Jogador
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Gabo";
            Object.DestroyImmediate(player.GetComponent<Collider>());
            player.transform.position = new Vector3(0f, 1f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = 0.35f;
            player.AddComponent<PlayerController>();
            player.AddComponent<Interactor>();

            // Câmera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<ThirdPersonCamera>().SetTarget(player.transform);
            camGo.transform.position = new Vector3(0f, 3f, -4f);

            // Sistemas
            var systems = new GameObject("_Sistemas");
            systems.AddComponent<GameManager>();
            systems.AddComponent<CaseFile>();

            // Pistas do Capítulo 1
            CreateClue("corpo_lentes", "Corpo com lentes",
                "No lugar dos olhos, duas lentes de vidro. Alguém queria que ela continuasse vendo.",
                new Vector3(3f, 0.25f, 5f), PrimitiveType.Cube);
            CreateClue("pendrive_cabine", "Pendrive na cabine",
                "Esquecido na cabine telefônica. Algo dentro dele está... acordado.",
                new Vector3(-4f, 1f, 7f), PrimitiveType.Cylinder);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[Ecos] Cena criada em {ScenePath}. Aperte Play.");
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
                AssetDatabase.CreateAsset(data, path);
            }

            var go = GameObject.CreatePrimitive(shape);
            go.name = $"Pista - {title}";
            go.transform.position = pos;
            go.transform.localScale = shape == PrimitiveType.Cube ? new Vector3(1.8f, 0.5f, 0.6f) : new Vector3(0.6f, 1f, 0.6f);
            var clue = go.AddComponent<ClueObject>();
            var so = new SerializedObject(clue);
            so.FindProperty("clue").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
