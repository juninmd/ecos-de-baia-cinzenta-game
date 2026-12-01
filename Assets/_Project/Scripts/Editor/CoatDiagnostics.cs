using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Diagnóstico do rig: imprime espaço, escala, bounds e posições dos ossos do prefab. Serve para
    /// acertar qualquer malha gerada por código (roupa, cabelo, prop) no MESMO espaço do corpo —
    /// foi o que faltou na primeira tentativa de sobretudo skinnado.
    /// Menu: Ecos ▸ Diagnóstico ▸ Personagem (rig e espaço). Também roda em batchmode.
    /// </summary>
    public static class CoatDiagnostics
    {
        private static readonly string[] Bones =
        {
            "pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "Head",
            "thigh_l", "thigh_r", "calf_l", "calf_r", "upperarm_l", "hand_r"
        };

        [MenuItem("Ecos/Diagnóstico/Personagem (rig e espaço)")]
        public static void Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Gabo_Visual.prefab");
            if (prefab == null) { Debug.LogError("[Rig] prefab do Gabo não encontrado."); return; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null) { Debug.LogError("[Rig] sem SkinnedMeshRenderer."); Object.DestroyImmediate(go); return; }

            Debug.Log($"[Rig] prefab={go.name} smr={smr.name} caminho={Path(smr.transform)}");
            Debug.Log($"[Rig] escala local={smr.transform.localScale} lossy={smr.transform.lossyScale}");
            Debug.Log($"[Rig] mesh.bounds={smr.sharedMesh.bounds.size} center={smr.sharedMesh.bounds.center}");
            Debug.Log($"[Rig] localBounds={smr.localBounds.size} center={smr.localBounds.center}");
            Debug.Log($"[Rig] bones={smr.bones.Length} bindposes={smr.sharedMesh.bindposes.Length} root={smr.rootBone?.name}");
            Debug.Log($"[Rig] vértice0 mundo={smr.transform.TransformPoint(smr.sharedMesh.vertices[0])}");

            for (int i = 0; i < Bones.Length; i++)
            {
                var bone = smr.bones.FirstOrDefault(b => b != null && b.name.Equals(Bones[i], System.StringComparison.OrdinalIgnoreCase));
                if (bone == null) { Debug.Log($"[Rig] {Bones[i]}: AUSENTE"); continue; }
                Vector3 world = bone.position;
                Vector3 local = smr.transform.InverseTransformPoint(world);
                int index = System.Array.IndexOf(smr.bones, bone);
                Debug.Log($"[Rig] {Bones[i]}: índice={index} mundo={world} local={local}");
            }

            Object.DestroyImmediate(go);
        }

        private static string Path(Transform t)
        {
            string path = t.name;
            while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }
    }
}
