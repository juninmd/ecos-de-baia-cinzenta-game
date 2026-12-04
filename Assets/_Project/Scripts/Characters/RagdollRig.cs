using System.Collections;
using System.Collections.Generic;
using Ecos.Combat;
using UnityEngine;

namespace Ecos.Characters
{
    /// <summary>
    /// Ragdoll gerado em tempo de execução a partir do esqueleto Humanoid (qualquer skin futura serve).
    /// 11 corpos rígidos (quadril, tronco, cabeça, braços e pernas) com CharacterJoint, limites no
    /// estilo do Ragdoll Wizard da Unity. Enquanto animado: corpos cinemáticos e colisores desligados
    /// (custo quase zero). Ao nocautear ou morrer: a animação desliga, os corpos herdam a velocidade
    /// do golpe/animação e caem de verdade. Ao levantar: o quadril vira a nova posição do personagem
    /// e a pose do chão se mistura de volta à animação.
    /// </summary>
    [DisallowMultipleComponent]
    public class RagdollRig : MonoBehaviour
    {
        public enum Mode { Animated, Ragdoll, Blending }

        [SerializeField] private float totalMass = 70f;
        [SerializeField] private float knockdownTime = 1.6f;
        [SerializeField] private float getUpBlendTime = 0.7f;

        private class Part
        {
            public HumanBodyBones Bone;
            public Transform T;
            public Rigidbody Body;
            public Collider Col;
            public Vector3 LastPos;
        }

        private readonly List<Part> _parts = new();
        private Animator _animator;
        private CharacterController _cc;
        private Transform _hips;
        private Transform[] _poseBones;
        private Quaternion[] _poseRot;
        private Vector3 _snapHipsPos;
        private Quaternion _snapHipsRot;
        private float _blend;
        private Coroutine _routine;

        public Mode Current { get; private set; } = Mode.Animated;
        public bool Built => _parts.Count > 0;
        public bool IsPhysical => Current == Mode.Ragdoll;
        /// <summary>Tempo total no chão + levantar (para a IA esperar). Inclui a espera de assentar.</summary>
        public float KnockdownTotal => knockdownTime + 1f + getUpBlendTime;

        public bool Build(Animator animator)
        {
            if (Built) return true;
            _animator = animator;
            _cc = GetComponent<CharacterController>();
            if (animator == null || !animator.isHuman || animator.avatar == null) return false;

            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (_hips == null || spine == null || head == null) return false;

            Vector3 right = transform.right, up = transform.up, fwd = transform.forward;
            Transform B(HumanBodyBones b) => animator.GetBoneTransform(b);
            Transform lUpLeg = B(HumanBodyBones.LeftUpperLeg), rUpLeg = B(HumanBodyBones.RightUpperLeg);
            Transform lUpArm = B(HumanBodyBones.LeftUpperArm), rUpArm = B(HumanBodyBones.RightUpperArm);
            if (lUpLeg == null || rUpLeg == null || lUpArm == null || rUpArm == null) return false;

            float hipWidth = Vector3.Distance(lUpLeg.position, rUpLeg.position);
            float shoulderWidth = Vector3.Distance(lUpArm.position, rUpArm.position);
            float spineLen = Vector3.Distance(_hips.position, spine.position);
            float torsoLen = Vector3.Distance(spine.position, head.position);
            float scale = Mathf.Max(0.3f, torsoLen + spineLen) / 0.75f; // ~1 num adulto de 1,75 m

            // Quadril (corpo raiz) e tronco: caixas alinhadas ao personagem.
            var hips = AddBox(HumanBodyBones.Hips, _hips, RagdollMath.Hips,
                Vector3.Lerp(_hips.position, spine.position, 0.5f) - up * spineLen * 0.25f,
                new Vector3(hipWidth * 1.7f, Mathf.Max(spineLen * 1.3f, 0.12f * scale), hipWidth * 1.1f));
            var torso = AddBox(HumanBodyBones.Spine, spine, RagdollMath.Torso,
                Vector3.Lerp(spine.position, head.position, 0.45f),
                new Vector3(shoulderWidth * 0.85f, torsoLen * 0.75f, shoulderWidth * 0.5f));
            Joint(torso, hips, right, fwd, -20f, 20f, 10f);

            var headPart = AddSphere(HumanBodyBones.Head, head, RagdollMath.Head,
                head.position + up * 0.09f * scale, 0.1f * scale);
            Joint(headPart, torso, right, fwd, -40f, 25f, 25f);

            // Pernas.
            foreach (bool left in new[] { true, false })
            {
                var upLeg = Limb(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg,
                    left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, RagdollMath.UpperLeg, 0.17f);
                var lowLeg = Limb(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg,
                    left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, RagdollMath.LowerLeg, 0.12f);
                Joint(upLeg, hips, right, fwd, -20f, 70f, 30f);
                Joint(lowLeg, upLeg, right, fwd, -80f, 0f, 0f);

                var upArm = Limb(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm,
                    left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, RagdollMath.UpperArm, 0.2f);
                var lowArm = Limb(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm,
                    left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, RagdollMath.LowerArm, 0.17f);
                Joint(upArm, torso, up, fwd, -70f, 10f, 50f);
                Joint(lowArm, upArm, fwd, up, -90f, 0f, 0f);
            }

            // Sem autocolisão: evita o "estouro" do primeiro quadro por colisores sobrepostos
            // e o empurrão contra a própria cápsula do CharacterController.
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_cc != null) Physics.IgnoreCollision(_parts[i].Col, _cc);
                for (int j = i + 1; j < _parts.Count; j++) Physics.IgnoreCollision(_parts[i].Col, _parts[j].Col);
            }

