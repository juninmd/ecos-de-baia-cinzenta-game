using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ecos.SmokeTests
{
    /// <summary>
    /// Testes de fumaça do projeto: garantem que a cena protótipo continua existindo
    /// e que ela está nas build settings (senão o build do CI sai vazio).
    /// </summary>
    public class Cap01PrototypeTests
    {
        private const string PrototypeScene = "Assets/_Project/Scenes/Cap01_AChuva.unity";

        [Test]
        public void PrototypeScene_EstaNasBuildSettings()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == PrototypeScene && scene.enabled)
                {
                    return;
                }
            }

            Assert.Fail($"{PrototypeScene} precisa estar habilitada em File > Build Settings.");
        }

        [Test]
        public void PrototypeScene_Carrega()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PrototypeScene);

            Assert.IsNotNull(scene, $"Não foi possível carregar {PrototypeScene}.");
        }
    }
}
