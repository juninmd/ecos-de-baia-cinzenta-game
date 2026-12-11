using System.Collections.Generic;
using Ecos.Combat;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Modelo da arma na mão direita: troca com a arma, pinta com a skin, balança ao andar, dá o coice
    /// no tiro e gira na inspeção (J). Também diz ao <see cref="Arsenal"/> onde fica a boca do cano.
    /// Com arma branca equipada e sem mirar, mostra a arma branca no lugar da de fogo.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class WeaponVisuals : MonoBehaviour
    {
        [SerializeField] private string handBone = "hand_r";
        [SerializeField] private string legacyModelName = "Pistola (mão)";
        [SerializeField] private float swayAmplitude = 0.006f;

        private readonly Dictionary<WeaponData, (GameObject go, Vector3 muzzleLocal)> _models = new();
        private Transform _hand;
        private Transform _pivot;
        private GameObject _legacy;
        private Vector3 _legacyMuzzle;
        private WeaponData _current;
        private GameObject _shown;
        private Vector3 _muzzleLocal;
        private float _kick;
        private Arsenal _arsenal;
        private MeleeWeaponHolder _melee;
        private Ecos.Player.PlayerController _mover;

        public Transform Hand => _hand;
        public bool HasMuzzle => _shown != null && _shown.activeInHierarchy;
        public Vector3 MuzzlePosition => _shown != null ? _shown.transform.TransformPoint(_muzzleLocal) : transform.position;

        /// <summary>Inspecionando a arma (J): o HUD pode mostrar skin e desgaste.</summary>
        public bool Inspecting { get; private set; }

        private void Awake()
        {
            _arsenal = GetComponent<Arsenal>();
            _melee = GetComponent<MeleeWeaponHolder>();
            _mover = GetComponent<Ecos.Player.PlayerController>();
            _hand = FindHand();
            if (_hand == null) return;
            var pivotGo = new GameObject("Arma (pivô)");
            _pivot = pivotGo.transform;
            _pivot.SetParent(_hand, false);
            var legacy = _hand.Find(legacyModelName);
            if (legacy != null)
            {
                _legacy = legacy.gameObject;
                _legacy.transform.SetParent(_pivot, true);
                _legacyMuzzle = FarEnd(_legacy, _hand.position);
            }
        }

        private Transform FindHand()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == handBone) return t;
            var animator = GetComponentInChildren<Animator>();
            return animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        }

        /// <summary>Mostra o modelo da arma (cria na primeira vez).</summary>
        public void Show(WeaponData weapon)
        {
            _current = weapon;
            if (_pivot == null) return;
            foreach (var pair in _models) pair.Value.go.SetActive(false);
            if (_legacy != null) _legacy.SetActive(false);

            if (weapon != null && weapon.model != null)
            {
                if (!_models.TryGetValue(weapon, out var entry))
                {
                    entry = Spawn(weapon);
                    _models[weapon] = entry;
                }
                _shown = entry.go;
                _muzzleLocal = entry.muzzleLocal;
            }
            else
            {
                _shown = _legacy;
                _muzzleLocal = _legacy != null ? _legacyMuzzle : Vector3.zero;
            }
            if (_shown != null) _shown.SetActive(true);
            RefreshSkin();
        }

        /// <summary>Repinta com a skin gravada para a arma na mão.</summary>
        public void RefreshSkin()
        {
            if (_shown == null || _current == null) return;
            var skin = WeaponSkinStore.Skin(_current.Id);
            SkinApplier.Apply(_shown, skin, WeaponSkinStore.Wear(_current.Id, skin));
        }

        /// <summary>Coice visual: a arma recua um pouco na mão e volta.</summary>
        public void Kick(float strength) => _kick = Mathf.Min(1.5f, _kick + Mathf.Max(0.2f, strength * 0.25f));

        private (GameObject, Vector3) Spawn(WeaponData weapon)
        {
            var go = Instantiate(weapon.model, _pivot, false);
            go.name = $"Arma: {weapon.displayName}";
            ModelFit.StripColliders(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = gameObject.tag;
            go.transform.localPosition = weapon.modelOffset;
            go.transform.localRotation = Quaternion.Euler(weapon.modelEuler);
            go.transform.localScale = Vector3.one;
            ModelFit.FitLength(go, weapon.modelLength);
            return (go, FarEnd(go, _hand.position));
        }

        /// <summary>
        /// Boca do cano, em espaço local do modelo: das duas pontas do lado mais comprido,
        /// a mais longe da mão (a mão segura o cabo, o cano aponta para fora).
        /// </summary>
        private static Vector3 FarEnd(GameObject go, Vector3 hand)
        {
            if (!ModelFit.TryBounds(go, out var b)) return Vector3.zero;
            Vector3 s = b.size;
            Vector3 axis = s.x >= s.y && s.x >= s.z ? Vector3.right : s.y >= s.z ? Vector3.up : Vector3.forward;
            float half = Vector3.Dot(s, axis) * 0.5f;
            Vector3 a = b.center + axis * half, c = b.center - axis * half;
            Vector3 end = (a - hand).sqrMagnitude >= (c - hand).sqrMagnitude ? a : c;
            return go.transform.InverseTransformPoint(end);
        }

        private void LateUpdate()
        {
            if (_pivot == null) return;
            if (_melee == null) _melee = GetComponent<MeleeWeaponHolder>();
            bool aiming = _arsenal != null && _arsenal.Aiming;
            bool meleeOut = _melee != null && _melee.Equipped != null && !aiming;
            if (_shown != null && _shown.activeSelf == meleeOut) _shown.SetActive(!meleeOut);
            if (_melee != null) _melee.SetVisible(meleeOut);

            bool canAct = Ecos.Core.GameManager.Instance == null || Ecos.Core.GameManager.Instance.CanPlayerMove;
            Inspecting = canAct && !aiming && WeaponInput.InspectHeld();
            float speed01 = _mover != null ? Mathf.Clamp01(_mover.CurrentSpeed / 5f) : 0f;
            var (x, y) = SwayMath.Bob(Time.time, speed01, aiming ? swayAmplitude * 0.35f : swayAmplitude);
            _kick = SwayMath.KickDecay(_kick, 18f, Time.deltaTime);

            // Coice ao longo do cano, para trás: não depende de como o osso da mão está orientado.
            Vector3 barrel = Vector3.zero;
            if (_shown != null)
            {
                Vector3 muzzleInPivot = _pivot.InverseTransformPoint(_shown.transform.TransformPoint(_muzzleLocal));
                if (muzzleInPivot.sqrMagnitude > 0.0001f) barrel = muzzleInPivot.normalized;
            }
            _pivot.localPosition = new Vector3(x, y, 0f) - barrel * (_kick * 0.035f);
            _pivot.localRotation = Inspecting
                ? Quaternion.AngleAxis(Mathf.Sin(Time.unscaledTime * 1.4f) * 40f, Vector3.up) *
                  Quaternion.AngleAxis(Mathf.Sin(Time.unscaledTime * 0.9f) * 25f, Vector3.right)
                : Quaternion.identity;
        }
    }
}
