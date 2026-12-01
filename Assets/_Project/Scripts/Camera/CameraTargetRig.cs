using Ecos.Combat;
using Ecos.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Ecos.CameraRig
{
    /// <summary>
    /// Gira o "alvo da câmera" (filho do Gabo, na altura do ombro) com mouse/analógico.
    /// As câmeras Cinemachine (Third Person Follow) copiam essa rotação.
    /// Mirando, a câmera cola no ombro e aproxima (RE4 / Max Payne); travado, olha entre o
    /// Gabo e o inimigo; perto de inimigos, afasta um pouco (sem trocar de câmera, sem tranco).
    /// Roda antes do CinemachineBrain para a câmera nunca usar a rotação do quadro anterior.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class CameraTargetRig : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera exploreCamera;
        [SerializeField] private CinemachineCamera combatCamera;
        [SerializeField] private LockOnTargeting lockOn;
        [SerializeField] private Pistol pistol;
        [Tooltip("Multiplica a sensibilidade escolhida na pausa.")]
        [SerializeField] private float lookScale = 1f;
        [SerializeField] private Vector2 pitchLimits = new(-35f, 65f);
        [SerializeField] private float combatRadius = 8f;
        [SerializeField] private float lockOnTurnSpeed = 6f;
        [Tooltip("Segundos para afastar/aproximar a câmera ao entrar/sair de combate.")]
        [SerializeField] private float combatBlendTime = 0.8f;

        [Header("Mira (ombro)")]
        [SerializeField] private float aimDistance = 2.1f;
        [SerializeField] private float aimFov = 40f;
        [SerializeField, Range(0.1f, 1f)] private float aimSensitivity = 0.55f;
        [SerializeField] private float shoulderShift = 0.2f;
        [SerializeField] private float zoomSharpness = 12f;

        private CinemachineThirdPersonFollow _exploreFollow;
        private CinemachineThirdPersonFollow _combatFollow;
        private Vector3 _exploreShoulder, _combatShoulder;
        private float _exploreArm, _combatArm, _exploreDistance, _combatDistance, _exploreFov, _combatFov;
        private float _yaw;
        private float _pitch = 6f;
        private float _combat; // 0 = explorando, 1 = combate (afastamento suave)

        public void Configure(Transform target, CinemachineCamera explore, CinemachineCamera combat,
            LockOnTargeting lockOnTargeting, Pistol pistolComponent)
        {
            cameraTarget = target;
            exploreCamera = explore;
            combatCamera = combat;
            lockOn = lockOnTargeting;
            pistol = pistolComponent;
        }

        private void Start()
        {
            if (cameraTarget != null) _yaw = cameraTarget.eulerAngles.y;
            if (pistol == null) pistol = GetComponent<Pistol>();
            CacheCamera(exploreCamera, out _exploreFollow, out _exploreShoulder, out _exploreArm,
                out _exploreDistance, out _exploreFov);
            CacheCamera(combatCamera, out _combatFollow, out _combatShoulder, out _combatArm,
                out _combatDistance, out _combatFov);
            // Uma câmera só: a de combate vira referência de enquadramento, não troca com blend de 1,2 s.
            if (exploreCamera != null) exploreCamera.Priority = 10;
            if (combatCamera != null) combatCamera.Priority = 0;
            if (_combatFollow == null) { _combatShoulder = _exploreShoulder; _combatArm = _exploreArm; _combatDistance = _exploreDistance + 0.8f; _combatFov = _exploreFov; }
        }

        private static void CacheCamera(CinemachineCamera vcam, out CinemachineThirdPersonFollow follow,
            out Vector3 shoulder, out float arm, out float distance, out float fov)
        {
            follow = vcam != null ? vcam.GetComponent<CinemachineThirdPersonFollow>() : null;
            shoulder = follow != null ? follow.ShoulderOffset : Vector3.zero;
            arm = follow != null ? follow.VerticalArmLength : 0.35f;
            distance = follow != null ? follow.CameraDistance : 4f;
            fov = vcam != null ? vcam.Lens.FieldOfView : 55f;
        }

        private void LateUpdate()
        {
            if (cameraTarget == null) return;

            bool canLook = GameManager.Instance == null || GameManager.Instance.CanPlayerMove;
            Combatant locked = lockOn != null ? lockOn.Current : null;
            bool aiming = pistol != null && pistol.Aiming;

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
                // Tempo real: no bullet time a câmera continua respondendo na velocidade normal.
                float scale = lookScale * GameSettings.Sensitivity * (aiming ? aimSensitivity : 1f);
                Vector2 mouse = GameInput.LookMouse();
                Vector2 stick = GameInput.LookStick();
                float dt = Time.unscaledDeltaTime;
                float invert = GameSettings.InvertY ? -1f : 1f;
                _yaw += LookMath.Delta(mouse.x, stick.x, scale, dt);
                _pitch = Mathf.Clamp(_pitch - LookMath.Delta(mouse.y, stick.y, scale * 0.8f, dt) * invert,
                    pitchLimits.x, pitchLimits.y);
            }

            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            bool combat = locked != null || EnemyNearby();
            _combat = Mathf.MoveTowards(_combat, combat ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.05f, combatBlendTime));
            UpdateAimPose(aiming);
        }

        /// <summary>Aproxima a câmera do ombro e estreita o campo de visão ao mirar; afasta em combate.</summary>
        private void UpdateAimPose(bool aiming)
        {
            if (_exploreFollow == null || exploreCamera == null) return;
            float t = 1f - Mathf.Exp(-zoomSharpness * Time.unscaledDeltaTime);
            float k = Mathf.SmoothStep(0f, 1f, _combat);
            Vector3 shoulder = Vector3.Lerp(_exploreShoulder, _combatShoulder, k);
            float arm = Mathf.Lerp(_exploreArm, _combatArm, k);
            float distance = Mathf.Lerp(_exploreDistance, _combatDistance, k);
            float fov = Mathf.Lerp(_exploreFov, _combatFov, k);

            Vector3 aimShoulder = shoulder + new Vector3(shoulderShift, 0.05f, 0f);
            _exploreFollow.CameraDistance = Mathf.Lerp(_exploreFollow.CameraDistance, aiming ? aimDistance : distance, t);
            _exploreFollow.ShoulderOffset = Vector3.Lerp(_exploreFollow.ShoulderOffset, aiming ? aimShoulder : shoulder, t);
            _exploreFollow.VerticalArmLength = Mathf.Lerp(_exploreFollow.VerticalArmLength, aiming ? arm * 0.7f : arm, t);
            exploreCamera.Lens.FieldOfView = Mathf.Lerp(exploreCamera.Lens.FieldOfView, aiming ? aimFov : fov, t);
        }

        private bool EnemyNearby()
        {
            foreach (var c in Combatant.All)
                if (c.Alive && Vector3.Distance(c.transform.position, transform.position) < combatRadius)
                    return true;
            return false;
        }

        private static float NormalizePitch(float x) => x > 180f ? x - 360f : x;
    }
}
