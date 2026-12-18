using System;
using Ecos.CameraRig;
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
    /// Peso de jogo de verdade (ver <see cref="MovementMath"/> e THIRD_PARTY_NOTICES.md): gruda no chão em
    /// escada/descida, escorrega em rampa íngreme, rampa muda a velocidade, inércia ao correr (vira mais
    /// devagar e freia na meia-volta), inclina na curva, não "corre parado" contra a parede, agacha (Ctrl/L3),
    /// desliza de joelhos (agachar correndo), passa por cima de obstáculo baixo e escala beirada (pulo perto
    /// dela ou agarrando no ar), e queda alta cobra dano e tempo de recomposição.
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

        [Header("Mergulho (shootdodge)")]
        [Tooltip("Quanto o corpo anda no ar, em metros.")]
        [SerializeField] private float diveDistance = 4.4f;
        [Tooltip("Altura do ápice do mergulho, em metros.")]
        [SerializeField] private float diveApex = 0.85f;
        [Tooltip("Arrasto do ar: maior = freia mais rápido.")]
        [SerializeField] private float diveDrag = 1.2f;
        [Tooltip("Tempo deitado antes de levantar sozinho.")]
        [SerializeField] private float proneSeconds = DiveMath.ProneSeconds;

        [Header("Chão e rampas")]
        [Tooltip("Até quantos metros abaixo dos pés ele gruda no chão ao descer escada/rampa.")]
        [SerializeField] private float snapDistance = 0.45f;
        [Tooltip("Acima desta velocidade (m/s) ele não gruda: sai voando da rampa.")]
        [SerializeField] private float maxSnapSpeed = 7f;

        [Header("Peso e inércia")]
        [Tooltip("Aceleração rumo à corrida (menor que a do andar: dá peso ao arranque).")]
        [SerializeField] private float sprintAcceleration = 13f;
        [Tooltip("Freada da meia-volta em velocidade (m/s²).")]
        [SerializeField] private float pivotBrake = 18f;
        [Tooltip("Fração do giro que sobra correndo a toda (1 = gira igual parado).")]
        [SerializeField, Range(0.2f, 1f)] private float sprintTurnFactor = 0.6f;
        [Tooltip("Inclinação máxima do corpo na curva, em graus.")]
        [SerializeField] private float maxLean = 8f;

        [Header("Agachar e deslizar")]
        [SerializeField] private float crouchHeight = 1.25f;
        [SerializeField] private float crouchSpeed = 1.4f;
        [Tooltip("Velocidade mínima para o agachar virar deslize.")]
        [SerializeField] private float slideMinSpeed = 3.8f;
        [SerializeField] private float slideBoost = 1.15f;
        [Tooltip("Atrito do deslize (m/s perdidos por segundo).")]
        [SerializeField] private float slideFriction = 4.5f;
        [SerializeField] private float slideMaxSeconds = 1.1f;

        [Header("Obstáculos (vault e escalada)")]
        [Tooltip("Distância à frente em que um obstáculo conta.")]
        [SerializeField] private float ledgeProbe = 0.75f;
        [Tooltip("Até esta altura (m) um obstáculo fino é pulado por cima.")]
        [SerializeField] private float vaultMaxHeight = 1.1f;
        [Tooltip("Até esta altura (m) ele sobe em cima com as mãos.")]
        [SerializeField] private float mantleMaxHeight = 1.9f;
        [Tooltip("Obstáculo com até esta espessura (m) é fino o bastante para passar por cima.")]
        [SerializeField] private float thinDepth = 0.7f;
        [SerializeField] private float vaultSeconds = 0.55f;
        [SerializeField] private float mantleSeconds = 0.95f;

        [Header("Queda")]
        [Tooltip("Impacto (m/s) acima do qual o pouso é pesado: anda devagar um instante.")]
        [SerializeField] private float hardLandSpeed = 10f;
        [Tooltip("Impacto (m/s) a partir do qual a queda machuca (~3 m).")]
        [SerializeField] private float safeFallSpeed = 15f;
        [Tooltip("Impacto (m/s) do dano máximo (~12 m).")]
        [SerializeField] private float lethalFallSpeed = 30f;
        [SerializeField] private float maxFallDamage = 120f;

        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private LockOnTargeting _lockOn;
        private AnimatorBridge _anim;
        private PlayerCover _cover;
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
        private Vector3 _diveDirection;
        private float _diveSpeed, _diveStart, _proneUntil;
        private bool _leftGround;

        // Peso, chão e rampas
        private Vector3 _groundNormal = Vector3.up, _groundNormalNext = Vector3.up;
        private bool _groundHitThisMove;
        private Vector3 _steepVelocity;
        private bool _onSteep;
        private float _recoverUntil;
        private float _lean, _prevModelYaw;
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private readonly Collider[] _overlaps = new Collider[12];

        // Agachar e deslizar
        private float _standHeight, _standCenterY;
        private bool _crouched;
        private Vector3 _slideDir;
        private float _slideStartSpeed, _slideStart;

        // Vault / escalada
        private LedgeKind _traverseKind;
        private Vector3 _traverseFrom, _traverseTo, _traverseDir;
        private float _traverseTopY, _traverseT, _traverseSeconds, _traverseExitSpeed;

        private Ecos.Gameplay.PlayerStamina _stamina;

        public float CurrentSpeed { get; private set; }
        /// <summary>Correndo de verdade neste quadro (não só segurando Shift): o fôlego lê isto.</summary>
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => _grounded;
        public bool IsAirborne => !_grounded;
        public bool IsJumping => _jumping;
        public float VerticalVelocity => _verticalVelocity;

        /// <summary>No ar num shootdodge: sem controle de direção, com mira livre.</summary>
        public bool Diving { get; private set; }

        /// <summary>Deitado depois do mergulho: ainda mira e atira, não anda nem golpeia.</summary>
        public bool Prone { get; private set; }

        public Vector3 DiveDirection => _diveDirection;

        /// <summary>Tempo no ar do último mergulho, em segundos de jogo (a invencibilidade usa isto).</summary>
        public float LastDiveAirTime { get; private set; }

        /// <summary>Quando verdadeiro, o input de andar é ignorado (golpe em andamento, esquiva).</summary>
        public bool MovementLocked { get; set; }

        /// <summary>A mira deixa o Gabo virado para onde a câmera aponta, andando de lado.</summary>
        public bool AimMode { get; set; }

        /// <summary>
        /// No chão (Último Recurso): não anda, não gira e não golpeia, mas continua mirando e atirando.
        /// Separado de <see cref="MovementLocked"/> para o combate corpo a corpo não sobrescrever.
        /// </summary>
        public bool Downed { get; set; }

        /// <summary>
        /// Na cobertura: o passo normal para, o corpo não gira (quem posiciona é o <see cref="Ecos.Player.PlayerCover"/>)
        /// e o deslize lateral entra por <see cref="AddMotion"/>.
        /// </summary>
        public bool CoverMode { get; set; }

        /// <summary>Agachado (Ctrl / L3): mais baixo, mais lento, cabe em vão menor.</summary>
        public bool Crouched => _crouched;

        /// <summary>Deslizando de joelhos depois de agachar correndo.</summary>
        public bool Sliding { get; private set; }

        /// <summary>Passando por cima de obstáculo ou escalando: o corpo segue a trajetória, sem controle.</summary>
        public bool Traversing { get; private set; }

        /// <summary>Avisa quando o personagem toca o chão (som de impacto, poeira).</summary>
        public event Action<float> Landed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _lockOn = GetComponent<LockOnTargeting>();
            _cover = GetComponent<PlayerCover>();
            _stamina = GetComponent<Ecos.Gameplay.PlayerStamina>();
            var animator = GetComponentInChildren<Animator>();
            _anim = new AnimatorBridge(animator);
            _visual = animator != null && animator.transform != transform ? animator.transform : null;
            _health = GetComponent<Health>();
            _standHeight = _controller.height;
            _standCenterY = _controller.center.y;
            ResolveCamera();
        }

        /// <summary>Deslocamento extra aplicado neste quadro (esquiva, avanço de golpe, empurrão).</summary>
        public void AddMotion(Vector3 worldDelta) => _externalMotion += worldDelta;

        /// <summary>
        /// Começa o shootdodge: um mergulho na direção dada, com ápice e distância fixos, e uma
        /// janela deitado no fim. Quem chama cuida da invencibilidade e da câmera lenta.
        /// </summary>
        public void StartDive(Vector3 worldDirection)
        {
            Vector3 dir = Vector3.ProjectOnPlane(worldDirection, Vector3.up);
            if (dir.sqrMagnitude < 0.0001f) dir = -transform.forward;
            _diveDirection = dir.normalized;

            float gravityAbs = Mathf.Abs(gravity);
            float up = DiveMath.UpwardSpeed(diveApex, gravityAbs);
            float air = DiveMath.AirTime(up, gravityAbs);
            _diveSpeed = DiveMath.InitialSpeedFor(diveDistance, air, diveDrag);
            _diveStart = Time.time;
            LastDiveAirTime = air;

            Diving = true;
            Prone = false;
            _leftGround = false;
            _diveUntil = Time.time + air;
            _verticalVelocity = Mathf.Max(_verticalVelocity, up);
            _grounded = false;
            _jumping = true; // o corte do pulo não vale para o mergulho
            _anim.Trigger("Dodge");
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
            Traversing = false;
            _verticalVelocity = 0f;
            _planarVelocity = Vector3.zero;
            _jumpBufferLeft = 0f;
            _coyoteLeft = 0f;
            _grounded = false;
            _jumping = false;
            _legYaw = 0f;
            _backward = false;
            if (_visual != null) _visual.localRotation = Quaternion.identity;
            // A câmera guarda o yaw dela: sem reancorar, o respawn volta olhando para onde ele morreu.
            var rig = GetComponent<CameraTargetRig>();
            if (rig != null) rig.SnapYaw(rotation.eulerAngles.y);
            Diving = false;
            Prone = false;
            _leftGround = false;
            _proneUntil = 0f;
            CancelTraverse();
            if (Sliding) EndSlide();
            SetCrouched(false, force: true);
            _steepVelocity = Vector3.zero;
            _recoverUntil = 0f;
            _lean = 0f;
            _anim.Trigger("Land"); // se o Animator estava no ar, volta ao chão
        }

        /// <summary>O Gabo empurra o que tem física ao andar: corpos caídos, caixas, latas.</summary>
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Chão: contato abaixo da cintura com normal para cima (guarda a mais plana do quadro).
            if (hit.normal.y > 0.05f && hit.point.y < transform.position.y + _controller.center.y)
            {
                if (!_groundHitThisMove || hit.normal.y > _groundNormalNext.y) _groundNormalNext = hit.normal;
                _groundHitThisMove = true;
            }

            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * (pushStrength * Mathf.Max(1f, CurrentSpeed));
            rb.AddForceAtPosition(push * Time.deltaTime, hit.point, ForceMode.VelocityChange);
        }

        private void Update()
        {
            ResolveCamera();
            IsSprinting = false;
            if (Traversing)
            {
                UpdateTraverse();
                return;
            }

            bool canMove = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove)
                           && !MovementLocked && !Downed && !Prone && !Diving && !CoverMode;
            Vector2 input = canMove ? GameInput.Move() : Vector2.zero;

            Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : transform.forward;
            Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : transform.right;
            Vector3 direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            bool moving = direction.sqrMagnitude > 0.01f;

            Combatant target = _lockOn != null ? _lockOn.Current : null;
            bool cameraStyle = GameSettings.Facing == FacingStyle.Camera;
            bool canTurn = !MovementLocked && !Prone && !Diving && !CoverMode;
            bool sprint = GameInput.Sprint(); // lido todo quadro: também mede o toque/segurar do Shift
            if (sprint && _stamina != null && !_stamina.CanSprint) sprint = false; // sem fôlego
            bool recovering = Time.time < _recoverUntil;

            // Agachar (Ctrl / L3): correndo vira deslize; parado ou andando alterna agachado/em pé.
            if (canMove && GameInput.CrouchPressed())
            {
                if (Sliding) EndSlide();
                else if (!_crouched && sprint && !AimMode && target == null
                         && MovementMath.CanStartSlide(_grounded, _planarVelocity.magnitude, slideMinSpeed)) StartSlide();
                else SetCrouched(!_crouched);
            }
            // Correr agachado levanta (se couber).
            if (canMove && _crouched && !Sliding && sprint && moving && !recovering) SetCrouched(false);

            // Pulo: perto de obstáculo vira vault/escalada; agachado, levanta; perto de cobertura, o A encosta.
            bool jump = canMove && GameInput.JumpPressed() && (_cover == null || !_cover.CoverNearby);
            if (jump)
            {
                Vector3 probeDir = moving ? direction.normalized : ModelForward();
                if (_grounded && !Sliding && TryStartTraverse(probeDir, false)) return;
                if (_crouched && !Sliding) SetCrouched(false);
                else
                {
                    if (Sliding) EndSlide();
                    if (!_crouched) RequestJump();
                }
            }

            // No ar, indo para a frente contra uma beirada: agarra e sobe (ledge grab).
            if (canMove && !_grounded && moving && !Diving && _verticalVelocity < 2.5f
                && Vector3.Dot(direction.normalized, ModelForward()) > 0.5f
                && TryStartTraverse(direction.normalized, true)) return;

            if (_jumpBufferLeft > 0f) _jumpBufferLeft -= Time.deltaTime;
            _wasGrounded = _grounded;
            _grounded = _controller.isGrounded;
            if (_grounded) _coyoteLeft = coyoteTime;
            else _coyoteLeft = Mathf.Max(0f, _coyoteLeft - Time.deltaTime);

            // Rampa íngreme não serve de apoio para pular (senão se escala parede pulando).
            if (canMove && !_onSteep && !_crouched && JumpMath.CanJump(_grounded, _coyoteLeft, _jumpBufferLeft)) StartJump();

            // Para onde o corpo aponta: inimigo travado > mira > câmera (estilo câmera) > direção do passo.
            Vector3 faceDir = target != null ? Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up)
                : AimMode ? forward
                : cameraStyle ? (moving ? forward : Vector3.zero)
                : direction;
            if (faceDir.sqrMagnitude > 0.001f && canTurn)
            {
                // Correndo, o corpo pesa: vira mais devagar.
                float bodyTurn = cameraStyle || AimMode || target != null ? turnSpeed
                    : MovementMath.TurnRate(turnSpeed, CurrentSpeed, walkSpeed, sprintSpeed, sprintTurnFactor);
                Quaternion goalRotation = Quaternion.LookRotation(faceDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goalRotation, bodyTurn * Time.deltaTime);
            }

            // Pernas: direção do passo no espaço do corpo. Corpo e passo alinhados = 0 (anda para frente).
            bool strafing = target != null || AimMode || cameraStyle;
            float legGoal = 0f;
            if (Sliding)
            {
                // Deslizando, o modelo encara a direção do deslize, seja qual for a câmera.
                Vector3 local = transform.InverseTransformDirection(_slideDir);
                legGoal = LocomotionMath.LegYaw(local.x, local.z, false, false, out _backward);
            }
            else if (strafing && moving && _grounded && canTurn && !AimMode)
            {
                Vector3 local = transform.InverseTransformDirection(direction);
                // Só recua de costas encarando um inimigo travado; fora disso, o modelo vira para onde anda.
                legGoal = LocomotionMath.LegYaw(local.x, local.z, _backward, target != null, out _backward);
            }
            else if (!moving)
            {
                _backward = false;
                // Parado no estilo câmera, o modelo continua virado para onde andou (sem meia-volta ao soltar).
                if (cameraStyle && target == null && !AimMode && canTurn) legGoal = _legYaw;
            }

            bool sprinting = sprint && input.sqrMagnitude > 0.04f && !_crouched && !recovering;
            float speed = AimMode ? aimSpeed
                : target != null ? combatSpeed
                : _crouched ? crouchSpeed
                : (sprinting ? sprintSpeed : walkSpeed);
            if (_crouched && AimMode) speed = Mathf.Min(aimSpeed, crouchSpeed);
            if (_backward) speed = LocomotionMath.BackwardSpeed(speed, walkSpeed);
            if (recovering) speed *= 0.4f; // pouso pesado: se recompondo
            if (_grounded && moving) speed *= MovementMath.SlopeSpeedFactor(Uphill(direction.normalized));

            if (Diving)
            {
                // O corpo segue o impulso do mergulho; o jogador só escolhe para onde olhar.
                float elapsed = Time.time - _diveStart;
                _planarVelocity = _diveDirection * DiveMath.DragSpeed(_diveSpeed, diveDrag, elapsed);
                CurrentSpeed = _planarVelocity.magnitude;
            }
            else if (Prone)
            {
                _planarVelocity = Vector3.zero;
                CurrentSpeed = 0f;
            }
            else if (Sliding)
            {
                float elapsed = Time.time - _slideStart;
                float slideSpeed = MovementMath.SlideSpeed(_slideStartSpeed, slideFriction, elapsed);
                // Dá para corrigir a linha um pouco, como no joelho de verdade.
                if (moving) _slideDir = Vector3.RotateTowards(_slideDir, direction.normalized, 50f * Mathf.Deg2Rad * Time.deltaTime, 0f);
                _planarVelocity = _slideDir * slideSpeed;
                CurrentSpeed = slideSpeed;
                if (slideSpeed <= crouchSpeed || elapsed >= slideMaxSeconds || !_grounded) EndSlide();
            }
            else
            {
                Vector3 goal = direction * speed;
                float rate = goal.sqrMagnitude > 0.01f
                    ? (goal.magnitude > walkSpeed + 0.1f ? sprintAcceleration : acceleration)
                    : deceleration;
                // Meia-volta correndo: freia primeiro (derrapada), depois inverte.
                if (_grounded && MovementMath.IsPivot(_planarVelocity.x, _planarVelocity.z, goal.x, goal.z, walkSpeed + 0.5f))
                    rate = pivotBrake;
                if (!_grounded) rate *= airControl;
                _planarVelocity = Vector3.MoveTowards(_planarVelocity, goal, rate * Time.deltaTime);
                CurrentSpeed = _planarVelocity.magnitude;
            }

            _locoDir = Mathf.MoveTowards(_locoDir, _backward ? -1f : 1f, Time.deltaTime * 8f);
            _anim.Float("LocoDir", _locoDir);
            UpdateLegs(legGoal);

            UpdateSteep();
            UpdateVertical();

            Vector3 before = transform.position;
            Vector3 external = _externalMotion;
            _groundHitThisMove = false;
            _groundNormalNext = Vector3.up;
            _controller.Move((_planarVelocity + _steepVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime + _externalMotion);
            _externalMotion = Vector3.zero;

            _grounded = _controller.isGrounded;
            // Desceu um degrau ou a crista de uma rampa: gruda no chão em vez de sair voando.
            if (!Diving && !_jumping && MovementMath.ShouldSnapToGround(_wasGrounded, _grounded, _verticalVelocity,
                    _planarVelocity.magnitude, maxSnapSpeed))
                SnapToGround();
            _groundNormal = _groundHitThisMove ? _groundNormalNext : Vector3.up;

            // Bateu na parede: o momento é o que de fato andou (sem "correr parado" contra o muro).
            if (!Diving && (_controller.collisionFlags & CollisionFlags.Sides) != 0 && Time.deltaTime > 1e-5f)
            {
                Vector3 moved = Vector3.ProjectOnPlane(transform.position - before - external, Vector3.up) / Time.deltaTime;
                _planarVelocity = Vector3.ClampMagnitude(moved, _planarVelocity.magnitude);
                if (!Sliding) CurrentSpeed = _planarVelocity.magnitude;
            }
            _anim.Float("Speed", CurrentSpeed);
            IsSprinting = sprinting && CurrentSpeed > walkSpeed;

            if (!_wasGrounded && _grounded) TouchGround();
            if (_grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;

            if (Diving && !_grounded) _leftGround = true;
            // Teto baixo: o mergulho não sai do chão e o pouso nunca chega — sem isto o corpo travava deitado.
            if (Diving && _grounded && Time.time >= _diveUntil) EnterProne();
            if (Prone && Time.time >= _proneUntil) StandUp();
        }

        // ------------------------------------------------------------ Chão e rampas

        /// <summary>Para onde o modelo (com o giro das pernas) está virado.</summary>
        private Vector3 ModelForward() => _visual != null ? Vector3.ProjectOnPlane(_visual.forward, Vector3.up).normalized : transform.forward;

        private Vector3 FeetPosition() =>
            transform.position + Vector3.up * (_controller.center.y - _controller.height * 0.5f);

        /// <summary>Posição do corpo que deixa os pés (base da cápsula em pé) no ponto dado.</summary>
        private Vector3 BodyForFeet(Vector3 feet) => feet - Vector3.up * (_standCenterY - _standHeight * 0.5f);

        /// <summary>-1..1: quanto o passo sobe a rampa em que ele pisa (seno da inclinação × alinhamento).</summary>
        private float Uphill(Vector3 moveDir)
        {
            if (_groundNormal.y > 0.999f) return 0f;
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, _groundNormal).normalized;
            float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - _groundNormal.y * _groundNormal.y));
            return -Vector3.Dot(moveDir, down) * sin;
        }

        /// <summary>Rampa mais íngreme que o slopeLimit: escorrega ladeira abaixo (g·senθ), sem apoio.</summary>
        private void UpdateSteep()
        {
            _onSteep = _grounded && MovementMath.IsSteep(_groundNormal.y, _controller.slopeLimit);
            // Na quina de caixa/degrau a base redonda da cápsula dá normal torta: confirma com um raio no meio dos pés.
            if (_onSteep && Cast(FeetPosition() + Vector3.up * 0.1f, Vector3.down, 0.3f, out RaycastHit below)
                && !MovementMath.IsSteep(below.normal.y, _controller.slopeLimit))
                _onSteep = false;
            if (_onSteep)
            {
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, _groundNormal).normalized;
                float accel = MovementMath.SteepSlideAcceleration(_groundNormal.y, Mathf.Abs(gravity));
                _steepVelocity = Vector3.ClampMagnitude(_steepVelocity + down * (accel * Time.deltaTime), 12f);
            }
            else
            {
                _steepVelocity = Vector3.MoveTowards(_steepVelocity, Vector3.zero, 30f * Time.deltaTime);
            }
        }

        /// <summary>Puxa a cápsula até o chão logo abaixo (Catlike Coding SnapToGround / OpenKCC SnapPlayerDown).</summary>
        private void SnapToGround()
        {
            Vector3 origin = FeetPosition() + Vector3.up * 0.1f;
            if (!Cast(origin, Vector3.down, 0.1f + snapDistance, out RaycastHit hit)) return;
            if (MovementMath.IsSteep(hit.normal.y, _controller.slopeLimit)) return;
            _controller.Move(Vector3.down * (hit.distance - 0.1f + _controller.skinWidth + 0.01f));
            _grounded = _controller.isGrounded;
            if (_grounded && !_groundHitThisMove) { _groundNormalNext = hit.normal; _groundHitThisMove = true; }
        }

        // ------------------------------------------------------------ Agachar e deslizar

        /// <summary>Muda a altura da cápsula mantendo os pés no lugar. Levantar só se houver espaço em cima.</summary>
        private bool SetCrouched(bool crouch, bool force = false)
        {
            if (_crouched == crouch && !force) return true;
            if (!crouch && !force && !HasHeadroom()) return false;
            _crouched = crouch;
            float h = crouch ? crouchHeight : _standHeight;
            _controller.height = h;
            Vector3 c = _controller.center;
            _controller.center = new Vector3(c.x, MovementMath.CapsuleCenterY(_standCenterY, _standHeight, h), c.z);
            _anim.Bool("Crouch", crouch);
            return true;
        }

        private bool HasHeadroom()
        {
            float r = _controller.radius * 0.95f;
            Vector3 feet = FeetPosition();
            return !Blocked(feet + Vector3.up * (r + 0.05f), feet + Vector3.up * (_standHeight - r), r);
        }

        private void StartSlide()
        {
            Sliding = true;
            _slideDir = _planarVelocity.sqrMagnitude > 0.01f ? _planarVelocity.normalized : ModelForward();
            _slideStartSpeed = Mathf.Max(_planarVelocity.magnitude, slideMinSpeed) * slideBoost;
            _slideStart = Time.time;
            SetCrouched(true);
            _anim.Trigger("Slide");
            _anim.Bool("Sliding", true);
        }

        /// <summary>Fim do deslize: levanta se couber; embaixo de algo, continua agachado.</summary>
        private void EndSlide()
        {
            Sliding = false;
            _anim.Bool("Sliding", false);
            SetCrouched(false);
        }

        // ------------------------------------------------------------ Vault e escalada (Dynamic Parkour System)

        /// <summary>
        /// Procura obstáculo à frente: raio na altura do joelho/peito acha a face, raio de cima para baixo
        /// acha o topo, outro além dele mede a espessura. Baixo e fino: vault; alto ou largo: escala.
        /// Adaptado do VaultObstacle/VaultClimbLedge do Dynamic Parkour System (MIT), sem tags nem
        /// colliders alinhados: qualquer superfície com face quase vertical e topo pisável serve.
        /// </summary>
        private bool TryStartTraverse(Vector3 dir, bool airborne)
        {
            if (dir.sqrMagnitude < 0.01f) return false;
            dir = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;
            Vector3 feet = FeetPosition();
            float reach = _controller.radius + ledgeProbe;

            // 1) Face do obstáculo: varre alturas do degrau até o alcance das mãos.
            RaycastHit wall = default;
            bool found = false;
            float startH = airborne ? 0.3f : _controller.stepOffset + 0.05f;
            for (float h = startH; h <= mantleMaxHeight - 0.05f && !found; h += 0.2f)
            {
                if (!Cast(feet + Vector3.up * h, dir, reach, out wall)) continue;
                found = Mathf.Abs(wall.normal.y) < 0.35f && Vector3.Dot(wall.normal, -dir) > 0.5f;
            }
            if (!found) return false;
            Vector3 inward = Vector3.ProjectOnPlane(-wall.normal, Vector3.up).normalized;

            // 2) Topo: de cima para baixo, logo depois da face.
            float scanTop = mantleMaxHeight + 0.4f;
            Vector3 topOrigin = new Vector3(wall.point.x, feet.y + scanTop, wall.point.z) + inward * 0.2f;
            if (!Cast(topOrigin, Vector3.down, scanTop + 0.1f, out RaycastHit top) || top.normal.y < 0.7f) return false;
            // Algo entre o corpo e o topo (teto baixo, viga) impede.
            if (Cast(feet + Vector3.up * (_standHeight - 0.1f), Vector3.up, top.point.y - feet.y + 0.2f, out _)) return false;
            float height = top.point.y - feet.y;

            // 3) Espessura: chão bem mais baixo logo depois = obstáculo fino (muro baixo, grade, caixa estreita).
            float depth = 99f;
            Vector3 landing = Vector3.zero;
            Vector3 farOrigin = new Vector3(wall.point.x, top.point.y + 0.3f, wall.point.z) + inward * (thinDepth + 0.3f);
            if (Cast(farOrigin, Vector3.down, height + 2.5f, out RaycastHit far) && far.point.y < top.point.y - 0.4f
                && far.normal.y > 0.7f)
            {
                depth = thinDepth;
                landing = far.point;
            }

            LedgeKind kind = airborne
                ? (height > 0.2f && height <= 1.5f ? LedgeKind.Mantle : LedgeKind.None)
                : MovementMath.ClassifyLedge(height, depth, _controller.stepOffset, vaultMaxHeight, mantleMaxHeight, thinDepth);
            if (kind == LedgeKind.None) return false;

            Vector3 to = kind == LedgeKind.Vault ? landing + inward * 0.25f : top.point + inward * (_controller.radius + 0.15f);
            if (kind == LedgeKind.Mantle && !Cast(new Vector3(to.x, top.point.y + 0.3f, to.z), Vector3.down, 0.6f, out RaycastHit stand))
                return false;
            float r = _controller.radius * 0.95f;
            if (Blocked(to + Vector3.up * (r + 0.08f), to + Vector3.up * (_standHeight - r), r)) return false;

            BeginTraverse(kind, feet, to, inward, top.point.y);
            return true;
        }

        private void BeginTraverse(LedgeKind kind, Vector3 fromFeet, Vector3 toFeet, Vector3 dir, float topY)
        {
            if (Sliding) EndSlide();
            SetCrouched(false, force: true);
            Traversing = true;
            _traverseKind = kind;
            _traverseFrom = fromFeet;
            _traverseTo = toFeet;
            _traverseDir = dir;
            _traverseTopY = topY;
            _traverseT = 0f;
            _traverseSeconds = kind == LedgeKind.Vault ? vaultSeconds : mantleSeconds * Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(0.4f, mantleMaxHeight, topY - fromFeet.y));
            _traverseExitSpeed = kind == LedgeKind.Vault ? Mathf.Max(walkSpeed, _planarVelocity.magnitude * 0.85f) : 0f;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _steepVelocity = Vector3.zero;
            _jumpBufferLeft = 0f;
            _jumping = false;
            _grounded = false;
            CurrentSpeed = 0f;
            _controller.enabled = false; // como no DPS: o corpo segue a curva, sem colidir no caminho
            _anim.Trigger(kind == LedgeKind.Vault ? "Vault" : "Mantle");
            _anim.Float("Speed", 0f);
        }

        private void UpdateTraverse()
        {
            _externalMotion = Vector3.zero;
            _traverseT += Time.deltaTime / Mathf.Max(0.05f, _traverseSeconds);
            float t = Mathf.Clamp01(_traverseT);
            Vector3 feet;
            if (_traverseKind == LedgeKind.Vault)
            {
                feet = Vector3.Lerp(_traverseFrom, _traverseTo, MovementMath.SmoothStep(t));
                float lineMid = Mathf.Lerp(_traverseFrom.y, _traverseTo.y, 0.5f);
                feet.y = Mathf.Lerp(_traverseFrom.y, _traverseTo.y, t)
                         + MovementMath.Arc(t) * Mathf.Max(0f, _traverseTopY + 0.15f - lineMid);
            }
            else
            {
                MovementMath.MantleProgress(t, 0.55f, out float up, out float fwd);
                Vector3 flat = Vector3.Lerp(_traverseFrom, _traverseTo, fwd);
                feet = new Vector3(flat.x, Mathf.Lerp(_traverseFrom.y, _traverseTo.y, up), flat.z);
            }
            transform.position = BodyForFeet(feet);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_traverseDir), 720f * Time.deltaTime);
            UpdateLegs(0f);
            if (t >= 1f) FinishTraverse();
        }

        private void FinishTraverse()
        {
            CancelTraverse();
            _planarVelocity = _traverseDir * _traverseExitSpeed;
            _verticalVelocity = -2f;
            _grounded = _controller.isGrounded;
        }

        private void CancelTraverse()
        {
            if (!Traversing) return;
            Traversing = false;
            _controller.enabled = true;
        }

        // ------------------------------------------------------------ Física: raios que ignoram o próprio corpo

        /// <summary>Raio mais próximo que não seja o próprio Gabo (ossos do ragdoll), gatilho, corpo solto ou outro personagem.</summary>
        private bool Cast(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(origin, dir, _hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = _hits[i].collider;
                if (c == null || Ignorable(c) || _hits[i].distance >= nearest) continue;
                nearest = _hits[i].distance;
                best = _hits[i];
            }
            return nearest < float.MaxValue;
        }

        private bool Blocked(Vector3 p0, Vector3 p1, float radius)
        {
            int n = Physics.OverlapCapsuleNonAlloc(p0, p1, radius, _overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_overlaps[i] != null && !Ignorable(_overlaps[i])) return true;
            return false;
        }

        private bool Ignorable(Collider c)
        {
            if (c.transform.IsChildOf(transform)) return true;
            if (c is CharacterController) return true; // inimigos não são degrau
            var rb = c.attachedRigidbody;
            return rb != null && !rb.isKinematic; // caixa solta, corpo caído
        }

        /// <summary>Fim do mergulho: o corpo fica deitado um instante antes de levantar.</summary>
        private void EnterProne()
        {
            Diving = false;
            _leftGround = false;
            if (proneSeconds <= 0f) return;
            Prone = true;
            _proneUntil = Time.time + proneSeconds;
        }

        private void StandUp()
        {
            Prone = false;
            _proneUntil = 0f;
        }

        /// <summary>Gira só o modelo (filho) para a direção do passo; o corpo lógico continua encarando a câmera.</summary>
        private void UpdateLegs(float goalYaw)
        {
            // Morto, o ragdoll é dono dos ossos: girar o pai teleportaria os corpos rígidos.
            if (_visual == null || (_health != null && _health.IsDead)) return;
            // Golpe e esquiva saem na direção do corpo: o modelo volta ao centro na hora.
            if (MovementLocked) _legYaw = 0f;
            else
            {
                // Correndo, o corpo pesa: o modelo também gira mais devagar.
                float rate = MovementMath.TurnRate(legTurnSpeed, CurrentSpeed, walkSpeed, sprintSpeed, sprintTurnFactor);
                _legYaw = Mathf.MoveTowardsAngle(_legYaw, goalYaw, rate * Time.deltaTime);
            }

            // Inclina para dentro da curva conforme a velocidade e o quanto o modelo girou neste quadro.
            float modelYaw = transform.eulerAngles.y + _legYaw;
            float leanGoal = 0f;
            if (_grounded && !MovementLocked && !Traversing && Time.deltaTime > 1e-5f)
            {
                float yawRate = Mathf.DeltaAngle(_prevModelYaw, modelYaw) / Time.deltaTime;
                leanGoal = MovementMath.LeanAngle(yawRate, CurrentSpeed, maxLean);
            }
            _prevModelYaw = modelYaw;
            _lean = Mathf.MoveTowards(_lean, leanGoal, 45f * Time.deltaTime);
            _visual.localRotation = Quaternion.Euler(0f, _legYaw, _lean);
        }

        private void UpdateVertical()
        {
            if (_grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;

            if (!Diving && _jumping && !GameInput.JumpHeld() && _verticalVelocity > 0f)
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
            float impact = Mathf.Max(0f, -_verticalVelocity);
            if (!Diving && (_health == null || !_health.IsDead))
            {
                // Queda alta: tempo se recompondo e, acima de ~3 m, dano (o Último Recurso ainda pode salvar).
                float recover = MovementMath.LandingRecovery(impact, hardLandSpeed, safeFallSpeed);
                if (recover > 0f) _recoverUntil = Time.time + recover;
                float damage = MovementMath.FallDamage(impact, safeFallSpeed, lethalFallSpeed, maxFallDamage);
                if (damage > 0f && _health != null)
                    _health.TakeDamage(new DamageInfo(damage, AttackKind.Unblockable, gameObject, Vector3.down)
                        { Point = transform.position });
                if (recover > 0.3f) CameraShake.Shake(0.06f, 0.22f);
            }
            _jumping = false;
            // Morto no ar, os ossos são do ragdoll: girar o pai teleportaria os corpos rígidos no pouso.
            if (_health == null || !_health.IsDead)
            {
                _legYaw = 0f;
                _backward = false;
                if (_visual != null) _visual.localRotation = Quaternion.identity;
            }
            _anim.Trigger("Land");
            if (hard) CameraShake.Shake(0.035f, 0.14f);
            Landed?.Invoke(Mathf.Max(0f, -_verticalVelocity));
            if (Diving && _leftGround) EnterProne();
        }

        private void ResolveCamera()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }
    }
}
