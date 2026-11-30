using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Monta, a partir do manequim Quaternius (UAL), os prefabs visuais usados pela cena:
    ///   Prefabs/Gabo_Visual.prefab e Prefabs/Capanga_Visual.prefab
    /// e o Animator Controller compartilhado (Humanoid), com os parâmetros que o código espera:
    ///   Speed (float), Block (bool), triggers Attack, Heavy, Counter, Dodge, Hit, Telegraph, Die.
    /// Pivô nos pés (a cena posiciona em y = -1 dentro do CharacterController).
    /// Roda sozinho ao abrir o projeto se os prefabs faltarem; também pelo menu
    /// Ecos ▸ Assets ▸ Gerar personagens. Para trocar a skin depois: outro FBX Humanoid
    /// no lugar de UAL1_Standard.fbx e rodar o menu de novo.
    /// </summary>
    [InitializeOnLoad]
    public static class CharacterPrefabBuilder
    {
        private const string CharDir = "Assets/_Project/Art/Characters/Quaternius_UAL";
        private const string ModelPath = CharDir + "/UAL1_Standard.fbx";
        private const string ExtraClipsPath = CharDir + "/UAL2_Standard.fbx";
        private const string ControllerPath = "Assets/_Project/Art/Characters/Humanoid_Base.controller";
        private const string MatDir = "Assets/_Project/Materials/Characters";
        public const string PlayerPrefab = "Assets/_Project/Prefabs/Gabo_Visual.prefab";
        public const string EnemyPrefab = "Assets/_Project/Prefabs/Capanga_Visual.prefab";

        static CharacterPrefabBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureCharacterPrefabs();
            };
        }

        /// <summary>Cria os prefabs se ainda não existirem. Seguro chamar várias vezes (ex.: antes de montar a cena).</summary>
        public static bool EnsureCharacterPrefabs()
        {
            if (File.Exists(PlayerPrefab) && File.Exists(EnemyPrefab) && ControllerUpToDate()) return true;
            return Build();
        }

        /// <summary>Controller antigo (sem IK Pass ou sem o estado de tranco) é refeito sozinho.</summary>
        private static bool ControllerUpToDate()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            return ac != null && ac.layers.Length > 0 && ac.layers[0].iKPass
                   && ac.parameters.Any(p => p.name == "Knockback");
        }

        [MenuItem("Ecos/Assets/Gerar personagens (prefabs + Animator)")]
        public static void BuildFromMenu() => Build();

        public static bool Build()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogWarning($"[Ecos] Modelo não encontrado em {ModelPath}; prefabs de personagem não gerados.");
                return false;
            }

            var clips = LoadClips(ModelPath).Concat(LoadClips(ExtraClipsPath))
                .GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());

            var controller = BuildController(clips);

            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefab)!);
            Directory.CreateDirectory(MatDir);
            SavePrefab(model, controller, PlayerPrefab,
                Mat("Gabo_Sobretudo", new Color(0.32f, 0.27f, 0.22f), 0.35f));
            SavePrefab(model, controller, EnemyPrefab,
                Mat("Capanga_Roupa", new Color(0.22f, 0.12f, 0.12f), 0.25f));

            AssetDatabase.SaveAssets();
            Debug.Log("[Ecos] Personagens gerados: Gabo_Visual, Capanga_Visual e Humanoid_Base.controller.");
            return true;
        }

        // ---------- Animator ----------

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Block", AnimatorControllerParameterType.Bool);
            foreach (var t in new[] { "Attack", "Heavy", "Counter", "Dodge", "Hit", "Knockback", "Telegraph", "Die" })
                ac.AddParameter(t, AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;

            // Locomoção: blend 1D por Speed (m/s). Andar = 2,5; correr = 5 (PlayerController).
            var loco = ac.CreateBlendTreeInController("Locomoção", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            AddMotion(tree, clips, "Idle_Loop", 0f);
            AddMotion(tree, clips, "Walk_Loop", 2.5f);
            AddMotion(tree, clips, "Jog_Fwd_Loop", 3.75f);
            AddMotion(tree, clips, "Sprint_Loop", 5f);
            sm.defaultState = loco;

            // Golpes e reações: disparados de qualquer estado, voltam à locomoção ao terminar.
            OneShot(sm, loco, clips, "Ataque", "Punch_Jab", "Attack", 1.2f);
            OneShot(sm, loco, clips, "Ataque Forte", "Punch_Cross", "Heavy", 1f);
            OneShot(sm, loco, clips, "Contra-ataque", "Melee_Hook", "Counter", 1.1f);
            OneShot(sm, loco, clips, "Esquiva", "Roll", "Dodge", 1.2f);
            OneShot(sm, loco, clips, "Dano", "Hit_Chest", "Hit", 1f);
            // Tranco para trás com root motion: o CharacterIK move o CharacterController pela tag.
            var knock = OneShot(sm, loco, clips, "Empurrão", clips.ContainsKey("Hit_Knockback_RM") ? "Hit_Knockback_RM" : "Hit_Knockback", "Knockback", 1.1f);
            knock.tag = "RootMotion";
            // Telegraph: preparação lenta do gancho, para o jogador ler o golpe e contra-atacar.
            OneShot(sm, loco, clips, "Preparação", "Melee_Hook", "Telegraph", 0.35f);

            // Bloqueio: enquanto Block = true.
            var block = sm.AddState("Bloqueio");
            block.motion = Clip(clips, "Sword_Block") ?? Clip(clips, "Idle_Shield_Loop");
            var toBlock = sm.AddAnyStateTransition(block);
            toBlock.AddCondition(AnimatorConditionMode.If, 0, "Block");
            toBlock.duration = 0.08f;
            toBlock.canTransitionToSelf = false;
            var fromBlock = block.AddTransition(loco);
            fromBlock.AddCondition(AnimatorConditionMode.IfNot, 0, "Block");
            fromBlock.duration = 0.12f;

            // Morte: estado final.
            var die = sm.AddState("Morte");
            die.motion = Clip(clips, "Death01");
            var toDie = sm.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0, "Die");
            toDie.duration = 0.1f;
            toDie.canTransitionToSelf = false;

            // IK Pass: pés no chão e olhar (CharacterIK.OnAnimatorIK).
            var layers = ac.layers;
            layers[0].iKPass = true;
            ac.layers = layers;

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static AnimatorState OneShot(AnimatorStateMachine sm, AnimatorState back,
            Dictionary<string, AnimationClip> clips, string stateName, string clipName, string trigger, float speed)
        {
            var state = sm.AddState(stateName);
            state.motion = Clip(clips, clipName);
            state.speed = speed;

            var enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
            enter.duration = 0.06f;
            enter.canTransitionToSelf = trigger == "Attack"; // combos de jab
            enter.hasExitTime = false;

            var exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 0.9f;
            exit.duration = 0.12f;
            return state;
        }

        private static void AddMotion(BlendTree tree, Dictionary<string, AnimationClip> clips, string name, float threshold)
        {
            var clip = Clip(clips, name);
            if (clip != null) tree.AddChild(clip, threshold);
        }

        private static AnimationClip Clip(Dictionary<string, AnimationClip> clips, string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            Debug.LogWarning($"[Ecos] Clipe '{name}' não encontrado nos FBX da UAL.");
            return null;
        }

        private static IEnumerable<AnimationClip> LoadClips(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"));

        // ---------- Prefabs ----------

        private static void SavePrefab(GameObject model, RuntimeAnimatorController controller, string path, Material mat)
        {
            var go = (GameObject)Object.Instantiate(model);
            go.name = Path.GetFileNameWithoutExtension(path);

            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            if (animator.avatar == null)
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false; // o CharacterController move o personagem
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        private static Material Mat(string name, Color color, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
