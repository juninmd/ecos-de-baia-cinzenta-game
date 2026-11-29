using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Cria materiais URP a partir das texturas ambientCG em Art/Textures/ambientCG.
    /// Convenção de arquivos por pasta (ex.: Asphalt010/):
    ///   _Color.jpg ou _BaseColorAlpha.png (com alpha para recorte), _NormalGL.jpg,
    ///   _MetallicSmoothness.png (R = metal, A = suavidade).
    /// Menu: Ecos ▸ Assets ▸ Gerar materiais (ambientCG). Pode rodar de novo: só atualiza.
    /// </summary>
    public static class MaterialGenerator
    {
        private const string TexRoot = "Assets/_Project/Art/Textures/ambientCG";
        private const string MatRoot = "Assets/_Project/Materials/ambientCG";

        [MenuItem("Ecos/Assets/Gerar materiais (ambientCG)")]
        public static void GenerateAll()
        {
            int count = 0;
            foreach (var group in new[] { "Materials", "Decals" })
            {
                string dir = $"{TexRoot}/{group}";
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (string sub in AssetDatabase.GetSubFolders(dir))
                {
                    if (Build(sub, group == "Decals")) count++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ecos] {count} materiais ambientCG gerados/atualizados em {MatRoot}.");
        }

        private static bool Build(string folder, bool isDecal)
        {
            string name = Path.GetFileName(folder);
            var baseMap = Load(folder, name, "_BaseColorAlpha", ".png") ?? Load(folder, name, "_Color", ".jpg");
            if (baseMap == null) return false;
            var normal = Load(folder, name, "_NormalGL", ".jpg");
            var mask = Load(folder, name, "_MetallicSmoothness", ".png");
            bool cutout = baseMap.name.EndsWith("_BaseColorAlpha");

            Directory.CreateDirectory(MatRoot);
            string path = $"{MatRoot}/{(isDecal ? "Decal_" : "")}{name}.mat";

            var shader = isDecal ? Shader.Find("Shader Graphs/Decal") : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (shader.name == "Shader Graphs/Decal")
            {
                mat.SetTexture("Base_Map", baseMap);
                if (normal != null) mat.SetTexture("Normal_Map", normal);
                mat.enableInstancing = true;
            }
            else
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetColor("_BaseColor", Color.white);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mask != null)
                {
                    mat.SetTexture("_MetallicGlossMap", mask);
                    mat.SetFloat("_Smoothness", 1f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (cutout)
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.5f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_Cull", 0f); // grades e passarelas: visíveis dos dois lados
                }
            }
            EditorUtility.SetDirty(mat);
            return true;
        }

        private static Texture2D Load(string folder, string name, string suffix, string ext) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}{suffix}{ext}");
    }
}
