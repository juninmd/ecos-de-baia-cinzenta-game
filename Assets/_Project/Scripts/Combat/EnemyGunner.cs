using System.Collections;
using Ecos.Audio;
using Ecos.Core;
using Ecos.Fx;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Capanga armado: mantém distância, anda de lado para não virar alvo parado, atira em rajada
    /// com aviso amarelo (dá para esquivar ou contra-atacar) e avança de flanco quando perde a
    /// linha de tiro. Continua respeitando a vez do <see cref="AttackCoordinator"/>, então o
    /// tiroteio não vira um pelotão atirando junto.
    /// </summary>
    public class EnemyGunner : EnemyBrain
    {
        [Header("Tiro")]
        [Tooltip("Distância em que ele para de avançar e passa a atirar.")]
        [SerializeField] private float preferredRange = 8.5f;
        [SerializeField] private float shootRange = 16f;
        [SerializeField] private float burstDamage = 6f;
        [SerializeField] private int burstShots = 3;
        [SerializeField] private float burstSpacing = 0.14f;
        [SerializeField] private float baseSpreadDegrees = EnemyAim.BaseSpreadDegrees;
        [SerializeField] private float tightenPerShot = EnemyAim.TightenPerShot;
        [SerializeField] private float minSpreadDegrees = EnemyAim.MinSpreadDegrees;

        private float _nextShotAt;
        private float _nextFlipAt;
        private float _strafeSign = 1f;

        protected override void Awake()
        {
            base.Awake();
            _nextShotAt = Time.time + Random.Range(0.6f, 1.6f);
            _nextFlipAt = Time.time + Random.Range(1.2f, 2.4f);
        }

        protected override void OnDamaged(DamageInfo info, float dealt)
        {
            base.OnDamaged(info, dealt);
            if (Current == State.Idle) Current = State.Chase;
            _nextShotAt = Mathf.Min(_nextShotAt, Time.time + 0.35f); // revida rápido
        }

        protected override void Update()
        {
            if (Current == State.Dead) return;
            ApplyGravity();
            if (Player == null || (PlayerHealth != null && PlayerHealth.IsDead))
            {
                Current = State.Idle;
                ReleaseToken();
                return;
            }
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            if (Current is State.Telegraph or State.Attack) return;
            if (Current == State.Stagger) return;

            float dist = FlatDistance();
            if (Current == State.Idle && dist > aggroRange) return;

            FacePlayer();
            bool seeing = HasLineOfSight();
            bool myTurn = AttackCoordinator.TryAcquire(this);

            if (myTurn && seeing && dist <= shootRange && Time.time >= _nextShotAt)
            {
                Routine = StartCoroutine(ShootRoutine());
                return;
            }

            Move(Steer(NextStep(dist, seeing, myTurn)));
            FlipStrafe();
        }

        /// <summary>Para onde andar sem perder a linha de tiro.</summary>
        private Vector3 NextStep(float dist, bool seeing, bool myTurn)
        {
            Vector3 toPlayer = ToPlayer();
            Vector3 side = Vector3.Cross(Vector3.up, toPlayer.normalized);

            if (!seeing)
            {
                // Sem linha de tiro: contorna em diagonal para reaparecer de outro ângulo.
                Current = State.Chase;
                return (toPlayer.normalized * 0.75f + side * 0.65f) * moveSpeed;
            }
            if (dist > preferredRange)
            {
                Current = State.Chase;
                return toPlayer.normalized * moveSpeed;
            }
            if (dist < preferredRange * 0.55f)
            {
                Current = State.Chase;
                return -toPlayer.normalized * (moveSpeed * 0.9f); // pressionado de perto: recua atirando
            }

            // Na distância boa: anda de lado, mais rápido se a vez é de outro (não fica parado levando tiro).
            Current = State.Wait;
            float pace = myTurn ? 0.4f : 0.75f;
            return side * (_strafeSign * moveSpeed * pace);
        }

        private void FlipStrafe()
        {
            if (Time.time < _nextFlipAt) return;
            _strafeSign = -_strafeSign;
            _nextFlipAt = Time.time + Random.Range(1.6f, 3.2f);
        }

        private IEnumerator ShootRoutine()
        {
            yield return Telegraph(telegraphTime);

            Current = State.Attack;
            Anim.Trigger("Shoot");
            for (int i = 0; i < burstShots; i++)
            {
                if (CanHit(shootRange) && HasLineOfSight()) FireShot(i);
                yield return new WaitForSeconds(burstSpacing);
            }

            _nextShotAt = Time.time + attackCooldown + Random.Range(0f, 0.7f);
            ReleaseToken();
            Current = State.Chase;
            Routine = null;
        }

        /// <summary>Um tiro: mira o peito, erra por um raio que fecha com a rajada, e só machuca o que a linha achar.</summary>
        private void FireShot(int index)
        {
            Vector3 origin = transform.position + Vector3.up * 1.45f + transform.forward * 0.55f;
            Vector3 chest = Player.position + Vector3.up * 0.9f;
            Vector3 aimDir = (chest - origin).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, aimDir).normalized;
            Vector3 up = Vector3.Cross(aimDir, right);
            float radius = EnemyAim.MissRadius(FlatDistance(), index, baseSpreadDegrees, tightenPerShot, minSpreadDegrees);
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 aim = chest + right * offset.x + up * offset.y;

            SfxBank.Gunshot();
            Vector3 end = aim;
            if (Physics.Linecast(origin, aim, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                if (hit.collider.GetComponentInParent<Health>() is { } target && target.Team == Team.Player)
                    target.TakeDamage(new DamageInfo(burstDamage, AttackKind.Ranged, gameObject, aimDir) { Point = hit.point });
                Impacts.Play(hit.point, hit.normal);
            }
            Tracers.Draw(origin, end);
        }

        /// <summary>Vê o Gabo? A linha não pode parar em caixa, coluna ou parede.</summary>
        private bool HasLineOfSight()
        {
            Vector3 eye = transform.position + Vector3.up * 1.45f;
            Vector3 chest = Player.position + Vector3.up * 0.9f;
            if (!Physics.Linecast(eye, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<Health>() is { } target && target.Team == Team.Player;
        }
    }
}
