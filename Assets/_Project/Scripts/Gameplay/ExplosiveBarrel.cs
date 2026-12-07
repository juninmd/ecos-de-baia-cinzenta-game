using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Barril/botijão explosivo: tiro ou golpe o detona, ferindo e derrubando em volta.</summary>
    [RequireComponent(typeof(Health))]
    public class ExplosiveBarrel : MonoBehaviour
    {
        [SerializeField] private float radius = 5f;
        [SerializeField] private float damage = 70f;
        [SerializeField] private float force = 12f;
        private Health _health;
        private bool _exploded;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _health.Died += Explode;
        }

        private void Explode()
        {
            if (_exploded) return;
            _exploded = true;
            Vector3 c = transform.position;
            SfxBank.Explosion();
            NoiseSystem.Emit(c, 40f, NoiseKind.Explosion, gameObject);
            if (TimeController() is { } tc) tc.HitStop(0.2f, 0.12f);
            var hits = Physics.OverlapSphere(c, radius, ~0, QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<IDamageable>();
            int kills = 0;
            foreach (var h in hits)
            {
                if (h.attachedRigidbody != null && !h.attachedRigidbody.isKinematic)
                    h.attachedRigidbody.AddExplosionForce(force, c, radius, 0.6f, ForceMode.Impulse);
                var d = h.GetComponentInParent<IDamageable>();
                if (d == null || d == (IDamageable)_health || !done.Add(d)) continue;
                float k = 1f - Mathf.Clamp01(Vector3.Distance(c, h.transform.position) / radius);
                bool wasAlive = !d.IsDead;
                d.TakeDamage(new DamageInfo(damage * (0.3f + 0.7f * k), AttackKind.Unblockable, gameObject, (h.transform.position - c).normalized));
                if (wasAlive && d.IsDead && d.Team == Team.Enemy) kills++;
            }
            AchievementTracker.Instance?.ReportBarrelKills(kills);
            var flash = new GameObject("Explosão").AddComponent<Light>();
            flash.transform.position = c + Vector3.up;
            flash.color = new Color(1f, 0.6f, 0.25f);
            flash.range = radius * 3f;
            flash.intensity = 12f;
            Destroy(flash.gameObject, 0.15f);
            Destroy(gameObject);
        }

        private static Ecos.Core.TimeController TimeController() => Ecos.Core.TimeController.Instance;
    }
}
