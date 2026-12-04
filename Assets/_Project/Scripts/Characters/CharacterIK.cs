using System;
using UnityEngine;

namespace Ecos.Characters
{
    /// <summary>
    /// IK nativo do Humanoid (sem pacote extra), no objeto do Animator:
    ///  • pés colados no chão (degrau, calçada, corpo caído) com ajuste do quadril;
    ///  • cabeça e olhar seguindo um alvo (inimigo travado, o Gabo, quem fala);
    ///  • root motion "manual": estados com a tag RootMotion empurram o CharacterController
    ///    (ex.: tranco para trás do Hit_Knockback_RM), o resto fica no lugar.
    /// Precisa de "IK Pass" ligado na camada 0 do Animator (o CharacterPrefabBuilder liga).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterIK : MonoBehaviour
    {
        [Header("Pés")]
        [SerializeField] private bool footIk = true;
        [SerializeField] private float rayAbove = 0.5f;
        [SerializeField] private float rayBelow = 0.6f;
        [SerializeField] private float maxPelvisDrop = 0.35f;
        [SerializeField] private float pelvisLerp = 10f;

        [Header("Olhar")]
        [SerializeField] private float lookRange = 8f;
        [SerializeField, Range(0f, 1f)] private float lookWeight = 0.75f;
        [SerializeField] private float lookLerp = 4f;

        public static readonly int RootMotionTag = Animator.StringToHash("RootMotion");

        /// <summary>Ponto para onde olhar (null = olhar livre). Definido pelo CharacterPhysicsRig.</summary>
        public Func<Vector3?> LookProvider;

        private Animator _animator;
        private Transform _root;
        private CharacterController _cc;
        private RagdollRig _rig;
        private readonly RaycastHit[] _hits = new RaycastHit[6];
        private float _pelvisOffset, _lookW, _speed;
        private Vector3 _lastRootPos, _lookPoint;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            // deltaPosition só existe com root motion ligado; como este componente tem OnAnimatorMove,
            // o Unity não aplica nada sozinho — quem empurra o CharacterController somos nós.
            if (_animator != null) _animator.applyRootMotion = true;
            _cc = GetComponentInParent<CharacterController>();
            _rig = GetComponentInParent<RagdollRig>();
            _root = _cc != null ? _cc.transform : (transform.parent != null ? transform.parent : transform);
            _lastRootPos = _root.position;
        }

        private void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-5f);
            Vector3 d = _root.position - _lastRootPos;
            d.y = 0f;
            _speed = Mathf.Lerp(_speed, d.magnitude / dt, 0.2f);
            _lastRootPos = _root.position;
        }

        private bool Active => _rig == null || _rig.Current == RagdollRig.Mode.Animated;

        private void OnAnimatorMove()
        {
            if (_animator == null || !Active) return;
            if (_animator.GetCurrentAnimatorStateInfo(0).tagHash != RootMotionTag) return;
            Vector3 delta = _animator.deltaPosition;
            delta.y = 0f;
            if (_cc != null && _cc.enabled) _cc.Move(delta);
            else _root.position += delta;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            if (!Active)
            {
                // O rig saiu do Animated (ragdoll/levantando): zera o IK uma vez, senão o peso e
                // o alvo do quadro anterior continuam valendo quando o Animator volta pro blend.
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
                _animator.SetLookAtWeight(0f);
                _lookW = 0f;
                return;
            }
            if (footIk) SolveFeet();
            SolveLook();
        }

        private void SolveFeet()
        {
            bool grounded = _cc == null || !_cc.enabled || _cc.isGrounded;
            float w = grounded ? RagdollMath.FootIkWeight(_speed) : 0f;
            // O pivô do transform é o quadril (~0,95 m acima do pé): medir o chão a partir dele
            // fazia o raio nunca alcançar o asfalto e o IK nunca aplicar.
            float feetPlane = _cc != null ? _cc.bounds.min.y : transform.position.y - 0.9f;

            float offL = Foot(AvatarIKGoal.LeftFoot, w, feetPlane);
            float offR = Foot(AvatarIKGoal.RightFoot, w, feetPlane);

            // Abaixa o quadril para o pé mais baixo alcançar o chão (escada, meio-fio).
            float target = Mathf.Clamp(Mathf.Min(offL, offR, 0f), -maxPelvisDrop, 0f) * w;
            _pelvisOffset = Mathf.Lerp(_pelvisOffset, target, 1f - Mathf.Exp(-pelvisLerp * Time.deltaTime));
            _animator.bodyPosition += Vector3.up * _pelvisOffset;
        }

        /// <summary>Devolve quanto o chão está acima (+) ou abaixo (−) do plano dos pés.</summary>
        private float Foot(AvatarIKGoal goal, float weight, float feetPlane)
        {
            _animator.SetIKPositionWeight(goal, weight);
            _animator.SetIKRotationWeight(goal, weight);
            if (weight <= 0f) return 0f;

            Vector3 foot = _animator.GetIKPosition(goal);
            Vector3 origin = new(foot.x, feetPlane + rayAbove, foot.z);
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, _hits, rayAbove + rayBelow, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit ground = default;
            for (int i = 0; i < n; i++)
            {
                if (_hits[i].collider.transform.IsChildOf(_root)) continue; // a própria cápsula
                if (_hits[i].distance < best) { best = _hits[i].distance; ground = _hits[i]; }
            }
            if (best == float.MaxValue) { _animator.SetIKPositionWeight(goal, 0f); _animator.SetIKRotationWeight(goal, 0f); return 0f; }

            float offset = ground.point.y - feetPlane;
            _animator.SetIKPosition(goal, foot + Vector3.up * offset);
            _animator.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, ground.normal) * _animator.GetIKRotation(goal));
            return offset;
        }

        private void SolveLook()
        {
            Vector3? p = LookProvider?.Invoke();
            bool valid = false;
            if (p.HasValue)
            {
                Vector3 to = p.Value - _animator.bodyPosition;
                valid = to.sqrMagnitude < lookRange * lookRange
                        && Vector3.Angle(Vector3.ProjectOnPlane(to, Vector3.up), _root.forward) < 110f;
                if (valid) _lookPoint = p.Value;
            }
            _lookW = Mathf.MoveTowards(_lookW, valid ? lookWeight : 0f, lookLerp * Time.deltaTime);
            _animator.SetLookAtWeight(_lookW, 0.15f, 0.75f, 0.9f, 0.5f);
            if (_lookW > 0f) _animator.SetLookAtPosition(_lookPoint);
        }
    }
}
