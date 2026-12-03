using System.Collections;
using Ecos.Audio;
using Ecos.Core;
using Ecos.Player;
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

        [Header("Cobertura")]
        [SerializeField] private bool usesCover = true;
        [SerializeField] private float coverSearchRadius = 13f;
        [Tooltip("Quanto tempo escondido antes de espiar de novo.")]
        [SerializeField] private float coverHoldSeconds = 1.1f;
        [SerializeField] private float peekSeconds = 2.6f;

        [Header("Granada")]
        [Tooltip("Granada é o que tira o jogador de trás do caixote: ele não pode ficar parado.")]
        [SerializeField] private bool throwsGrenades = true;
        [SerializeField] private float grenadeCooldown = 8f;
        [SerializeField] private float grenadeFlight = 1.1f;
        [SerializeField] private float grenadeFuse = 2.4f;
        [SerializeField] private float grenadeMinRange = 5f;
        [SerializeField] private float grenadeMaxRange = 18f;

        private float _nextShotAt;
        private float _nextFlipAt;
        private float _strafeSign = 1f;
        private float _lastSeenAt;
        private float _nextGrenadeAt;
        private CoverSpot _cover;
        private float _hideUntil;
        private float _peekUntil;
        private float _coverGiveUpAt;
        private float _suppressedUntil;

        protected override void Awake()
        {
            base.Awake();
            _nextShotAt = Time.time + Random.Range(0.6f, 1.6f);
            _nextFlipAt = Time.time + Random.Range(1.2f, 2.4f);
            _nextGrenadeAt = Time.time + Random.Range(4f, 7f);
        }

        protected override void OnDamaged(DamageInfo info, float dealt)
        {
            base.OnDamaged(info, dealt);
            if (Current == State.Idle) Current = State.Chase;
            _nextShotAt = Mathf.Min(_nextShotAt, Time.time + 0.35f); // revida rápido
            _suppressedUntil = Time.time + 2.4f;                     // sob fogo: procura cobertura
            TryTakeCover();
        }

        protected override void OnDied()
        {
            ReleaseCover();
            base.OnDied();
        }

        private bool InCover
        {
            get
            {
                if (_cover == null) return false;
                Vector3 a = transform.position;
                Vector3 b = _cover.transform.position;
                a.y = 0f;
                b.y = 0f;
                return Vector3.Distance(a, b) < 0.85f;
            }
        }

        private void TryTakeCover()
        {
            if (!usesCover || _cover != null || Time.time > _suppressedUntil) return;
            var spot = CoverSpot.Nearest(transform.position, coverSearchRadius);
            if (spot == null || !spot.TryClaim()) return;
            _cover = spot;
            _coverGiveUpAt = Time.time + 3.5f;
            _hideUntil = Time.time;
            _peekUntil = Time.time;
        }

        private void ReleaseCover()
        {
            if (_cover != null) _cover.Release();
            _cover = null;
        }

        /// <summary>Escondido → espia (atira) → esconde de novo. Devolve verdadeiro se está escondido.</summary>
        private bool CoverHiding()
        {
            if (_cover == null || !InCover) return false;
            float now = Time.time;
            if (now >= _peekUntil)
            {
                _hideUntil = now + coverHoldSeconds + Random.Range(-0.2f, 0.4f);
                _peekUntil = _hideUntil + peekSeconds;
            }
            return now < _hideUntil;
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

            // Cobertura: corre para o ponto, esconde, espia para atirar e volta.
            if (_cover != null)
            {
                if (FlatDistance() > shootRange + 8f) ReleaseCover();
                else if (!InCover)
                {
                    if (Time.time > _coverGiveUpAt) ReleaseCover();
                    else
                    {
                        Current = State.Chase;
                        Move(Steer((_cover.transform.position - transform.position).normalized * moveSpeed));
                        return;
                    }
                }
                else if (CoverHiding())
                {
                    Current = State.Wait;
                    return;
                }
            }

            bool seeing = HasLineOfSight();
            if (seeing) _lastSeenAt = Time.time;
            bool myTurn = AttackCoordinator.TryAcquire(this);

            if (ShouldThrowGrenade(dist, seeing))
            {
                ThrowGrenade();
                return;
            }

            if (myTurn && seeing && dist <= shootRange && Time.time >= _nextShotAt)
            {
                Routine = StartCoroutine(ShootRoutine());
                return;
            }

            ReleaseToken(); // sem tiro neste quadro, não segura a vez: dois circulando travavam a onda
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

        /// <summary>O jogador se escondeu atrás de cobertura e não está mais exposto? Granada nele.</summary>
        private bool ShouldThrowGrenade(float dist, bool seeing)
        {
            if (!throwsGrenades || Time.time < _nextGrenadeAt) return false;
            if (dist < grenadeMinRange || dist > grenadeMaxRange) return false;

            var coverPlayer = Player != null ? Player.GetComponentInParent<PlayerCover>() : null;
            bool hiding = coverPlayer != null && coverPlayer.InCover;
            bool lostSight = !seeing && Time.time - _lastSeenAt > 1.5f;
            return hiding || lostSight;
        }

        /// <summary>Arremessa a granada no pé do jogador e larga a vez para trocar de posição.</summary>
        private void ThrowGrenade()
        {
            Current = State.Attack;
            Anim.Trigger("Heavy");
            SfxBank.Swing();
            Vector3 from = transform.position + Vector3.up * 1.5f + transform.forward * 0.4f;
            Grenade.ThrowAt(from, Player.position, grenadeFlight, grenadeFuse, gameObject, Team.Enemy);
            _nextGrenadeAt = Time.time + grenadeCooldown + Random.Range(0f, 2f);
            ReleaseToken();
            Current = State.Chase; // sem isto o capanga ficava em Attack para sempre (Update sai cedo)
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
            float radius = EnemyAim.MissRadius(FlatDistance(), index, baseSpreadDegrees, tightenPerShot, minSpreadDegrees);
            Vector3 aim = Ballistics.Scatter(origin, chest, radius);
            SfxBank.GunshotAt(origin);
            Ballistics.Shot(origin, aim, burstDamage, gameObject, Team.Enemy);
        }

        /// <summary>Vê o Gabo? A linha não pode parar em caixa, coluna ou parede.</summary>
        private bool HasLineOfSight()
        {
            Vector3 eye = transform.position + Vector3.up * 1.45f;
            Vector3 chest = Player.position + Vector3.up * 0.9f;
            return Ballistics.LineOfSight(eye, chest, Team.Player);
        }
    }
}
