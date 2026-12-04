using Ecos.CameraRig;
using Ecos.Combat;
using Ecos.Core;
using UnityEngine;
namespace Ecos.Player
{
    /// <summary>
    /// Cobertura contextual do Gabo: X encosta no obstáculo à frente (parede, contêiner, barreira),
    /// A/D desliza pela lateral, clique atira às cegas por cima e X de novo (ou puxar para trás) sai.
    /// O corpo fica de costas para a cobertura e a câmera continua livre; o tiro sai torto de propósito
    /// (<see cref="CoverMath.BlindFireSpread"/>), então cobertura não vira sniper de graça.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class PlayerCover : MonoBehaviour
    {
        [SerializeField] private float searchDistance = 1.25f;
        [Tooltip("Folga entre o corpo e a parede (a câmera não encosta na geometria).")]
        [SerializeField] private float snapOffset = 0.45f;
        [SerializeField] private float slideSpeed = 2.2f;
        [Tooltip("Quanto dá para deslizar para cada lado antes de bater no canto.")]
        [SerializeField] private float maxSlide = 1.8f;
        [SerializeField] private LayerMask mask = ~0;

        private PlayerController _mover;
        private Health _health;
        private Arsenal _weapons;
        private CameraTargetRig _cameraRig;
        private CharacterController _controller;
        private Vector3 _normal;
        private Vector3 _tangent;
        private float _slid;

        public bool InCover { get; private set; }

        /// <summary>Há obstáculo válido à frente: o HUD e as dicas usam isto.</summary>
        public bool CoverNearby { get; private set; }

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _weapons = GetComponent<Arsenal>();
            _cameraRig = GetComponent<CameraTargetRig>();
            _controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            bool canAct = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !_health.IsDead;
            if (!canAct)
            {
                if (InCover) Exit();
                return;
            }

            if (!InCover)
            {
                CoverNearby = FindCover(out _, out _, out _);
                if (CoverNearby && GameInput.CoverPressed()) TryEnter();
                return;
            }

            if (GameInput.CoverPressed() || GameInput.JumpPressed()) { Exit(); return; }
            if (!WallStillThere()) { Exit(); return; }

            // Granada no colo: o corpo sai da cobertura antes de estourar (pressão não respeita caixote).
            var grenade = Grenade.Nearest(transform.position, 6f, _health.Team);
            if (grenade != null && GrenadeMath.ForcesOut(grenade.TimeLeft)) { Exit(); return; }

            Vector2 input = GameInput.Move();
            if (input.y < -0.6f) { Exit(); return; } // puxar para trás sai da cobertura

            if (Mathf.Abs(input.x) < 0.1f) return;
            Vector3 delta = CoverMath.Slide(_tangent, input.x, slideSpeed, Time.deltaTime, _slid, maxSlide);
            _slid += Vector3.Dot(delta, _tangent);
            _mover.AddMotion(delta);
        }

        /// <summary>Entra na cobertura à frente, se houver. Devolve falso se não há o que encostar.</summary>
        public bool TryEnter()
        {
            if (InCover) return true;
            if (!FindCover(out Vector3 point, out Vector3 normal, out _)) return false;

            _normal = normal;
            _tangent = CoverMath.Tangent(normal);
            _slid = 0f;
            InCover = true;
            CoverNearby = false;

            Vector3 snapped = CoverMath.SnapPosition(transform.position, point, normal, snapOffset);
            _mover.AddMotion(snapped - transform.position);
            _mover.CoverMode = true;
            _mover.FaceInstant(transform.position + normal); // de costas para a cobertura, olhando a rua
            if (_cameraRig != null) _cameraRig.Covered = true;
            if (_weapons != null) _weapons.Covered = true;
            return true;
        }

        /// <summary>Sai da cobertura e devolve o controle normal.</summary>
        public void Exit()
        {
            if (!InCover) return;
            InCover = false;
            _slid = 0f;
            _mover.CoverMode = false;
            if (_cameraRig != null) _cameraRig.Covered = false;
            if (_weapons != null) _weapons.Covered = false;
        }

        private void OnDisable()
        {
            Exit();
            Grenade.Exploded -= OnExplosion; // OnEnable reassina: sem isto um disable/enable dobrava o handler
        }

        private void OnEnable() => Grenade.Exploded += OnExplosion;

        private void OnDestroy() => Grenade.Exploded -= OnExplosion;

        /// <summary>O estouro perto arranca o Gabo da cobertura, mesmo que ele não tenha saído a tempo.</summary>
        private void OnExplosion(Vector3 at, float radius)
        {
            if (!InCover) return;
            if (Vector3.Distance(transform.position, at) <= radius) Exit();
        }

        /// <summary>
        /// Procura obstáculo à frente na altura do tronco. SphereCast pega caixa, barreira e parede;
        /// o topo do caixote (normal para cima) não conta: não dá para se esconder atrás do que é baixo.
        /// </summary>
        private bool FindCover(out Vector3 point, out Vector3 normal, out float height)
        {
            point = default;
            normal = default;
            height = 0f;

            Vector3 feet = _controller != null ? _controller.bounds.min : transform.position - Vector3.up;
            Vector3 origin = feet + Vector3.up * 0.75f;
            if (!Physics.SphereCast(origin, 0.25f, transform.forward, out RaycastHit hit,
                    searchDistance, mask, QueryTriggerInteraction.Ignore))
                return false;

            height = hit.point.y - feet.y;
            if (!CoverMath.IsCover(hit.normal, height)) return false;

            point = hit.point;
            normal = hit.normal;
            return true;
        }

        private bool WallStillThere()
        {
            Vector3 feet = _controller != null ? _controller.bounds.min : transform.position - Vector3.up;
            Vector3 origin = feet + Vector3.up * 0.75f;
            return Physics.Raycast(origin, -_normal, out RaycastHit hit, searchDistance + 0.6f, mask, QueryTriggerInteraction.Ignore)
                   && Vector3.Dot(hit.normal, _normal) > 0.5f;
        }
    }
}
