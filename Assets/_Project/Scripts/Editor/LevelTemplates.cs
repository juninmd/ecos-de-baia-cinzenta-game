using System.IO;
using Ecos.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Níveis de partida para os próximos capítulos: abre uma cena jogável (Gabo, câmera, clima, chuva, som e
    /// HUD) a partir de uma planta, sem história nenhuma por cima.
    /// </summary>
    public static class LevelTemplates
    {
        public const string NoirBlockScene = "Assets/_Project/Scenes/Modelo_Quarteirao.unity";

        [MenuItem("Ecos/Níveis/Criar quarteirão noir (modelo)")]
        public static void CreateNoirBlock()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildNoirBlock();
        }

        /// <summary>Gera e salva a cena modelo sem perguntar nada (serve para <c>-executeMethod</c>).</summary>
        public static void BuildNoirBlock() => Build(NoirBlockBlueprint.Build(), NoirBlockScene);

        private static void Build(LevelBlueprint blueprint, string path)
        {
            var scene = PrototypeSceneBuilder.BuildLevel(blueprint);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ecos] Nível criado em {path}. Aperte Play.");
        }
    }
}
