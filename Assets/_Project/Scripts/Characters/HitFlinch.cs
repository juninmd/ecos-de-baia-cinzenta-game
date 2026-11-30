using UnityEngine;

namespace Ecos.Characters
{
    /// <summary>
    /// Reação procedural ao golpe, por cima de qualquer animação: o tronco e a cabeça
    /// "tomam" o soco na direção certa e voltam com uma mola amortecida.
    /// Fica no objeto do Animator e roda no LateUpdate (depois da animação).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HitFlinch : MonoBehaviour
    {
        [SerializeField] private float stiffness = 170f;
        [SerializeField] private float damping = 16f;
        [SerializeField] private float maxAngle = 35f;
        [SerializeField] private float degreesPerUnit = 320f;

        private Transform[] _bones;
        private readonly float[] _share = { 0.3f, 0.45f, 0.25f }; // coluna, peito, cabeça
        private Vector3 _angle, _velocity;
        private RagdollRig _rig;

        private void Awake()
        {
            var a = GetComponent<Animator>();
            _rig = GetComponentInParent<RagdollRig>();
            if (a == null || !a.isHuman) { enabled = false; return; }
            _bones = new[]
            {
                a.GetBoneTransform(HumanBodyBones.Spine),
                a.GetBoneTransform(HumanBodyBones.Chest) ?? a.GetBoneTransform(HumanBodyBones.UpperChest),
                a.GetBoneTransform(HumanBodyBones.Head),
            };
        }

        /// <summary>direction: para onde o golpe empurra (do agressor para a vítima). strength ~1 leve, ~2 forte.</summary>
        public void Kick(Vector3 direction, float strength)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction.sqrMagnitude < 1e-4f) direction = -transform.forward;
            // Girar em torno de (cima × direção) inclina o "cima" do tronco para a direção do golpe.
            Vector3 axis = Vector3.Cross(Vector3.up, direction.normalized);
            _velocity += axis * (degreesPerUnit * strength);
            // Um pouco de torção, para não parecer sempre o mesmo golpe.
            _velocity += Vector3.up * (Random.Range(-1f, 1f) * degreesPerUnit * 0.35f * strength);
        }

        private void LateUpdate()
        {
            if (_rig != null && _rig.Current != RagdollRig.Mode.Animated) { _angle = _velocity = Vector3.zero; return; }
            if (_angle.sqrMagnitude < 1e-4f && _velocity.sqrMagnitude < 1e-3f) return;

            RagdollMath.SpringStep(ref _angle, ref _velocity, stiffness, damping, Time.deltaTime);
            _angle = Vector3.ClampMagnitude(_angle, maxAngle);

            float deg = _angle.magnitude;
            if (deg < 0.01f) return;
            Vector3 axis = _angle / deg;
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null)
                    _bones[i].rotation = Quaternion.AngleAxis(deg * _share[i], axis) * _bones[i].rotation;
        }
    }
}
