using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Monta armas brancas simples com primitivas (cilindro, cubo, esfera) quando não há modelo CC0:
    /// cano, taco, garrafa, soco-inglês e tábua. O eixo comprido é o Y local, com o cabo na origem.
    /// </summary>
    public static class ProceduralMeleeModel
    {
        public static GameObject Build(MeleeShape shape, float length, Color tint)
        {
            var root = new GameObject($"Arma branca ({shape})");
            var mat = Lit(tint, shape == MeleeShape.Pipe || shape == MeleeShape.Knuckles ? 0.85f : 0.05f,
                shape == MeleeShape.Bottle ? 0.9f : 0.4f);
            float L = Mathf.Max(0.1f, length);
            switch (shape)
            {
                case MeleeShape.Pipe:
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L * 0.5f, 0f), new Vector3(0.035f, L * 0.5f, 0.035f), mat);
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L, 0f), new Vector3(0.05f, 0.03f, 0.05f), mat);
                    break;
                case MeleeShape.Bat:
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L * 0.25f, 0f), new Vector3(0.032f, L * 0.25f, 0.032f), mat);
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L * 0.7f, 0f), new Vector3(0.06f, L * 0.3f, 0.06f), mat);
                    Part(root, PrimitiveType.Sphere, new Vector3(0f, L, 0f), new Vector3(0.06f, 0.03f, 0.06f), mat);
                    break;
                case MeleeShape.Bottle:
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L * 0.18f, 0f), new Vector3(0.022f, L * 0.18f, 0.022f), mat);
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, L * 0.68f, 0f), new Vector3(0.07f, L * 0.32f, 0.07f), mat);
                    break;
                case MeleeShape.Knuckles:
                    for (int i = 0; i < 4; i++)
                        Part(root, PrimitiveType.Cylinder, new Vector3((i - 1.5f) * 0.024f, 0.03f, 0f),
                            new Vector3(0.022f, 0.008f, 0.022f), mat, Quaternion.Euler(90f, 0f, 0f));
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.018f, 0.018f), mat);
                    break;
                default: // tábua com prego
                    Part(root, PrimitiveType.Cube, new Vector3(0f, L * 0.5f, 0f), new Vector3(0.09f, L, 0.025f), mat);
                    Part(root, PrimitiveType.Cylinder, new Vector3(0.02f, L * 0.9f, 0.02f), new Vector3(0.006f, 0.04f, 0.006f),
                        Lit(new Color(0.5f, 0.5f, 0.52f), 0.9f, 0.6f), Quaternion.Euler(90f, 0f, 0f));
                    break;
            }
            return root;
        }

        private static void Part(GameObject root, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat,
            Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Material Lit(Color c, float metallic, float smooth)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            var m = new Material(shader) { name = "Arma branca (runtime)" };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }
    }
}
