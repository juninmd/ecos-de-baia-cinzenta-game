using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Movimento em terceira pessoa do Gabo, relativo à câmera.
    /// Com alvo travado, anda de lado olhando para o inimigo.
    /// Outros sistemas (luta, esquiva) podem travar o movimento ou empurrar o personagem.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float sprintSpeed = 5f;
        [SerializeField] private float combatSpeed = 2.2f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float pushStrength = 6f;
        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private LockOnTargeting _lockOn;
        private AnimatorBridge _anim;
        private float _verticalVelocity;
        private Vector3 _externalMotion;

        public float CurrentSpeed { get; private set; }

        /// <summary>Quando verdadeiro, o input de andar é ignorado (golpe em andamento, esquiva).</summary>
        public bool MovementLocked { get; set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _lockOn = GetComponent<LockOnTargeting>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        /// <summary>Deslocamento extra aplicado neste quadro (esquiva, avanço de golpe, empurrão).</summary>
        public void AddMotion(Vector3 worldDelta) => _externalMotion += worldDelta;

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
            bool canMove = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !MovementLocked;
            Vector2 input = canMove ? GameInput.Move() : Vector2.zero;

            Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
            Vector3 direction = forward * input.y + right * input.x;

            Combatant target = _lockOn != null ? _lockOn.Current : null;
            float speed = target != null ? combatSpeed : (GameInput.Sprint() ? sprintSpeed : walkSpeed);
            CurrentSpeed = direction.magnitude * speed;
            _anim.Float("Speed", CurrentSpeed);

            Vector3 faceDir = target != null
                ? Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up)
                : direction;
            if (faceDir.sqrMagnitude > 0.001f && !MovementLocked)
            {
                Quaternion goal = Quaternion.LookRotation(faceDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);
            }

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = direction * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime + _externalMotion);
            _externalMotion = Vector3.zero;
        }
    }
}
