using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>Mantém o objeto (ex.: a chuva) sobre a câmera principal, sem girar junto.</summary>
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new(0f, 9f, 3f);
        private Transform _cam;

        public void Configure(Vector3 followOffset) => offset = followOffset;

        private void LateUpdate()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
            }
            Vector3 fwd = Vector3.ProjectOnPlane(_cam.forward, Vector3.up).normalized;
            transform.position = _cam.position + Vector3.up * offset.y + fwd * offset.z;
        }
    }
}
