using System;
using Ecos.Audio;
using Ecos.Fx;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Arma branca que o Gabo segura. O <see cref="Ecos.Combat.MeleeCombat"/> pergunta aqui o multiplicador
    /// de dano, o alcance extra e o ritmo, e avisa cada golpe que acertou (para gastar a arma).
    /// Pegar outra larga a atual no chão; quebrou, some com estilhaço.
    /// </summary>
    public class MeleeWeaponHolder : MonoBehaviour
    {
        [SerializeField] private string handBone = "hand_r";

        private Transform _hand;
        private GameObject _model;
        private bool _visible = true;

        public MeleeWeaponData Equipped { get; private set; }
        public int HitsLeft { get; private set; }

        public float DamageMultiplier => Equipped != null ? Mathf.Max(0.1f, Equipped.damageMultiplier) : 1f;
        public float ReachBonus => Equipped != null ? Mathf.Max(0f, Equipped.reachBonus) : 0f;
        public float WindupMultiplier => Equipped != null ? Mathf.Clamp(Equipped.windupMultiplier, 0.4f, 2.5f) : 1f;
        public bool Edged => Equipped != null && Equipped.edged;
        public float Durability01 => Equipped != null ? DurabilityMath.Fraction(HitsLeft, Equipped.durability) : 0f;

        /// <summary>Recado curto para o jogador (pegou, quebrou).</summary>
        public event Action<string> Notice;

        private void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == handBone) { _hand = t; break; }
            if (_hand == null)
            {
                var animator = GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) _hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }

        /// <summary>Equipa. <paramref name="hits"/> &lt; 0 = durabilidade cheia. A anterior cai no chão.</summary>
        public void Equip(MeleeWeaponData data, int hits = -1)
        {
            if (data == null) return;
            if (Equipped != null) Drop();
            Equipped = data;
            HitsLeft = hits >= 0 ? hits : Mathf.Max(0, data.durability);
            BuildModel();
            SfxBank.Ui();
            Notice?.Invoke(DurabilityMath.Unbreakable(data.durability)
                ? $"Pegou: {data.displayName}"
                : $"Pegou: {data.displayName} ({HitsLeft} golpes)");
        }

        /// <summary>Golpe acertou alguém: gasta a arma. Devolve verdadeiro se quebrou agora.</summary>
        public bool RegisterHit(bool heavy)
        {
            if (Equipped == null) return false;
            HitsLeft = DurabilityMath.AfterHit(HitsLeft, Equipped.durability, heavy);
            if (!DurabilityMath.Broken(HitsLeft, Equipped.durability)) return false;
            string name = Equipped.displayName;
            Vector3 at = _model != null ? _model.transform.position : transform.position + Vector3.up;
            Impacts.Play(at, Vector3.up);
            SfxBank.Impact();
            ClearModel();
            Equipped = null;
            Notice?.Invoke($"{name} quebrou!");
            return true;
        }

        /// <summary>Larga a arma no chão, com o que restava de durabilidade.</summary>
        public void Drop()
        {
            if (Equipped == null) return;
            MeleeWeaponPickup.Spawn(Equipped, HitsLeft, transform.position + transform.forward * 0.6f + Vector3.up * 0.05f);
            ClearModel();
            Equipped = null;
        }

        /// <summary>Quem decide é o <see cref="WeaponVisuals"/>: mirando, a arma de fogo aparece no lugar.</summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_model != null) _model.SetActive(visible);
        }

        private void BuildModel()
        {
            ClearModel();
            if (_hand == null || Equipped == null) return;
            _model = MeleeWeaponPickup.BuildVisual(Equipped);
            _model.transform.SetParent(_hand, false);
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.Euler(Equipped.modelEuler);
            foreach (var t in _model.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = gameObject.tag;
            _model.SetActive(_visible);
        }

        private void ClearModel()
        {
            if (_model != null) Destroy(_model);
            _model = null;
        }
    }
}
