using Ecos.Combat;
using Ecos.Core;
using Ecos.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ecos.Characters
{
    /// <summary>
    /// "Corpo" de um personagem: liga ragdoll, reação procedural, IK e câmera lenta ao sistema de vida.
    /// Instala-se sozinho em todo Animator Humanoid da cena (Gabo, capangas, chefe, NPCs),
    /// então nenhuma cena ou prefab precisa ser refeito.
    ///  • Todo golpe: tranco procedural no tronco + hit-stop (o mundo "trava" por centésimos).
    ///  • Contra-ataque num capanga: nocaute em ragdoll e ele levanta sozinho (EnemyBrain decide).
    ///  • Morte: ragdoll com o impulso do golpe no osso atingido.
    ///  • Golpe final (chefe ou último capanga por perto): câmera lenta e voo mais forte.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterPhysicsRig : MonoBehaviour
    {
        [SerializeField] private float finalBlowSlowScale = 0.2f;
        [SerializeField] private float finalBlowSeconds = 1.6f;
        [SerializeField] private float nearbyRadius = 18f;

        public RagdollRig Ragdoll { get; private set; }
        public HitFlinch Flinch { get; private set; }
        public CharacterIK IK { get; private set; }

        private Health _health;
        private Combatant _combatant;
        private DamageInfo _lastHit;

        // ------------------------------------------------------------ instalação automática

        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _hooked = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            InstallAll();
            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneLoaded += (_, _) => InstallAll();
        }

        /// <summary>Instala em todos os Animators Humanoid ativos que ainda não têm corpo.</summary>
        public static void InstallAll()
        {
            foreach (var anim in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                Install(anim);
        }

        public static CharacterPhysicsRig Install(Animator anim)
        {
            if (anim == null || !anim.isHuman) return null;
            var cc = anim.GetComponentInParent<CharacterController>();
            Transform root = cc != null ? cc.transform : (anim.transform.parent != null ? anim.transform.parent : anim.transform);
            if (root.TryGetComponent(out CharacterPhysicsRig existing)) return existing;
            var rig = root.gameObject.AddComponent<CharacterPhysicsRig>();
            rig.Setup(anim);
            return rig;
        }

        // ------------------------------------------------------------ montagem

        private void Setup(Animator anim)
        {
            _health = GetComponent<Health>();
            _combatant = GetComponent<Combatant>();

            if (_health != null)
            {
                Ragdoll = gameObject.AddComponent<RagdollRig>();
                if (!Ragdoll.Build(anim)) { Destroy(Ragdoll); Ragdoll = null; }
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
                _health.Revived += OnRevived;
            }

            Flinch = anim.gameObject.AddComponent<HitFlinch>();
            IK = anim.gameObject.AddComponent<CharacterIK>();
            IK.LookProvider = BuildLookProvider();
        }

        private System.Func<Vector3?> BuildLookProvider()
        {
            // Gabo: olha o inimigo travado; sem trava, o capanga vivo mais próximo.
            if (TryGetComponent(out LockOnTargeting lockOn))
                return () =>
                {
                    if (lockOn.Current != null && lockOn.Current.Alive) return (Vector3?)(lockOn.Current.AimPoint + Vector3.up * 0.4f);
                    Combatant best = null;
                    float bestD = 36f;
                    foreach (var c in Combatant.All)
                    {
                        if (!c.Alive) continue;
                        float d = (c.transform.position - transform.position).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = c; }
                    }
                    if (best == null) return null;
                    return best.AimPoint + Vector3.up * 0.4f;
                };

            // Capangas, chefe e NPCs: olham o Gabo.
            var player = Object.FindFirstObjectByType<PlayerController>();
            return () =>
            {
                if (player == null || (_health != null && _health.IsDead)) return null;
                return (Vector3?)(player.transform.position + Vector3.up * 0.7f);
            };
        }

        // ------------------------------------------------------------ eventos de vida

        private void OnDamaged(DamageInfo info, float dealt)
        {
            _lastHit = info;
            float strength = info.Kind switch
            {
                AttackKind.Light => 1f,
                AttackKind.Heavy => 1.8f,
                AttackKind.Counter => 2.2f,
                _ => 2.5f,
            };
            if (Flinch != null) Flinch.Kick(info.Direction, strength);

            // Hit-stop: o impacto "pesa". Mais curto quando quem apanha é o Gabo (não atrapalha a defesa).
            var tc = TimeController.Instance;
            if (tc != null)
            {
                bool player = _health.Team == Team.Player;
                tc.HitStop(player ? 0.15f : 0.06f, (player ? 0.035f : 0.05f) * strength);
            }
        }

        private void OnDied()
        {
            bool final = _health.Team == Team.Enemy && RagdollMath.IsFinalBlow(_combatant != null && _combatant.IsBoss, OthersAliveNearby());
            if (final && TimeController.Instance != null)
                TimeController.Instance.SlowMotion(finalBlowSlowScale, finalBlowSeconds);

            if (Ragdoll == null) return; // (o EnemyBrain já desliga o CharacterController do inimigo morto)
            Ragdoll.Die(_lastHit.Direction, RagdollMath.ImpulsePerKg(_lastHit.Kind, final), _lastHit.Point);
        }

        private void OnRevived()
        {
            if (Ragdoll != null) Ragdoll.Restore();
        }

        /// <summary>Usado pelo EnemyBrain: derruba e devolve quanto tempo o capanga fica fora.</summary>
        public bool TryKnockdown(DamageInfo info, out float duration)
        {
            duration = 0f;
            if (Ragdoll == null || _health.IsDead) return false;
            if (!Ragdoll.Knockdown(info.Direction, RagdollMath.ImpulsePerKg(info.Kind, false), info.Point)) return false;
            duration = Ragdoll.KnockdownTotal;
            return true;
        }

        private int OthersAliveNearby()
        {
            int n = 0;
            foreach (var c in Combatant.All)
                if (c != _combatant && c.Alive && (c.transform.position - transform.position).sqrMagnitude < nearbyRadius * nearbyRadius)
                    n++;
            return n;
        }

        private void OnDestroy()
        {
            if (_health == null) return;
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            _health.Revived -= OnRevived;
        }
    }
}