            _poseBones = _hips.GetComponentsInChildren<Transform>();
            _poseRot = new Quaternion[_poseBones.Length];
            SetPhysical(false);
            return true;
        }

        // ------------------------------------------------------------ estados

        /// <summary>Derruba o personagem e o levanta sozinho depois.</summary>
        public bool Knockdown(Vector3 impulseDir, float impulsePerKg, Vector3 point)
        {
            if (!Built || Current != Mode.Animated) return false;
            if (_routine != null) StopCoroutine(_routine);
            GoRagdoll(impulseDir, impulsePerKg, point);
            _routine = StartCoroutine(GetUpAfter(knockdownTime));
            return true;
        }

        /// <summary>Morte: ragdoll permanente.</summary>
        public void Die(Vector3 impulseDir, float impulsePerKg, Vector3 point)
        {
            if (!Built) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            if (Current != Mode.Ragdoll) GoRagdoll(impulseDir, impulsePerKg, point);
            else Push(impulseDir, impulsePerKg, point);
        }

        /// <summary>Volta na hora para a animação (renascer no checkpoint).</summary>
        public void Restore()
        {
            if (!Built) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            SetPhysical(false);
            _animator.enabled = true;
            _animator.Rebind();
            Current = Mode.Animated;
        }

        private void GoRagdoll(Vector3 dir, float perKg, Vector3 point)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _animator.enabled = false;
            SetPhysical(true);
            foreach (var p in _parts) p.Body.linearVelocity = Vector3.ClampMagnitude((p.T.position - p.LastPos) / dt, 6f); // herda o embalo
            Current = Mode.Ragdoll;
            Push(dir, perKg, point);
        }

        private void Push(Vector3 dir, float perKg, Vector3 point)
        {
            if (dir.sqrMagnitude < 1e-4f) return;
            dir = (dir.normalized + Vector3.up * 0.25f).normalized;
            var hit = Nearest(point);
            // Metade no osso atingido (gira o corpo), metade distribuída (empurra o todo).
            hit.Body.AddForceAtPosition(dir * (perKg * totalMass * 0.5f), point == Vector3.zero ? hit.T.position : point, ForceMode.Impulse);
            foreach (var p in _parts) p.Body.AddForce(dir * (perKg * 0.5f), ForceMode.VelocityChange);
        }

        private IEnumerator GetUpAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            // Espera assentar (no máximo +1 s) para não levantar no meio do voo.
            for (float t = 0f; t < 1f && _parts[0].Body.linearVelocity.sqrMagnitude > 0.25f; t += Time.deltaTime)
                yield return null;
            BeginGetUp();
            _routine = null;
        }

        private void BeginGetUp()
        {
            for (int i = 0; i < _poseBones.Length; i++) _poseRot[i] = _poseBones[i].localRotation;
            _snapHipsPos = _hips.position;
            _snapHipsRot = _hips.rotation;
            SetPhysical(false);

            // O personagem "acorda" onde o quadril caiu.
            // Distância do root até os pés: o pivô do visual está no quadril, então medir contra
            // ele enterrava o CharacterController ~1 m no chão ao levantar.
            float rootAboveFeet = _cc != null
                ? transform.position.y - _cc.bounds.min.y
                : transform.position.y - _animator.transform.position.y;
            Vector3 target = new(_snapHipsPos.x, transform.position.y, _snapHipsPos.z);
            if (Physics.Raycast(_snapHipsPos + Vector3.up * 0.5f, Vector3.down, out var ground, 3f, ~0, QueryTriggerInteraction.Ignore))
                target.y = ground.point.y + rootAboveFeet;
            bool ccOn = _cc != null && _cc.enabled;
            if (_cc != null) _cc.enabled = false;
            transform.position = target;
            if (_cc != null) _cc.enabled = ccOn;

            _hips.SetPositionAndRotation(_snapHipsPos, _snapHipsRot);
            _animator.enabled = true;
            _animator.Rebind();
            _blend = 0f;
            Current = Mode.Blending;
        }

        private void LateUpdate()
        {
            if (!Built) return;
            if (Current == Mode.Blending)
            {
                _blend += Time.deltaTime / Mathf.Max(0.05f, getUpBlendTime);
                float w = Mathf.SmoothStep(0f, 1f, _blend);
                for (int i = 0; i < _poseBones.Length; i++)
                    _poseBones[i].localRotation = Quaternion.Slerp(_poseRot[i], _poseBones[i].localRotation, w);
                _hips.SetPositionAndRotation(Vector3.Lerp(_snapHipsPos, _hips.position, w),
                    Quaternion.Slerp(_snapHipsRot, _hips.rotation, w));
                if (_blend >= 1f) Current = Mode.Animated;
            }
            if (Current != Mode.Ragdoll)
                foreach (var p in _parts) p.LastPos = p.T.position;
        }

        private void SetPhysical(bool on)
        {
            foreach (var p in _parts)
            {
                p.Body.isKinematic = !on;
                p.Body.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
                p.Body.collisionDetectionMode = on ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.Discrete;
                p.Col.enabled = on;
                if (on) p.Body.WakeUp();
            }
        }

        private Part Nearest(Vector3 point)
        {
            if (point == Vector3.zero) return _parts.Count > 1 ? _parts[1] : _parts[0]; // tronco
            Part best = _parts[0];
            float bestD = float.MaxValue;
            foreach (var p in _parts)
            {
                float d = (p.Col.transform.position - point).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        // ------------------------------------------------------------ montagem

        private Part Limb(HumanBodyBones bone, HumanBodyBones end, float massFraction, float radiusOfLength)
        {
            Transform a = _animator.GetBoneTransform(bone), b = _animator.GetBoneTransform(end);
            if (a == null || b == null) return null;
            Vector3 dir = b.position - a.position;
            float len = dir.magnitude;
            if (len < 0.01f) return null;
            // Encolhe as pontas para os colisores não se sobreporem na pose inicial.
            var shape = Shape(a, a.position + dir * 0.5f, Quaternion.FromToRotation(Vector3.up, dir / len));
            var cap = shape.AddComponent<CapsuleCollider>();
            cap.direction = 1;
            cap.radius = Mathf.Max(0.03f, len * radiusOfLength);
            cap.height = Mathf.Max(cap.radius * 2f, len * 0.9f);
            return AddPart(bone, a, cap, massFraction);
        }

        private Part AddBox(HumanBodyBones bone, Transform t, float massFraction, Vector3 center, Vector3 size)
        {
            var box = Shape(t, center, transform.rotation).AddComponent<BoxCollider>();
            box.size = size;
            return AddPart(bone, t, box, massFraction);
        }

        private Part AddSphere(HumanBodyBones bone, Transform t, float massFraction, Vector3 center, float radius)
        {
            var s = Shape(t, center, transform.rotation).AddComponent<SphereCollider>();
            s.radius = radius;
            return AddPart(bone, t, s, massFraction);
        }

        /// <summary>Filho com escala 1 no mundo: as medidas dos colisores ficam em metros, sem distorção.</summary>
        private static GameObject Shape(Transform bone, Vector3 worldPos, Quaternion worldRot)
        {
            var go = new GameObject("Ragdoll_" + bone.name);
            go.transform.SetParent(bone, false);
            go.transform.SetPositionAndRotation(worldPos, worldRot);
            Vector3 s = bone.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));
            go.layer = bone.gameObject.layer;
            return go;
        }

        private Part AddPart(HumanBodyBones bone, Transform t, Collider col, float massFraction)
        {
            var rb = t.gameObject.AddComponent<Rigidbody>();
            rb.mass = Mathf.Max(0.5f, totalMass * massFraction);
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.6f;
            rb.solverIterations = 12;
            var part = new Part { Bone = bone, T = t, Body = rb, Col = col, LastPos = t.position };
            _parts.Add(part);
            return part;
        }

        private static void Joint(Part child, Part parent, Vector3 worldTwist, Vector3 worldSwing,
            float lowTwist, float highTwist, float swing)
        {
            if (child == null || parent == null) return;
            var j = child.T.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = parent.Body;
            j.axis = SnapAxis(child.T.InverseTransformDirection(worldTwist));
            j.swingAxis = SnapAxis(child.T.InverseTransformDirection(worldSwing));
            j.anchor = Vector3.zero;
            j.enableProjection = true;
            j.lowTwistLimit = new SoftJointLimit { limit = lowTwist };
            j.highTwistLimit = new SoftJointLimit { limit = highTwist };
            j.swing1Limit = new SoftJointLimit { limit = swing };
            j.swing2Limit = new SoftJointLimit { limit = swing };
        }

        /// <summary>Arredonda para o eixo local mais próximo (como o Ragdoll Wizard).</summary>
        public static Vector3 SnapAxis(Vector3 v)
        {
            Vector3 a = new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
            if (a.y >= a.z) return new Vector3(0f, Mathf.Sign(v.y), 0f);
            return new Vector3(0f, 0f, Mathf.Sign(v.z));
        }
    }
}
