using Ecos.Core;
using UnityEngine;

namespace Ecos.CameraRig
{
    /// <summary>
    /// Câmera orbital simples com colisão. Placeholder até migrar para Cinemachine.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new(0f, 1.6f, 0f);
        [SerializeField] private float distance = 4f;
        [SerializeField] private float sensitivity = 3f;
        [SerializeField] private Vector2 pitchLimits = new(-30f, 70f);
        [SerializeField] private LayerMask collisionMask = ~0;

        private float _yaw;
        private float _pitch = 15f;

        public void SetTarget(Transform t) => target = t;

        private void LateUpdate()
        {
            if (target == null) return;

            bool canLook = GameManager.Instance == null || GameManager.Instance.CanPlayerMove;
            if (canLook)
            {
                Vector2 look = GameInput.Look();
                _yaw += look.x * sensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, pitchLimits.x, pitchLimits.y);
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 desired = pivot - rotation * Vector3.forward * distance;

            if (Physics.SphereCast(pivot, 0.2f, desired - pivot, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(target))
                desired = pivot + (desired - pivot).normalized * (hit.distance - 0.1f);

            transform.SetPositionAndRotation(desired, rotation);
        }
    }
}
