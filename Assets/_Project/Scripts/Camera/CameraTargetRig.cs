using Ecos.Combat;
using Ecos.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Ecos.CameraRig
{
    /// <summary>
    /// Gira o "alvo da câmera" (um filho do Gabo na altura do ombro) com o mouse/analógico.
    /// As câmeras Cinemachine (Third Person Follow) copiam essa rotação.
    /// Com alvo travado, mira entre o Gabo e o inimigo. Perto de inimigos, troca para a câmera de combate.
    /// </summary>
    public class CameraTargetRig : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera exploreCamera;
        [SerializeField] private CinemachineCamera combatCamera;
        [SerializeField] private LockOnTargeting lockOn;
        [SerializeField] private float sensitivity = 2.5f;
        [SerializeField] private Vector2 pitchLimits = new(-35f, 65f);
        [SerializeField] private float combatRadius = 8f;
        [SerializeField] private float lockOnTurnSpeed = 6f;

        private float _yaw;
        private float _pitch = 10f;

        public void Configure(Transform target, CinemachineCamera explore, CinemachineCamera combat, LockOnTargeting lockOnTargeting)
        {
            cameraTarget = target;
            exploreCamera = explore;
            combatCamera = combat;
            lockOn = lockOnTargeting;
        }

        private void Start()
        {
            if (cameraTarget != null) _yaw = cameraTarget.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (cameraTarget == null) return;

            bool canLook = GameManager.Instance == null || GameManager.Instance.CanPlayerMove;
            Combatant locked = lockOn != null ? lockOn.Current : null;

            if (locked != null)
            {
                Vector3 to = locked.AimPoint - cameraTarget.position;
                Quaternion goal = Quaternion.LookRotation(to);
                Vector3 e = goal.eulerAngles;
                float t = 1f - Mathf.Exp(-lockOnTurnSpeed * Time.unscaledDeltaTime);
                _yaw = Mathf.LerpAngle(_yaw, e.y, t);
                _pitch = Mathf.LerpAngle(_pitch, Mathf.Clamp(NormalizePitch(e.x), -10f, 25f), t);
            }
            else if (canLook)
            {
                // Tempo real: no Foco a câmera continua respondendo na velocidade normal.
                Vector2 look = GameInput.Look();
                _yaw += look.x * sensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, pitchLimits.x, pitchLimits.y);
            }

            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            UpdateCameraPriority(locked != null || EnemyNearby());
        }

        private bool EnemyNearby()
        {
            foreach (var c in Combatant.All)
                if (c.Alive && Vector3.Distance(c.transform.position, transform.position) < combatRadius)
                    return true;
            return false;
        }

        private void UpdateCameraPriority(bool combat)
        {
            if (exploreCamera == null || combatCamera == null) return;
            exploreCamera.Priority = combat ? 5 : 10;
            combatCamera.Priority = combat ? 10 : 5;
        }

        private static float NormalizePitch(float x) => x > 180f ? x - 360f : x;
    }
}
