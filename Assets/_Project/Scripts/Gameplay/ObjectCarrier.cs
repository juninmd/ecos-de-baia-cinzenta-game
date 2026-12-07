using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Mão do Gabo para objetos soltos: E pega um <see cref="Throwable"/>; com ele na mão,
    /// clique/X arremessa para onde a câmera olha (com arco) e E solta no chão.
    /// </summary>
    public class ObjectCarrier : MonoBehaviour
    {
        public static ObjectCarrier Instance { get; private set; }

        [SerializeField] private float throwSpeed = 16f;
        [SerializeField] private Vector3 holdOffset = new(0.35f, 1.35f, 0.45f);

        private Throwable _held;
        private int _pickedFrame;
        public bool Carrying => _held != null;
        public Throwable Held => _held;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void PickUp(Throwable t)
        {
            if (Carrying || t == null) return;
            _held = t;
            _pickedFrame = Time.frameCount;
            t.Body.isKinematic = true;
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
            t.transform.SetParent(transform, true);
            SfxBank.Ui();
            Ecos.UI.TutorialHints.Instance?.Once("arremesso", "Clique (ou X) arremessa: o barulho atrai capangas. E solta.");
        }

        private void LateUpdate()
        {
            if (_held == null) return;
            _held.transform.localPosition = Vector3.Lerp(_held.transform.localPosition, holdOffset, Time.deltaTime * 14f);
            bool canAct = Ecos.Core.GameManager.Instance == null || Ecos.Core.GameManager.Instance.CanPlayerMove;
            if (!canAct || Time.frameCount == _pickedFrame) return;
            if (Ecos.Core.GameInput.LightAttackPressed()) Throw();
            else if (Ecos.Core.GameInput.InteractPressed()) Drop();
        }

        private void Release(out Rigidbody rb)
        {
            var t = _held;
            _held = null;
            t.transform.SetParent(null, true);
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = true;
            rb = t.Body;
            rb.isKinematic = false;
            t.OnThrown(gameObject);
        }

        private void Throw()
        {
            var cam = UnityEngine.Camera.main;
            Vector3 dir = cam != null ? cam.transform.forward : transform.forward;
            // Mira onde a câmera aponta; o arco vem do ângulo balístico até o ponto (se alcançável).
            Vector3 origin = _held.transform.position;
            Vector3 aim = origin + dir * 20f;
            if (cam != null && Physics.Raycast(cam.transform.position, dir, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                aim = hit.point;
            Vector3 flat = aim - origin;
            float height = flat.y;
            flat.y = 0f;
            Vector3 velocity = dir * throwSpeed;
            if (flat.sqrMagnitude > 0.25f && ThrowMath.LaunchAngle(flat.magnitude, height, throwSpeed, Physics.gravity.y, out float deg))
                velocity = Quaternion.AngleAxis(-deg, Vector3.Cross(Vector3.up, flat.normalized)) * flat.normalized * throwSpeed;
            Release(out var rb);
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
            SfxBank.Swing();
        }

        private void Drop()
        {
            Release(out var rb);
            rb.linearVelocity = transform.forward * 1.5f;
        }
    }
}
