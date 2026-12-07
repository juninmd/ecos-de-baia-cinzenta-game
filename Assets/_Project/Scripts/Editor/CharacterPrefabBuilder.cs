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
    ///   Speed (float), LocoDir (float, -1 recua), Block (bool), Aim (bool), triggers Attack, Heavy, Counter, Dodge,
    ///   Jump, Land, Hit, Telegraph, Die, Shoot, Reload; e da movimentação: Crouch, Sliding (bool),
    ///   Slide, Vault, Mantle (triggers).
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
        public const string BossPrefab = "Assets/_Project/Prefabs/Chefe_Visual.prefab";

        /// <summary>Camada de roupa/equipamento por personagem: silhueta e cor, não só o manequim.</summary>
        private enum Look { Player, Enemy, Boss }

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
            if (File.Exists(PlayerPrefab) && File.Exists(EnemyPrefab) && File.Exists(BossPrefab) && ControllerUpToDate()) return true;
            return Build();
        }

        /// <summary>Controller antigo (sem IK Pass, tranco ou estados novos) é refeito sozinho.</summary>
        private static bool ControllerUpToDate()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ac == null || ac.layers.Length == 0 || !ac.layers[0].iKPass) return false;
            foreach (var name in new[] { "Knockback", "Aim", "Jump", "Land", "Shoot", "Reload", "LocoDir", "Crouch", "Sliding", "Vault", "Mantle" })
                if (!ac.parameters.Any(p => p.name == name)) return false;
            return true;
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
                .Where(c => c != null)
                .GroupBy(ShortClipName)
                .ToDictionary(g => g.Key, g => g.First());
            Debug.Log($"[Ecos] {clips.Count} clipes de animação carregados da UAL.");

            var controller = BuildController(clips);

            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefab)!);
            Directory.CreateDirectory(MatDir);
            SavePrefab(model, controller, PlayerPrefab,
                Mat("Pele", new Color(0.46f, 0.36f, 0.30f), 0.18f), Look.Player, true);
            SavePrefab(model, controller, EnemyPrefab,
                Mat("Pele", new Color(0.42f, 0.33f, 0.28f), 0.18f), Look.Enemy);
            SavePrefab(model, controller, BossPrefab,
                Mat("Pele", new Color(0.40f, 0.31f, 0.27f), 0.18f), Look.Boss);

            AssetDatabase.SaveAssets();
            Debug.Log("[Ecos] Personagens gerados: Gabo_Visual, Capanga_Visual, Chefe_Visual e Humanoid_Base.controller.");
            return true;
        }

        // ---------- Animator ----------

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Block", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Aim", AnimatorControllerParameterType.Bool);
            // Sentido da locomoção: 1 = frente, -1 = recuando (o mesmo andar tocado ao contrário).
            ac.AddParameter(new AnimatorControllerParameter
                { name = "LocoDir", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
            foreach (var t in new[] { "Attack", "Heavy", "Counter", "Dodge", "Jump", "Land", "Hit", "Knockback", "Telegraph", "Die", "Shoot", "Reload", "Slide", "Vault", "Mantle" })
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
            loco.speedParameterActive = true;
            loco.speedParameter = "LocoDir";
            sm.defaultState = loco;

            // Mira da pistola: entra e sai pelo bool Aim; os tiros voltam para cá.
            var aim = sm.AddState("Mira");
            aim.motion = Clip(clips, "Pistol_Aim_Neutral");
            var toAim = loco.AddTransition(aim);
            toAim.AddCondition(AnimatorConditionMode.If, 0, "Aim");
            toAim.duration = 0.12f;
            var leaveAim = aim.AddTransition(loco);
            leaveAim.AddCondition(AnimatorConditionMode.IfNot, 0, "Aim");
            leaveAim.duration = 0.14f;

            // Agachado: blend parado/andando pelo mesmo Speed; entra e sai pelo bool Crouch.
            var crouch = ac.CreateBlendTreeInController("Agachado", out var crouchTree, 0);
            crouchTree.blendType = BlendTreeType.Simple1D;
            crouchTree.blendParameter = "Speed";
            crouchTree.useAutomaticThresholds = false;
            AddMotion(crouchTree, clips, "Crouch_Idle_Loop", 0f);
            AddMotion(crouchTree, clips, "Crouch_Fwd_Loop", 1.4f);
            var toCrouch = loco.AddTransition(crouch);
            toCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            toCrouch.hasExitTime = false;
            toCrouch.duration = 0.15f;
            var leaveCrouch = crouch.AddTransition(loco);
            leaveCrouch.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            leaveCrouch.hasExitTime = false;
            leaveCrouch.duration = 0.18f;
            var crouchAim = crouch.AddTransition(aim);
            crouchAim.AddCondition(AnimatorConditionMode.If, 0, "Aim");
            crouchAim.hasExitTime = false;
            crouchAim.duration = 0.12f;

            // Deslize de joelhos: entra pelo trigger Slide, segura o loop enquanto Sliding, sai levantando.
            var slideIn = sm.AddState("Deslize");
            slideIn.motion = Clip(clips, "Slide_Start");
            var toSlide = sm.AddAnyStateTransition(slideIn);
            toSlide.AddCondition(AnimatorConditionMode.If, 0, "Slide");
            toSlide.duration = 0.06f;
            toSlide.canTransitionToSelf = false;
            var slideLoop = sm.AddState("Deslizando");
            slideLoop.motion = Clip(clips, "Slide_Loop");
            var slideInToLoop = slideIn.AddTransition(slideLoop);
            slideInToLoop.hasExitTime = true;
            slideInToLoop.exitTime = 0.9f;
            slideInToLoop.duration = 0.08f;
            var slideOut = sm.AddState("Fim do deslize");
            slideOut.motion = Clip(clips, "Slide_Exit");
            foreach (var src in new[] { slideIn, slideLoop })
            {
                var end = src.AddTransition(slideOut);
                end.AddCondition(AnimatorConditionMode.IfNot, 0, "Sliding");
                end.hasExitTime = false;
                end.duration = 0.1f;
            }
            var slideOutToLoco = slideOut.AddTransition(loco);
            slideOutToLoco.hasExitTime = true;
            slideOutToLoco.exitTime = 0.8f;
            slideOutToLoco.duration = 0.12f;

            // Pulo: impulso, loop no ar e pouso — o PlayerController avisa por trigger.
            var jump = sm.AddState("Pulo");
            jump.motion = Clip(clips, "Jump_Start");
            var toJump = sm.AddAnyStateTransition(jump);
            toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            toJump.duration = 0.05f;
            toJump.canTransitionToSelf = false;

            var air = sm.AddState("No Ar");
            air.motion = Clip(clips, "Jump_Loop");
            var jumpToAir = jump.AddTransition(air);
            jumpToAir.hasExitTime = true;
            jumpToAir.exitTime = 0.7f;
            jumpToAir.duration = 0.08f;

            var land = sm.AddState("Pouso");
            land.motion = Clip(clips, "Jump_Land");
            var toLand = sm.AddAnyStateTransition(land);
            toLand.AddCondition(AnimatorConditionMode.If, 0, "Land");
            toLand.duration = 0.05f;
            toLand.canTransitionToSelf = false;
            var landToLoco = land.AddTransition(loco);
            landToLoco.hasExitTime = true;
            landToLoco.exitTime = 0.85f;
            landToLoco.duration = 0.12f;

            // Golpes e reações: disparados de qualquer estado, voltam à locomoção ao terminar.
            OneShot(sm, loco, clips, "Ataque", "Punch_Jab", "Attack", 1.2f);
            OneShot(sm, loco, clips, "Ataque Forte", "Punch_Cross", "Heavy", 1f);
            OneShot(sm, loco, clips, "Contra-ataque", "Melee_Hook", "Counter", 1.1f);
            OneShot(sm, loco, clips, "Esquiva", "Roll", "Dodge", 1.2f);
            // Vault e escalada: o PlayerController move o corpo pela trajetória; aqui só a pose.
            OneShot(sm, loco, clips, "Vault", clips.ContainsKey("NinjaJump_Start") ? "NinjaJump_Start" : "Jump_Start", "Vault", 1.3f);
            OneShot(sm, loco, clips, "Escalada", "ClimbUp_1m_RM", "Mantle", 1.15f);
            OneShot(sm, loco, clips, "Dano", "Hit_Chest", "Hit", 1f);
            // Tranco para trás com root motion: o CharacterIK move o CharacterController pela tag.
            var knock = OneShot(sm, loco, clips, "Empurrão", clips.ContainsKey("Hit_Knockback_RM") ? "Hit_Knockback_RM" : "Hit_Knockback", "Knockback", 1.1f);
            knock.tag = "RootMotion";
            // Telegraph: preparação lenta do gancho, para o jogador ler o golpe e contra-atacar.
            OneShot(sm, loco, clips, "Preparação", "Melee_Hook", "Telegraph", 0.35f);
            OneShotAim(sm, loco, aim, clips, "Tiro", "Pistol_Shoot", "Shoot", 1.7f);
            OneShotAim(sm, loco, aim, clips, "Recarga", "Pistol_Reload", "Reload", 1f);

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

        private static void OneShotAim(AnimatorStateMachine sm, AnimatorState back, AnimatorState aim,
            Dictionary<string, AnimationClip> clips, string stateName, string clipName, string trigger, float speed)
        {
            var state = sm.AddState(stateName);
            state.motion = Clip(clips, clipName);
            state.speed = speed;

            var enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
            enter.duration = 0.04f;
            enter.canTransitionToSelf = trigger == "Shoot"; // cadência de tiro
            enter.hasExitTime = false;

            var toAim = state.AddTransition(aim);
            toAim.AddCondition(AnimatorConditionMode.If, 0, "Aim");
            toAim.hasExitTime = true;
            toAim.exitTime = 0.75f;
            toAim.duration = 0.08f;

            var toLoco = state.AddTransition(back);
            toLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "Aim");
            toLoco.hasExitTime = true;
            toLoco.exitTime = 0.75f;
            toLoco.duration = 0.08f;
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

        /// <summary>O FBX entrega "Armature|Idle_Loop"; o código e o Animator usam "Idle_Loop".</summary>
        private static string ShortClipName(AnimationClip clip)
        {
            int bar = clip.name.LastIndexOf('|');
            return bar >= 0 ? clip.name.Substring(bar + 1) : clip.name;
        }

        // ---------- Prefabs ----------

        private static void SavePrefab(GameObject model, RuntimeAnimatorController controller, string path,
            Material mat, Look look, bool fedora = false)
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
            if (fedora) AddFedora(go);
            AddGear(go, look);

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        // ---------- Roupa e equipamento (silhueta) ----------

        /// <summary>
        /// Veste o manequim com peças presas aos ossos: mangas, calças, botas, luvas, sobretudo e gola.
        /// Silhueta vestida (não manequim nu) sem asset novo — as peças seguem o osso e o eixo do mundo.
        /// </summary>
        private static void AddGear(GameObject root, Look look)
        {
            var pelvis = Bone(root, "pelvis");
            var chest = Bone(root, "spine_03") ?? Bone(root, "spine_02");
            var neck = Bone(root, "neck_01");
            var head = Bone(root, "Head");

            var coat = Mat("Gabo_Sobretudo", new Color(0.11f, 0.11f, 0.12f), 0.12f);
            var trousers = Mat("Calca", new Color(0.10f, 0.11f, 0.14f), 0.10f);
            var boots = Mat("Bota", new Color(0.06f, 0.06f, 0.07f), 0.25f);
            var skin = Mat("Luva", new Color(0.10f, 0.08f, 0.07f), 0.2f);
            var leather = Mat("Coldre_Couro", new Color(0.13f, 0.10f, 0.08f), 0.3f);
            var vest = Mat("Capanga_Colete", new Color(0.14f, 0.12f, 0.10f), 0.22f);
            var shirt = Mat("Capanga_Camisa", new Color(0.20f, 0.19f, 0.18f), 0.12f);
            var beanie = Mat("Capanga_Touca", new Color(0.10f, 0.11f, 0.13f), 0.15f);
            var bossCoat = Mat("Chefe_Casaco", new Color(0.15f, 0.05f, 0.06f), 0.18f);

            // Pernas e botas para todos: o que mais denunciava o manequim era a perna nua.
            Legs(root, trousers, boots);

            switch (look)
            {
                case Look.Player:
                    Limb(root, "upperarm_l", "lowerarm_l", 0.082f, coat, "Manga L");
                    Limb(root, "upperarm_r", "lowerarm_r", 0.082f, coat, "Manga R");
                    Limb(root, "lowerarm_l", "hand_l", 0.06f, coat, "Manga L2");
                    Limb(root, "lowerarm_r", "hand_r", 0.06f, coat, "Manga R2");
                    SkinnedCoat.Build(root, 0.34f, 0.26f, 0.22f, coat);
                    Cloth(neck, "Gola", new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.04f, 0.22f), coat);
                    Box(pelvis, "Coldre", new Vector3(0.22f, -0.04f, 0.02f), new Vector3(0.07f, 0.14f, 0.06f), leather);
                    Hands(root, skin);
                    break;

                case Look.Enemy:
                    Limb(root, "upperarm_l", "lowerarm_l", 0.07f, shirt, "Manga L");
                    Limb(root, "upperarm_r", "lowerarm_r", 0.07f, shirt, "Manga R");
                    Limb(root, "lowerarm_l", "hand_l", 0.055f, shirt, "Manga L2");
                    Limb(root, "lowerarm_r", "hand_r", 0.055f, shirt, "Manga R2");
                    Cloth(chest, "Colete", Vector3.zero, new Vector3(0.4f, 0.2f, 0.4f), vest);
                    if (head != null) Sphere(head, "Touca", new Vector3(0f, 0.05f, 0f), new Vector3(0.24f, 0.16f, 0.24f), beanie);
                    Box(pelvis, "Bolsa", new Vector3(-0.22f, -0.06f, 0.05f), new Vector3(0.12f, 0.14f, 0.12f), leather);
                    break;

                case Look.Boss:
                    Limb(root, "upperarm_l", "lowerarm_l", 0.085f, bossCoat, "Manga L");
                    Limb(root, "upperarm_r", "lowerarm_r", 0.085f, bossCoat, "Manga R");
                    Limb(root, "lowerarm_l", "hand_l", 0.07f, bossCoat, "Manga L2");
                    Limb(root, "lowerarm_r", "hand_r", 0.07f, bossCoat, "Manga R2");
                    SkinnedCoat.Build(root, 0.40f, 0.30f, 0.26f, bossCoat);
                    Cloth(neck, "Gola alta", new Vector3(0f, 0.05f, 0f), new Vector3(0.26f, 0.06f, 0.26f), bossCoat);
                    Hands(root, bossCoat);
                    break;
            }
        }


        private static void Legs(GameObject root, Material trousers, Material boots)
        {
            Limb(root, "thigh_l", "calf_l", 0.085f, trousers, "Calça L");
            Limb(root, "thigh_r", "calf_r", 0.085f, trousers, "Calça R");
            Limb(root, "calf_l", "foot_l", 0.07f, trousers, "Calça L2");
            Limb(root, "calf_r", "foot_r", 0.07f, trousers, "Calça R2");
            Boot(root, "foot_l", "Bota L", boots);
            Boot(root, "foot_r", "Bota R", boots);
        }

        private static void Boot(GameObject root, string boneName, string name, Material mat)
        {
            var foot = Bone(root, boneName);
            if (foot == null) return;
            var go = Part(foot, PrimitiveType.Cube, name, new Vector3(0f, -0.02f, 0.05f),
                new Vector3(0.13f, 0.1f, 0.26f), mat);
            if (go != null) go.transform.rotation = Quaternion.identity;
        }

        private static void Hands(GameObject root, Material mat)
        {
            var left = Bone(root, "hand_l");
            var right = Bone(root, "hand_r");
            if (left != null) Sphere(left, "Luva L", Vector3.zero, new Vector3(0.1f, 0.11f, 0.1f), mat);
            if (right != null) Sphere(right, "Luva R", Vector3.zero, new Vector3(0.1f, 0.11f, 0.1f), mat);
        }

        /// <summary>
        /// Peça de membro: cilindro do osso pai até o filho, esticado no comprimento real e girado
        /// pelo eixo do osso. É o que dá braço/perna vestidos em vez de manequim de plástico.
        /// </summary>
        private static GameObject Limb(GameObject root, string fromName, string toName, float radius, Material mat, string name)
        {
            var from = Bone(root, fromName);
            var to = Bone(root, toName);
            if (from == null || to == null) return null;

            Vector3 direction = to.position - from.position;
            float length = direction.magnitude;
            if (length < 0.01f) return null;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(from, true);
            go.transform.position = from.position + direction * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            go.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Transform Bone(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.Equals(name, System.StringComparison.OrdinalIgnoreCase));

        private static GameObject Cloth(Transform bone, string name, Vector3 offset, Vector3 scale, Material mat) =>
            Part(bone, PrimitiveType.Cylinder, name, offset, scale, mat);

        private static GameObject Sphere(Transform bone, string name, Vector3 offset, Vector3 scale, Material mat) =>
            Part(bone, PrimitiveType.Sphere, name, offset, scale, mat);

        private static GameObject Box(Transform bone, string name, Vector3 offset, Vector3 scale, Material mat) =>
            Part(bone, PrimitiveType.Cube, name, offset, scale, mat);

        /// <summary>
        /// Parte presa ao osso mas com eixo do mundo: o prefab é instanciado na origem sem rotação,
        /// então "rotation = identity" põe o cilindro em pé mesmo com o osso torto no bind pose.
        /// </summary>
        private static GameObject Part(Transform bone, PrimitiveType type, string name,
            Vector3 offset, Vector3 scale, Material mat)
        {
            if (bone == null) return null;
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(bone, true);
            go.transform.position = bone.position + offset;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void AddFedora(GameObject root)
        {
            var head = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.Equals("Head", System.StringComparison.OrdinalIgnoreCase));
            if (head == null) { Debug.LogWarning("[Ecos] Osso Head nao encontrado; chapeu ignorado."); return; }

            var felt = Mat("Gabo_Fedora", new Color(0.11f, 0.11f, 0.12f), 0.18f);
            var band = Mat("Gabo_Fita", new Color(0.22f, 0.13f, 0.09f), 0.3f);

            var brim = HatPart(PrimitiveType.Cylinder, "Fedora - aba", head, felt,
                new Vector3(0f, 0.10f, 0f), new Vector3(0.42f, 0.006f, 0.42f));
            HatPart(PrimitiveType.Cylinder, "Fedora - copa", head, felt,
                new Vector3(0f, 0.15f, 0f), new Vector3(0.2f, 0.045f, 0.2f));
            HatPart(PrimitiveType.Cylinder, "Fedora - fita", head, band,
                new Vector3(0f, 0.112f, 0f), new Vector3(0.245f, 0.012f, 0.245f));
            brim.transform.localRotation = Quaternion.identity;
        }

        private static GameObject HatPart(PrimitiveType type, string name, Transform parent, Material mat,
            Vector3 localPosition, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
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
