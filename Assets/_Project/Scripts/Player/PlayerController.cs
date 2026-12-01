using System;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Fx;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Movimento em terceira pessoa do Gabo, relativo à câmera, com pulo de verdade:
    /// gravidade, coyote time, buffer de comando, altura variável e controle no ar.
    /// Orientação (opção na pausa): no estilo "câmera" (padrão, Max Payne) o corpo encara para
    /// onde a câmera olha e as pernas seguem o input — para trás ele recua, sem dar meia-volta;
    /// no estilo "livre" vira para onde anda. Com alvo travado encara o inimigo; mirando, a câmera.
    /// Outros sistemas (luta, esquiva) podem travar o movimento ou empurrar o personagem.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Velocidade")]
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float sprintSpeed = 5f;
        [SerializeField] private float combatSpeed = 2.2f;
        [SerializeField] private float aimSpeed = 1.5f;
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float deceleration = 28f;
        [SerializeField] private float turnSpeed = 720f;
        [Tooltip("Quão rápido as pernas giram para a direção do passo (graus/s).")]
        [SerializeField] private float legTurnSpeed = 540f;
        [Header("Pulo e gravidade")]
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float pushStrength = 6f;
        [SerializeField] private float jumpHeight = 1.15f;
        [SerializeField] private float fallMultiplier = 1.7f;
        [SerializeField] private float jumpCut = 0.45f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.14f;
        [SerializeField, Range(0f, 1f)] private float airControl = 0.55f;

        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private LockOnTargeting _lockOn;
        private AnimatorBridge _anim;
        private Transform _visual;
        private Health _health;
        private float _legYaw;
        private bool _backward;
        private float _locoDir = 1f;
        private float _verticalVelocity;
        private float _coyoteLeft;
        private float _jumpBufferLeft;
        private float _diveUntil;
        private Vector3 _externalMotion;
        private Vector3 _planarVelocity;
        private bool _grounded;
        private bool _wasGrounded;
        private bool _jumping;

        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => _grounded;
        public bool IsAirborne => !_grounded;
        public bool IsJumping => _jumping;
        public float VerticalVelocity => _verticalVelocity;

        /// <summary>Quando verdadeiro, o input de andar é ignorado (golpe em andamento, esquiva).</summary>
        public bool MovementLocked { get; set; }

        /// <summary>A mira deixa o Gabo virado para onde a câmera aponta, andando de lado.</summary>
        public bool AimMode { get; set; }

        /// <summary>Avisa quando o personagem toca o chão (som de impacto, poeira).</summary>
        public event Action<float> Landed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _lockOn = GetComponent<LockOnTargeting>();
            var animator = GetComponentInChildren<Animator>();
            _anim = new AnimatorBridge(animator);
            _visual = animator != null && animator.transform != transform ? animator.transform : null;
            _health = GetComponent<Health>();
            ResolveCamera();
        }

        /// <summary>Deslocamento extra aplicado neste quadro (esquiva, avanço de golpe, empurrão).</summary>
        public void AddMotion(Vector3 worldDelta) => _externalMotion += worldDelta;

        /// <summary>Empurra o personagem para o alto (mergulho do shootdodge).</summary>
        public void LaunchDive(float duration, float upwardSpeed)
        {
            _diveUntil = Mathf.Max(_diveUntil, Time.time + Mathf.Max(0f, duration));
            if (_grounded) _verticalVelocity = Mathf.Max(_verticalVelocity, upwardSpeed);
            _grounded = false;
            _jumping = true;
        }

        /// <summary>Pede o pulo (o buffer resolve o timing). Usado pelo tour de prints.</summary>
        public void RequestJump() => _jumpBufferLeft = jumpBufferTime;

        /// <summary>Gira imediatamente para um ponto (usado ao golpear).</summary>
        public void FaceInstant(Vector3 worldPoint)
        {
            Vector3 dir = Vector3.ProjectOnPlane(worldPoint - transform.position, Vector3.up);
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _verticalVelocity = 0f;
            _planarVelocity = Vector3.zero;
            _jumpBufferLeft = 0f;
            _coyoteLeft = 0f;
            _grounded = false;
            _jumping = false;
            _legYaw = 0f;
            _backward = false;
            if (_visual != null) _visual.localRotation = Quaternion.identity;
            _anim.Trigger("Land"); // se o Animator estava no ar, volta ao chão
        }

        /// <summary>O Gabo empurra o que tem física ao andar: corpos caídos, caixas, latas.</summary>
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * (pushStrength * Mathf.Max(1f, CurrentSpeed));
            rb.AddForceAtPosition(push * Time.deltaTime, hit.point, ForceMode.VelocityChange);
        }

        private void Update()
        {
            ResolveCamera();
            bool canMove = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !MovementLocked;
            Vector2 input = canMove ? GameInput.Move() : Vector2.zero;

            if (canMove && GameInput.JumpPressed()) RequestJump();

            if (_jumpBufferLeft > 0f) _jumpBufferLeft -= Time.deltaTime;
            _wasGrounded = _grounded;
            _grounded = _controller.isGrounded;
            if (_grounded) _coyoteLeft = coyoteTime;
            else _coyoteLeft = Mathf.Max(0f, _coyoteLeft - Time.deltaTime);

            if (canMove && JumpMath.CanJump(_grounded, _coyoteLeft, _jumpBufferLeft)) StartJump();

            Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : transform.forward;
            Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : transform.right;
            Vector3 direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            bool moving = direction.sqrMagnitude > 0.01f;

            Combatant target = _lockOn != null ? _lockOn.Current : null;
            bool cameraStyle = GameSettings.Facing == FacingStyle.Camera;

            // Para onde o corpo aponta: inimigo travado > mira > câmera (estilo câmera) > direção do passo.
            Vector3 faceDir = target != null ? Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up)
                : AimMode ? forward
                : cameraStyle ? (moving ? forward : Vector3.zero)
                : direction;
            if (faceDir.sqrMagnitude > 0.001f && !MovementLocked)
            {
                Quaternion goalRotation = Quaternion.LookRotation(faceDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goalRotation, turnSpeed * Time.deltaTime);
            }

            // Pernas: direção do passo no espaço do corpo. Corpo e passo alinhados = 0 (anda para frente).
            bool strafing = target != null || AimMode || cameraStyle;
            float legGoal = 0f;
            if (strafing && moving && _grounded && !MovementLocked && !AimMode)
            {
                Vector3 local = transform.InverseTransformDirection(direction);
                legGoal = LocomotionMath.LegYaw(local.x, local.z, _backward, out _backward);
            }
            else if (!moving) _backward = false;

            bool sprint = GameInput.Sprint(); // lido todo quadro: também mede o toque/segurar do Shift
            float speed = AimMode ? aimSpeed
                : target != null ? combatSpeed
                : (sprint && input.sqrMagnitude > 0.04f ? sprintSpeed : walkSpeed);
            if (_backward) speed = LocomotionMath.BackwardSpeed(speed, walkSpeed);

            Vector3 goal = direction * speed;
            float rate = goal.sqrMagnitude > 0.01f ? acceleration : deceleration;
            if (!_grounded) rate *= airControl;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, goal, rate * Time.deltaTime);
            CurrentSpeed = _planarVelocity.magnitude;
            _anim.Float("Speed", CurrentSpeed);

            _locoDir = Mathf.MoveTowards(_locoDir, _backward ? -1f : 1f, Time.deltaTime * 8f);
            _anim.Float("LocoDir", _locoDir);
            UpdateLegs(legGoal);

            UpdateVertical();
            _controller.Move((_planarVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime + _externalMotion);
            _externalMotion = Vector3.zero;

            _grounded = _controller.isGrounded;
            if (!_wasGrounded && _grounded) TouchGround();
            if (_grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
        }

        /// <summary>Gira só o modelo (filho) para a direção do passo; o corpo lógico continua encarando a câmera.</summary>
        private void UpdateLegs(float goalYaw)
        {
            // Morto, o ragdoll é dono dos ossos: girar o pai teleportaria os corpos rígidos.
            if (_visual == null || (_health != null && _health.IsDead)) return;
            // Golpe e esquiva saem na direção do corpo: o modelo volta ao centro na hora.
            if (MovementLocked) _legYaw = 0f;
            else _legYaw = Mathf.MoveTowardsAngle(_legYaw, goalYaw, legTurnSpeed * Time.deltaTime);
            _visual.localRotation = Quaternion.Euler(0f, _legYaw, 0f);
        }

        private void UpdateVertical()
        {
            if (_grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;

            if (_jumping && !GameInput.JumpHeld() && _verticalVelocity > 0f)
            {
                _verticalVelocity = JumpMath.CutJump(_verticalVelocity, jumpCut);
                _jumping = false;
            }
            if (_verticalVelocity <= 0f) _jumping = false;

            float fall = Time.time < _diveUntil ? 1f : fallMultiplier;
            _verticalVelocity = JumpMath.NextVertical(_verticalVelocity, gravity, fall, Time.deltaTime);
        }

        private void StartJump()
        {
            _verticalVelocity = JumpMath.JumpVelocity(jumpHeight, gravity);
            _jumpBufferLeft = 0f;
            _coyoteLeft = 0f;
            _grounded = false;
            _jumping = true;
            _anim.Trigger("Jump");
        }

        private void TouchGround()
        {
            bool hard = _verticalVelocity < -6f;
            _jumping = false;
            _legYaw = 0f;
            _backward = false;
            if (_visual != null) _visual.localRotation = Quaternion.identity;
            _anim.Trigger("Land");
            if (hard) CameraShake.Shake(0.035f, 0.14f);
            Landed?.Invoke(Mathf.Max(0f, -_verticalVelocity));
        }

        private void ResolveCamera()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }
    }
}
