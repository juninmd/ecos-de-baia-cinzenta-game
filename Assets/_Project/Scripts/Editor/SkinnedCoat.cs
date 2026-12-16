using System.Collections.Generic;
using Ecos.Characters;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Malhas de roupa geradas por código e presas ao rig Quaternius com <see cref="BoneWeight"/>.
    ///
    /// O diagnóstico do rig (<see cref="CoatDiagnostics"/>) mostrou que o espaço da malha do Quaternius
    /// é **Z-up** (altura em +Z, 0..1,83 m), com a frente do personagem em **-Y** local (dedos dos pés
    /// e rosto em -Y) e o lado direito em +X local. Todas as roupas aqui respeitam esse espaço exato.
    /// </summary>
    public static class SkinnedCoat
    {
        private const int ClosedSegments = 20;
        private const int OpenRings = 10;
        private const int OpenArcSteps = 22;
        private const int ShirtRings = 7;
        private const int ShirtSegments = 20;
        private const string MeshDir = "Assets/_Project/Art/Generated";

        /// <summary>
        /// Sobretudo fechado (usado pelo chefe): cobre do alto do peito até abaixo do joelho,
        /// com UVs e tangentes para normal map.
        /// </summary>
        public static SkinnedMeshRenderer Build(GameObject root, float hemRadius, float hipRadius,
            float waistRadius, Material material)
        {
            if (!TryGetRig(root, out var body, out var bones, out var idx)) return null;

            Vector3 pelvisPos = Local(body, bones, idx.Pelvis);
            Vector3 spinePos = Local(body, bones, idx.Spine1);
            Vector3 chestPos = Local(body, bones, idx.Chest);
            Vector3 thighPos = idx.ThighL >= 0 ? Local(body, bones, idx.ThighL) : pelvisPos;

            float shoulderZ = Mathf.Max(chestPos.z + 0.12f, 1.43f);
            float chestZ = chestPos.z + 0.02f;
            float waistZ = spinePos.z - 0.02f;
            float hipZ = pelvisPos.z + 0.02f;
            float hemZ = Mathf.Max(0.42f, Mathf.Min(hipZ - 0.50f, thighPos.z - 0.36f));

            float[] heights = { shoulderZ, chestZ, waistZ, hipZ, hemZ };
            float[] radii = { waistRadius * 1.04f, waistRadius, waistRadius * 0.96f, hipRadius, hemRadius };
            int[] weightBones = CollectWeightBones(idx);
            var bonePositions = PositionsOf(body, bones, weightBones);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();

            int cols = ClosedSegments + 1;
            for (int ring = 0; ring < heights.Length; ring++)
            {
                float v = 1f - ring / (float)(heights.Length - 1);
                for (int s = 0; s < cols; s++)
                {
                    float u = s / (float)ClosedSegments;
                    float angle = u * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    // Elipse leve (mais larga nos ombros/quadril do que na profundidade frente-costas).
                    var vertex = new Vector3(pelvisPos.x + dir.x * radii[ring],
                        0.015f + dir.y * radii[ring] * 0.84f, heights[ring]);
                    vertices.Add(vertex);
                    normals.Add(dir.normalized);
                    uvs.Add(new Vector2(u * 2f, v));
                    weights.Add(WeightFor(vertex, bonePositions, weightBones, v, heights[ring], hipZ));
                }
            }

            for (int ring = 0; ring < heights.Length - 1; ring++)
            {
                for (int s = 0; s < ClosedSegments; s++)
                {
                    int a = ring * cols + s;
                    int b = a + 1;
                    int c = (ring + 1) * cols + s;
                    int d = c + 1;
                    AddDoubleSidedQuad(triangles, triangles, a, b, c, d);
                }
            }

            var mesh = SaveSkinnedMesh($"Sobretudo_{root.name}", vertices, normals, uvs, weights,
                body.sharedMesh.bindposes, triangles, null);
            return AttachSkinnedRenderer(body, "Sobretudo (malha)", mesh, bones, new[] { material });
        }

        /// <summary>
        /// Sobretudo canônico aberto do Gabo: malha skinnada dos ombros (Z ≈ 1,46 m) até abaixo dos
        /// joelhos (Z ≈ 0,46 m), aberta na frente (-Y) para revelar a camisa social branca e o distintivo,
        /// com perfil elíptico anatômico, caimento na barra e dois submeshes (tecido bege fora, forro escuro dentro).
        /// </summary>
        public static SkinnedMeshRenderer BuildOpenTrench(GameObject root, Material outerCoat, Material innerLining)
        {
            if (!TryGetRig(root, out var body, out var bones, out var idx)) return null;

            Vector3 pelvisPos = Local(body, bones, idx.Pelvis);
            Vector3 chestPos = Local(body, bones, idx.Chest);
            Vector3 neckPos = idx.Neck >= 0 ? Local(body, bones, idx.Neck) : chestPos + new Vector3(0f, 0f, 0.17f);
            Vector3 thighPos = idx.ThighL >= 0 ? Local(body, bones, idx.ThighL) : pelvisPos;

            float topZ = Mathf.Min(neckPos.z + 0.015f, 1.50f);
            float bottomZ = Mathf.Max(0.45f, Mathf.Min(pelvisPos.z - 0.47f, thighPos.z - 0.44f));
            float hipZ = pelvisPos.z + 0.02f;

            int[] weightBones = CollectWeightBones(idx);
            var bonePositions = PositionsOf(body, bones, weightBones);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var outerTris = new List<int>();
            var innerTris = new List<int>();

            int cols = OpenArcSteps + 1;

            // Camada externa (frente do tecido bege) e camada interna deslocada 5 mm para dentro (forro escuro).
            // Ter vértices separados para fora e dentro garante normais limpas dos dois lados sem z-fighting.
            void AppendShell(bool inner)
            {
                int baseIndex = vertices.Count;
                float inset = inner ? -0.005f : 0f;
                for (int r = 0; r < OpenRings; r++)
                {
                    float t = r / (float)(OpenRings - 1); // 0 = barra, 1 = ombros
                    float z = Mathf.Lerp(bottomZ, topZ, t);
                    GaboAppearanceSpec.CoatRingProfile(t, out float rx, out float ry, out float cy, out float gap);
                    for (int s = 0; s < cols; s++)
                    {
                        float angle = GaboAppearanceSpec.OpenArcAngle(s, OpenArcSteps, gap);
                        GaboAppearanceSpec.CoatRingPoint(angle, rx + inset, ry + inset, cy, t,
                            out float x, out float y, out float nx, out float ny);
                        var vertex = new Vector3(pelvisPos.x + x, y, z);
                        vertices.Add(vertex);
                        var n = new Vector3(nx, ny, 0f);
                        normals.Add(inner ? -n : n);
                        uvs.Add(new Vector2(s / (float)OpenArcSteps * 2f, t));
                        weights.Add(WeightFor(vertex, bonePositions, weightBones, t, z, hipZ));
                    }
                }

                var target = inner ? innerTris : outerTris;
                for (int r = 0; r < OpenRings - 1; r++)
                {
                    for (int s = 0; s < OpenArcSteps; s++)
                    {
                        int a = baseIndex + r * cols + s;
                        int b = a + 1;
                        int c = baseIndex + (r + 1) * cols + s;
                        int d = c + 1;
                        // Em Mannequin (X espelhado pela rotação da Armature), os dois sentidos garantem
                        // visibilidade correta de fora (submesh 0) e de dentro (submesh 1).
                        if (!inner)
                        {
                            target.Add(a); target.Add(b); target.Add(c);
                            target.Add(b); target.Add(d); target.Add(c);
                        }
                        else
                        {
                            target.Add(a); target.Add(c); target.Add(b);
                            target.Add(b); target.Add(c); target.Add(d);
                        }
                    }
                }
            }

            AppendShell(inner: false);
            AppendShell(inner: true);

            // Fecha a espessura das duas bordas frontais e da barra para o casaco ter volume real.
            int innerOffset = OpenRings * cols;
            for (int r = 0; r < OpenRings - 1; r++)
            {
                // Borda direita (s = 0) e esquerda (s = OpenArcSteps)
                int[] edges = { 0, OpenArcSteps };
                foreach (int e in edges)
                {
                    int o0 = r * cols + e;
                    int o1 = (r + 1) * cols + e;
                    int i0 = innerOffset + o0;
                    int i1 = innerOffset + o1;
                    outerTris.Add(o0); outerTris.Add(i0); outerTris.Add(o1);
                    outerTris.Add(o1); outerTris.Add(i0); outerTris.Add(i1);
                    outerTris.Add(o1); outerTris.Add(i0); outerTris.Add(o0);
                    outerTris.Add(i1); outerTris.Add(i0); outerTris.Add(o1);
                }
            }

            var mesh = SaveSkinnedMesh($"Sobretudo_{root.name}", vertices, normals, uvs, weights,
                body.sharedMesh.bindposes, outerTris, innerTris);
            return AttachSkinnedRenderer(body, "Sobretudo (malha)", mesh, bones, new[] { outerCoat, innerLining });
        }

        /// <summary>
        /// Camisa social branca amarrotada do Gabo sob o sobretudo: malha skinnada do quadril (Z ≈ 0,90 m)
        /// até a base do pescoço (Z ≈ 1,49 m), com decote em V aberto na frente (-Y) para mostrar a pele
        /// e o colar sob o distintivo.
        /// </summary>
        public static SkinnedMeshRenderer BuildOpenCollarShirt(GameObject root, Material shirtMaterial)
        {
            if (!TryGetRig(root, out var body, out var bones, out var idx)) return null;

            Vector3 pelvisPos = Local(body, bones, idx.Pelvis);
            Vector3 chestPos = Local(body, bones, idx.Chest);
            Vector3 neckPos = idx.Neck >= 0 ? Local(body, bones, idx.Neck) : chestPos + new Vector3(0f, 0f, 0.17f);

            float bottomZ = pelvisPos.z - 0.02f;
            float topZ = Mathf.Min(neckPos.z + 0.01f, 1.49f);
            float hipZ = pelvisPos.z + 0.02f;

            int[] weightBones = CollectWeightBones(idx);
            var bonePositions = PositionsOf(body, bones, weightBones);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();

            int cols = ShirtSegments + 1;
            for (int r = 0; r < ShirtRings; r++)
            {
                float t = r / (float)(ShirtRings - 1);
                // Folga anatômica sobre o tronco do UAL1_Standard (evita pele vazando no peito/barriga).
                float rx = Mathf.Lerp(0.180f, 0.205f, t) - 0.012f * Mathf.Sin(t * Mathf.PI);
                float ry = Mathf.Lerp(0.140f, 0.160f, t);
                float cy = Mathf.Lerp(0.002f, 0.016f, t);

                for (int s = 0; s < cols; s++)
                {
                    float u = s / (float)ShirtSegments;
                    float angle = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(angle);
                    float sa = Mathf.Sin(angle);

                    // Decote em V aberto na frente (-Y, onde sa ≈ -1): rebaixa o topo no centro do peito.
                    float frontFactor = Mathf.Clamp01((-sa - 0.78f) / 0.22f);
                    float z = Mathf.Lerp(bottomZ, topZ, t) - 0.115f * frontFactor * t * t;

                    var vertex = new Vector3(pelvisPos.x + ca * rx, cy + sa * ry, z);
                    vertices.Add(vertex);
                    normals.Add(new Vector3(ca / rx, sa / ry, 0f).normalized);
                    uvs.Add(new Vector2(u * 2f, t));
                    weights.Add(WeightFor(vertex, bonePositions, weightBones, t, z, hipZ));
                }
            }

            for (int r = 0; r < ShirtRings - 1; r++)
            {
                for (int s = 0; s < ShirtSegments; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = (r + 1) * cols + s;
                    int d = c + 1;
                    AddDoubleSidedQuad(triangles, triangles, a, b, c, d);
                }
            }

            var mesh = SaveSkinnedMesh($"Camisa_{root.name}", vertices, normals, uvs, weights,
                body.sharedMesh.bindposes, triangles, null);
            return AttachSkinnedRenderer(body, "Camisa (malha)", mesh, bones, new[] { shirtMaterial });
        }

        // ---------- Rig & pesos ----------

        private struct RigIndices
        {
            public int Pelvis, Spine1, Spine2, Chest, Neck, ClavicleL, ClavicleR, ThighL, ThighR;
        }

        private static bool TryGetRig(GameObject root, out SkinnedMeshRenderer body, out Transform[] bones, out RigIndices idx)
        {
            idx = default;
            bones = null;
            body = root.GetComponentInChildren<SkinnedMeshRenderer>();
            if (body == null || body.sharedMesh == null)
            {
                Debug.LogWarning("[Ecos] Sem SkinnedMeshRenderer; roupa skinnada ignorada.");
                return false;
            }
            var rigBones = body.bones;
            bones = rigBones;
            int Find(string name)
            {
                for (int i = 0; i < rigBones.Length; i++)
                    if (rigBones[i] != null && rigBones[i].name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return i;
                return -1;
            }

            idx.Pelvis = Find("pelvis");
            idx.Spine1 = Find("spine_01");
            idx.Spine2 = Find("spine_02");
            idx.Chest = Find("spine_03");
            if (idx.Chest < 0) idx.Chest = idx.Spine2;
            idx.Neck = Find("neck_01");
            idx.ClavicleL = Find("clavicle_l");
            idx.ClavicleR = Find("clavicle_r");
            idx.ThighL = Find("thigh_l");
            idx.ThighR = Find("thigh_r");

            if (idx.Pelvis < 0 || idx.Spine1 < 0 || idx.Chest < 0)
            {
                Debug.LogWarning("[Ecos] Ossos pelvis/spine ausentes; roupa skinnada ignorada.");
                return false;
            }
            return true;
        }

        private static Vector3 Local(SkinnedMeshRenderer body, Transform[] bones, int index) =>
            body.transform.InverseTransformPoint(bones[index].position);

        private static int[] CollectWeightBones(RigIndices idx)
        {
            var list = new List<int> { idx.Pelvis, idx.Spine1 };
            if (idx.Spine2 >= 0) list.Add(idx.Spine2);
            list.Add(idx.Chest);
            if (idx.ThighL >= 0) list.Add(idx.ThighL);
            if (idx.ThighR >= 0) list.Add(idx.ThighR);
            return list.ToArray();
        }

        private static Vector3[] PositionsOf(SkinnedMeshRenderer body, Transform[] bones, int[] indices)
        {
            var result = new Vector3[indices.Length];
            for (int i = 0; i < indices.Length; i++) result[i] = Local(body, bones, indices[i]);
            return result;
        }

        /// <summary>
        /// Pesos suaves por distância inversa ponderada (até 4 ossos), restringindo coxas à saia
        /// abaixo do quadril para evitar puxões no peito durante corridas e golpes.
        /// </summary>
        private static BoneWeight WeightFor(Vector3 vertex, Vector3[] bonePositions, int[] boneIndices,
            float t01, float z, float hipZ)
        {
            // Os 2 últimos ossos (quando presentes) podem ser thigh_l/thigh_r; só pesam abaixo do quadril.
            int count = bonePositions.Length;
            int b0 = 0, b1 = 0, b2 = 0;
            float d0 = float.MaxValue, d1 = float.MaxValue, d2 = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Vector3 bp = bonePositions[i];
                // Acima do quadril, penaliza ossos abaixo do quadril (coxas) para não deformarem o peito.
                float dz = vertex.z - bp.z;
                float dx = vertex.x - bp.x;
                float dy = (vertex.y - bp.y) * 0.55f;
                float dist = dx * dx + dy * dy + dz * dz;
                if (z > hipZ + 0.04f && bp.z < hipZ - 0.01f) dist += 0.35f;
                if (dist < d0) { d2 = d1; b2 = b1; d1 = d0; b1 = b0; d0 = dist; b0 = i; }
                else if (dist < d1) { d2 = d1; b2 = b1; d1 = dist; b1 = i; }
                else if (dist < d2) { d2 = dist; b2 = i; }
            }

            const float eps = 0.0025f;
            float w0 = 1f / (d0 + eps);
            float w1 = count > 1 ? 1f / (d1 + eps) : 0f;
            float w2 = count > 2 ? 0.5f / (d2 + eps) : 0f;
            float sum = w0 + w1 + w2;

            return new BoneWeight
            {
                boneIndex0 = boneIndices[b0],
                weight0 = w0 / sum,
                boneIndex1 = boneIndices[b1],
                weight1 = w1 / sum,
                boneIndex2 = boneIndices[b2],
                weight2 = w2 / sum,
            };
        }

        private static void AddDoubleSidedQuad(List<int> front, List<int> back, int a, int b, int c, int d)
        {
            front.Add(a); front.Add(c); front.Add(b);
            front.Add(b); front.Add(c); front.Add(d);
            back.Add(b); back.Add(c); back.Add(a);
            back.Add(d); back.Add(c); back.Add(b);
        }

        private static Mesh SaveSkinnedMesh(string name, List<Vector3> vertices, List<Vector3> normals,
            List<Vector2> uvs, List<BoneWeight> weights, Matrix4x4[] bindposes,
            List<int> submesh0, List<int> submesh1)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (submesh1 != null && submesh1.Count > 0)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(submesh0, 0);
                mesh.SetTriangles(submesh1, 1);
            }
            else
            {
                mesh.SetTriangles(submesh0, 0);
            }
            mesh.RecalculateTangents();
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bindposes;
            mesh.RecalculateBounds();

            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Generated");
            string meshPath = $"{MeshDir}/{name}.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static SkinnedMeshRenderer AttachSkinnedRenderer(SkinnedMeshRenderer body, string goName,
            Mesh mesh, Transform[] bones, Material[] materials)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(body.transform, false);
            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = body.rootBone;
            renderer.sharedMaterials = materials;
            renderer.updateWhenOffscreen = true;
            return renderer;
        }
    }
}
