using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Malha de sobretudo gerada por código e presa ao rig com <see cref="BoneWeight"/>.
    ///
    /// O diagnóstico do rig (`CoatDiagnostics`) mostrou que o espaço da malha do Quaternius é **Z-up**
    /// (o `pelvis` local fica em Z=0,92 e a altura do modelo corre no Z), com o eixo X espelhado.
    /// Por isso a roupa é gerada com o **Z como altura** e o anel no plano XY — a primeira tentativa
    /// usou Y como altura e o casaco saiu deitado no quadril.
    /// </summary>
    public static class SkinnedCoat
    {
        private const int Segments = 16;

        /// <summary>
        /// Cria o sobretudo (peito → abaixo do joelho), salva a malha como asset e devolve o renderer.
        /// Devolve nulo quando o prefab não tem corpo skinnado.
        /// </summary>
        public static SkinnedMeshRenderer Build(GameObject root, float hemRadius, float hipRadius,
            float waistRadius, Material material)
        {
            var body = root.GetComponentInChildren<SkinnedMeshRenderer>();
            if (body == null || body.sharedMesh == null)
            {
                Debug.LogWarning("[Ecos] Sem SkinnedMeshRenderer; sobretudo deformável ignorado.");
                return null;
            }

            var bones = body.bones;
            int IndexOf(string name)
            {
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null && bones[i].name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return i;
                return -1;
            }

            int pelvis = IndexOf("pelvis");
            int spine = IndexOf("spine_01");
            int chestBone = IndexOf("spine_03");
            if (chestBone < 0) chestBone = IndexOf("spine_02");
            int thighL = IndexOf("thigh_l");
            int thighR = IndexOf("thigh_r");
            if (pelvis < 0 || spine < 0 || chestBone < 0)
            {
                Debug.LogWarning("[Ecos] Ossos pelvis/spine ausentes; sobretudo deformável ignorado.");
                return null;
            }

            Vector3 Local(int index) => body.transform.InverseTransformPoint(bones[index].position);
            Vector3 pelvisPos = Local(pelvis);
            Vector3 spinePos = Local(spine);
            Vector3 chestPos = Local(chestBone);
            Vector3 thighPos = thighL >= 0 ? Local(thighL) : pelvisPos;

            // Z é a altura neste espaço (ver diagnóstico). Os anéis descem do peito até abaixo do joelho.
            float chestZ = chestPos.z - 0.02f;
            float waistZ = spinePos.z - 0.04f;
            float hipZ = pelvisPos.z + 0.02f;
            float hemZ = Mathf.Max(0.40f, Mathf.Min(hipZ - 0.50f, thighPos.z - 0.35f));

            float[] heights = { chestZ, waistZ, hipZ, hemZ };
            float[] radii = { waistRadius, waistRadius, hipRadius, hemRadius };
            int[] weightBones = { pelvis, spine, chestBone, thighL >= 0 ? thighL : pelvis, thighR >= 0 ? thighR : pelvis };

            var bonePositions = new Vector3[weightBones.Length];
            for (int i = 0; i < weightBones.Length; i++) bonePositions[i] = Local(weightBones[i]);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();

            for (int ring = 0; ring < heights.Length; ring++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    float angle = s / (float)Segments * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    Vector3 vertex = new Vector3(pelvisPos.x, pelvisPos.y, heights[ring]) + direction * radii[ring];
                    vertices.Add(vertex);
                    normals.Add(direction);
                    weights.Add(WeightFor(vertex, bonePositions, weightBones));
                }
            }

            for (int ring = 0; ring < heights.Length - 1; ring++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = ring * Segments + s;
                    int b = ring * Segments + (s + 1) % Segments;
                    int c = (ring + 1) * Segments + s;
                    int d = (ring + 1) * Segments + (s + 1) % Segments;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                    // Verso: garante que a roupa apareça mesmo se o winding do rig for o inverso.
                    triangles.Add(b); triangles.Add(c); triangles.Add(a);
                    triangles.Add(d); triangles.Add(c); triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = $"Sobretudo_{root.name}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = body.sharedMesh.bindposes;
            mesh.RecalculateBounds();

            const string meshDir = "Assets/_Project/Art/Generated";
            if (!AssetDatabase.IsValidFolder(meshDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Generated");
            string meshPath = $"{meshDir}/Sobretudo_{root.name}.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var coatRoot = new GameObject("Sobretudo (malha)");
            coatRoot.transform.SetParent(body.transform, false);
            var renderer = coatRoot.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = body.rootBone;
            renderer.sharedMaterial = material;
            renderer.updateWhenOffscreen = true;

            Debug.Log($"[Ecos] Sobretudo skinnado: {vertices.Count} vértices, Z {chestZ:0.00}→{hemZ:0.00}, " +
                      $"raios {waistRadius:0.00}/{hipRadius:0.00}/{hemRadius:0.00}");
            return renderer;
        }

        /// <summary>Pesos por distância: os dois ossos mais próximos, normalizados. Barra segue as coxas.</summary>
        private static BoneWeight WeightFor(Vector3 vertex, Vector3[] bonePositions, int[] boneIndices)
        {
            int best = 0, second = -1;
            float bestDistance = float.MaxValue, secondDistance = float.MaxValue;
            for (int i = 0; i < bonePositions.Length; i++)
            {
                float d = (vertex - bonePositions[i]).sqrMagnitude;
                if (d < bestDistance) { second = best; secondDistance = bestDistance; best = i; bestDistance = d; }
                else if (d < secondDistance) { second = i; secondDistance = d; }
            }

            float w0 = 1f / (bestDistance + 0.0001f);
            float w1 = second >= 0 ? 1f / (secondDistance + 0.0001f) : 0f;
            float sum = w0 + w1;
            return new BoneWeight
            {
                boneIndex0 = boneIndices[best],
                weight0 = w0 / sum,
                boneIndex1 = second >= 0 ? boneIndices[second] : boneIndices[best],
                weight1 = second >= 0 ? w1 / sum : 0f
            };
        }
    }
}
