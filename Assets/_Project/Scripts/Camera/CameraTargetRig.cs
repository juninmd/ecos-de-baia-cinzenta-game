using Ecos.Combat;
using Ecos.Core;
using Ecos.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Ecos.CameraRig
{
    /// <summary>
    /// Gira o "alvo da câmera" (filho do Gabo, na altura do ombro) com mouse/analógico.
    /// As câmeras Cinemachine (Third Person Follow) copiam essa rotação.
    /// Mirando, a câmera cola no ombro e aproxima (RE4 / Max Payne); travado, olha entre o
    /// Gabo e o inimigo; perto de inimigos, troca para a câmera de combate.
    /// </summary>
    public class CameraTargetRig : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera exploreCamera;
        [SerializeField] private CinemachineCamera combatCamera;
        [SerializeField] private LockOnTargeting lockOn;
        [SerializeField] private Arsenal weapons;
        [SerializeField] private float sensitivity = 2.5f;
        [SerializeField] private Vector2 pitchLimits = new(-35f, 65f);
        [SerializeField] private float combatRadius = 8f;
        [SerializeField] private float lockOnTurnSpeed = 6f;

        [Header("Mira (ombro)")]
        [SerializeField] private float aimDistance = 2.1f;
        [SerializeField] private float aimFov = 40f;
        [SerializeField, Range(0.1f, 1f)] private float aimSensitivity = 0.55f;
        [SerializeField] private float shoulderShift = 0.2f;
        [SerializeField] private float zoomSharpness = 12f;

        [Header("Queda (Último Recurso)")]
        [Tooltip("Quanto o ponto de vista desce quando o Gabo está no chão.")]
        [SerializeField] private float downedDrop = 0.52f;
        [SerializeField] private float downedSharpness = 6f;

        [Header("Mergulho (shootdodge)")]
        [Tooltip("A câmera abre o campo de visão no voo: a sensação de velocidade.")]
        [SerializeField] private float diveFovKick = 7f;
        [SerializeField] private float divePitchKick = 3.5f;
        [Tooltip("Inclinação lateral da câmera (graus) para o lado do mergulho.")]
        [SerializeField] private float diveRoll = 7f;
        [SerializeField] private float diveSharpness = 9f;

        private CinemachineThirdPersonFollow _exploreFollow;
        private CinemachineThirdPersonFollow _combatFollow;
        private Vector3 _exploreShoulder, _combatShoulder;
        private float _exploreArm, _combatArm, _exploreDistance, _combatDistance, _exploreFov, _combatFov;
        private float _yaw;
        private float _pitch = 6f;
        private Vector3 _targetHome;
        private float _downedBlend;
        private float _diveBlend;
        private PlayerController _player;

        /// <summary>No chão: o ponto de vista desce até quase o asfalto.</summary>
        public bool Downed { get; set; }

        /// <summary>Olhar preso neste alvo (quem derrubou o Gabo), ignorando o mouse.</summary>
        public Transform FocusTarget { get; set; }

        public void Configure(Transform target, CinemachineCamera explore, CinemachineCamera combat,
            LockOnTargeting lockOnTargeting, Arsenal arsenal)
        {
            cameraTarget = target;
            exploreCamera = explore;
            combatCamera = combat;
            lockOn = lockOnTargeting;
            weapons = arsenal;
        }

        private void Start()
        {
            _player = GetComponent<PlayerController>();
            if (cameraTarget != null)
            {
                _yaw = cameraTarget.eulerAngles.y;
                _targetHome = cameraTarget.localPosition;
            }
            if (weapons == null) weapons = GetComponent<Arsenal>();
            CacheCamera(exploreCamera, out _exploreFollow, out _exploreShoulder, out _exploreArm,
                out _exploreDistance, out _exploreFov);
            CacheCamera(combatCamera, out _combatFollow, out _combatShoulder, out _combatArm,
                out _combatDistance, out _combatFov);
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
            bool aiming = weapons != null && weapons.Aiming;

            if (FocusTarget != null)
                AimAt(FocusTarget.position + Vector3.up * 0.9f, lockOnTurnSpeed * 1.6f);
            else if (locked != null)
                AimAt(locked.AimPoint, lockOnTurnSpeed);
            else if (canLook && !Downed)
            {
                // Tempo real: no bullet time a câmera continua respondendo na velocidade normal.
                Vector2 look = GameInput.Look();
                float scale = aiming ? aimSensitivity : 1f;
                _yaw += look.x * sensitivity * scale;
                _pitch = Mathf.Clamp(_pitch - look.y * sensitivity * scale, pitchLimits.x, pitchLimits.y);
            }

            UpdateDivePose();

            float roll = 0f;
            if (_diveBlend > 0.001f && _player != null)
            {
                float side = Vector3.Dot(_player.DiveDirection, cameraTarget.right);
                roll = -diveRoll * _diveBlend * (side < 0f ? -1f : 1f);
            }
            cameraTarget.rotation = Quaternion.Euler(_pitch + divePitchKick * _diveBlend, _yaw, roll);
            UpdateDownedPose();
            UpdateCameraPriority(locked != null || FocusTarget != null || EnemyNearby());
            UpdateAimPose(aiming, diveFovKick * _diveBlend);
        }

        /// <summary>No mergulho a câmera abre e inclina; ao levantar, volta.</summary>
        private void UpdateDivePose()
        {
            bool diving = _player != null && _player.Diving;
            _diveBlend = Mathf.MoveTowards(_diveBlend, diving ? 1f : 0f, Time.unscaledDeltaTime * diveSharpness);
        }

        /// <summary>Gira o alvo da câmera para um ponto, com a suavidade de quem olha.</summary>
        private void AimAt(Vector3 point, float speed)
        {
            Vector3 to = point - cameraTarget.position;
            if (to.sqrMagnitude < 0.0001f) return;
            Vector3 e = Quaternion.LookRotation(to).eulerAngles;
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            _yaw = Mathf.LerpAngle(_yaw, e.y, t);
            _pitch = Mathf.LerpAngle(_pitch, Mathf.Clamp(NormalizePitch(e.x), -10f, 25f), t);
        }

        /// <summary>
        /// Coice do tiro: empurra a mira para cima (pitch negativo) e para o lado. A câmera
        /// continua respondendo ao mouse por cima do recuo.
        /// </summary>
        public void AddRecoil(float pitchKick, float yawKick)
        {
            _pitch = Mathf.Clamp(_pitch - pitchKick, pitchLimits.x, pitchLimits.y);
            _yaw += yawKick;
        }

        private void UpdateDownedPose()
        {
            float goal = Downed ? 1f : 0f;
            _downedBlend = Mathf.MoveTowards(_downedBlend, goal, Time.unscaledDeltaTime * downedSharpness);
            cameraTarget.localPosition = _targetHome - Vector3.up * (downedDrop * _downedBlend);
        }

        /// <summary>Aproxima a câmera do ombro e estreita o campo de visão ao mirar.</summary>
        private void UpdateAimPose(bool aiming, float fovOffset)
        {
            float t = 1f - Mathf.Exp(-zoomSharpness * Time.unscaledDeltaTime);
            Zoom(_exploreFollow, exploreCamera, aiming, t,
                _exploreShoulder, _exploreArm, _exploreDistance, _exploreFov + fovOffset, 0.3f);
            Zoom(_combatFollow, combatCamera, aiming, t,
                _combatShoulder, _combatArm, _combatDistance, _combatFov + fovOffset, 1f);
        }

        private void Zoom(CinemachineThirdPersonFollow follow, CinemachineCamera vcam, bool aiming, float t,
            Vector3 shoulder, float arm, float distance, float fov, float sideFactor)
        {
            Vector3 aimShoulder = shoulder + new Vector3(shoulderShift * sideFactor, 0.05f, 0f);
            if (follow != null)
            {
                follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, aiming ? aimDistance : distance, t);
                follow.ShoulderOffset = Vector3.Lerp(follow.ShoulderOffset, aiming ? aimShoulder : shoulder, t);
                follow.VerticalArmLength = Mathf.Lerp(follow.VerticalArmLength, aiming ? arm * 0.7f : arm, t);
            }
            if (vcam != null)
                vcam.Lens.FieldOfView = Mathf.Lerp(vcam.Lens.FieldOfView, aiming ? aimFov : fov, t);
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
