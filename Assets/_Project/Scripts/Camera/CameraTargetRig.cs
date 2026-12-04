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
    /// Gabo e o inimigo; perto de inimigos, afasta um pouco (sem trocar de câmera, sem tranco).
    /// No Último Recurso o ponto de vista desce e trava em quem atirou; no shootdodge abre e inclina.
    /// Roda antes do CinemachineBrain para a câmera nunca usar a rotação do quadro anterior.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class CameraTargetRig : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera exploreCamera;
        [SerializeField] private CinemachineCamera combatCamera;
        [SerializeField] private LockOnTargeting lockOn;
        [SerializeField] private Arsenal weapons;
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

        [Header("Cobertura")]
        [Tooltip("Quanto o ponto de vista desce quando o Gabo encosta na cobertura.")]
        [SerializeField] private float coverDrop = 0.28f;

        private CinemachineThirdPersonFollow _exploreFollow;
        private CinemachineThirdPersonFollow _combatFollow;
        private Vector3 _exploreShoulder, _combatShoulder;
        private float _exploreArm, _combatArm, _exploreDistance, _combatDistance, _exploreFov, _combatFov;
        private float _yaw;
        private float _pitch = 6f;
        private float _combat; // 0 = explorando, 1 = combate (afastamento suave)
        private Vector3 _targetHome;
        private float _downedBlend;
        private float _coverBlend;
        private float _diveBlend;
        private PlayerController _player;

        /// <summary>No chão: o ponto de vista desce até quase o asfalto.</summary>
        public bool Downed { get; set; }

        /// <summary>Olhar preso neste alvo (quem derrubou o Gabo), ignorando o mouse.</summary>
        public Transform FocusTarget { get; set; }

        /// <summary>Na cobertura: o ponto de vista desce um pouco e a câmera fica mais rente.</summary>
        public bool Covered { get; set; }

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
            // Uma câmera só: a de combate vira referência de enquadramento, não troca com blend de 1,2 s.
            if (exploreCamera != null) exploreCamera.Priority = 10;
            if (combatCamera != null) combatCamera.Priority = 0;
            if (_combatFollow == null)
            {
                _combatShoulder = _exploreShoulder;
                _combatArm = _exploreArm;
                _combatDistance = _exploreDistance + 0.8f;
                _combatFov = _exploreFov;
            }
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
                float scale = lookScale * GameSettings.Sensitivity * (aiming ? aimSensitivity : 1f);
                Vector2 mouse = GameInput.LookMouse();
                Vector2 stick = GameInput.LookStick();
                float dt = Time.unscaledDeltaTime;
                float invert = GameSettings.InvertY ? -1f : 1f;
                _yaw += LookMath.Delta(mouse.x, stick.x, scale, dt);
                _pitch = Mathf.Clamp(_pitch - LookMath.Delta(mouse.y, stick.y, scale * 0.8f, dt) * invert,
                    pitchLimits.x, pitchLimits.y);
            }

            UpdateDivePose();
            UpdateDownedPose();

            float roll = 0f;
            if (_diveBlend > 0.001f && _player != null)
            {
                float side = Vector3.Dot(_player.DiveDirection, cameraTarget.right);
                roll = -diveRoll * _diveBlend * (side < 0f ? -1f : 1f);
            }
            cameraTarget.rotation = Quaternion.Euler(_pitch + divePitchKick * _diveBlend, _yaw, roll);

            bool combat = locked != null || FocusTarget != null || EnemyNearby();
            _combat = Mathf.MoveTowards(_combat, combat ? 1f : 0f,
                Time.unscaledDeltaTime / Mathf.Max(0.05f, combatBlendTime));
            UpdateAimPose(aiming, diveFovKick * _diveBlend);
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

        /// <summary>Reancora o olhar num yaw (respawn, teleporte): sem isto a câmera volta para onde ele morreu.</summary>
        public void SnapYaw(float yaw, float pitch = 6f)
        {
            _yaw = yaw;
            _pitch = pitch;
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

        /// <summary>No mergulho a câmera abre e inclina; ao levantar, volta.</summary>
        private void UpdateDivePose()
        {
            bool diving = _player != null && _player.Diving;
            _diveBlend = Mathf.MoveTowards(_diveBlend, diving ? 1f : 0f, Time.unscaledDeltaTime * diveSharpness);
        }

        private void UpdateDownedPose()
        {
            float down = Downed ? 1f : 0f;
            _downedBlend = Mathf.MoveTowards(_downedBlend, down, Time.unscaledDeltaTime * downedSharpness);
            float cover = Covered ? 1f : 0f;
            _coverBlend = Mathf.MoveTowards(_coverBlend, cover, Time.unscaledDeltaTime * downedSharpness);
            float drop = downedDrop * _downedBlend + coverDrop * _coverBlend;
            cameraTarget.localPosition = _targetHome - Vector3.up * drop;
        }

        /// <summary>Aproxima a câmera do ombro e estreita o campo de visão ao mirar; afasta em combate.</summary>
        private void UpdateAimPose(bool aiming, float fovOffset)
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
            exploreCamera.Lens.FieldOfView = Mathf.Lerp(exploreCamera.Lens.FieldOfView,
                (aiming ? aimFov : fov) + fovOffset, t);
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
