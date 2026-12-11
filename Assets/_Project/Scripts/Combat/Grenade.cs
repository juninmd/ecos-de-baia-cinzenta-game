using System;
using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Fx;
using Ecos.Player;
using UnityEngine;
namespace Ecos.Combat
{
    /// <summary>
    /// Granada de mão: voa com física, pisca mais rápido no fim e estoura. O estouro é pressão —
    /// **ignora parede** — então quem fica atrás do caixote leva o dano do mesmo jeito. É o que
    /// tira o jogador da cobertura e obriga a trocar de posição.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grenade : MonoBehaviour
    {
        /// <summary>Granadas no ar (o HUD e a cobertura consultam).</summary>
        public static readonly List<Grenade> Live = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Live.Clear();
            Spawned = null;
            Exploded = null;
        }

        /// <summary>Granada jogada: o HUD acende o aviso.</summary>
        public static event Action<Grenade> Spawned;

        /// <summary>Estourou (posição, raio): a cobertura e o HUD reagem.</summary>
        public static event Action<Vector3, float> Exploded;

        [SerializeField] private float fuseSeconds = 2.4f;
        [SerializeField] private float radius = 4.5f;
        [SerializeField] private float maxDamage = 55f;
        [SerializeField] private float minDamage = 12f;
        [SerializeField] private float knockback = 7f;

        private float _detonateAt;
        private Team _team = Team.Enemy;
        private GameObject _thrower;
        private Light _light;
        private bool _exploded;

        public float TimeLeft => _detonateAt <= 0f ? fuseSeconds : GrenadeMath.FuseLeft(_detonateAt, Time.time);
        public bool HasExploded => _exploded;
        public float Radius => radius;

        /// <summary>De quem é a granada: quem está no mesmo time não toma dano dela.</summary>
        public Team Team => _team;

        /// <summary>Joga uma granada de <paramref name="from"/> para <paramref name="target"/>.</summary>
        public static Grenade ThrowAt(Vector3 from, Vector3 target, float flightSeconds, float fuse,
            GameObject thrower, Team team)
        {
            var go = new GameObject("Granada");
            go.transform.position = from;

            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            body.linearDamping = 0.05f;
            body.angularDamping = 0.2f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var collider = go.AddComponent<SphereCollider>();
            collider.radius = 0.09f;

            var grenade = go.AddComponent<Grenade>();
            grenade.fuseSeconds = Mathf.Max(0.4f, fuse);
            grenade._team = team;
            grenade._thrower = thrower;
            body.linearVelocity = GrenadeMath.Velocity(from, target, flightSeconds, Physics.gravity.y);
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
            return grenade;
        }

        /// <summary>Granada viva mais perto de um ponto (o HUD e a cobertura usam). Ignora as do time pedido.</summary>
        public static Grenade Nearest(Vector3 from, float maxDistance, Team? excluding = null)
        {
            Grenade best = null;
            float bestDistance = maxDistance * maxDistance;
            foreach (var grenade in Live)
            {
                if (grenade == null || grenade._exploded) continue;
                if (excluding.HasValue && grenade._team == excluding.Value) continue;
                float d = (grenade.transform.position - from).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = grenade;
            }
            return best;
        }

        private void Awake()
        {
            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.22f, 0.12f);
            _light.range = 6f;
            _light.intensity = 0.8f;
            _light.shadows = LightShadows.None;
        }

        private void OnEnable()
        {
            // O pavio é armado no primeiro Update: OnEnable roda dentro do AddComponent, antes de
            // ThrowAt escrever fuseSeconds, e o valor do campo (2,4) vencia a chamada.
            Live.Add(this);
            Spawned?.Invoke(this);
        }

        private void OnDisable() => Live.Remove(this);

        private void Update()
        {
            if (_exploded) return;
            if (_detonateAt <= 0f) _detonateAt = Time.time + fuseSeconds;

            float left = TimeLeft;
            if (_light != null)
            {
                _light.intensity = GrenadeMath.Warning(left)
                    ? (Mathf.Sin(Time.unscaledTime * 28f) > 0f ? 7f : 0.4f)
                    : 0.8f;
            }
            if (left <= 0f) Detonate();
        }

        private void Detonate()
        {
            _exploded = true;
            Vector3 at = transform.position;

            foreach (var health in FindObjectsByType<Health>())
            {
                if (health == null || health.IsDead || health.Team == _team) continue;
                float distance = Vector3.Distance(health.transform.position, at);
                if (distance > radius) continue;
                float damage = GrenadeMath.DamageAt(distance, radius, maxDamage, minDamage);
                Vector3 direction = (health.transform.position - at + Vector3.up * 0.5f).normalized;
                health.TakeDamage(new DamageInfo(damage, AttackKind.Unblockable, _thrower, direction) { Point = at });
            }

            // Empurrão em quem tem física (caixotes, corpos) e no jogador (CharacterController).
            foreach (var collider in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var body = collider.attachedRigidbody;
                if (body == null || body.isKinematic) continue;
                float t = Mathf.Clamp01(Vector3.Distance(body.position, at) / radius);
                body.AddExplosionForce(knockback * (1f - t), at, radius, 0.6f, ForceMode.VelocityChange);
            }
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                float distance = Vector3.Distance(player.transform.position, at);
                if (distance <= radius)
                {
                    Vector3 push = player.transform.position - at;
                    push.y = 0f;
                    float t = Mathf.Clamp01(distance / radius);
                    player.AddMotion(push.normalized * (knockback * (1f - t)));
                }
            }

            for (int i = 0; i < 10; i++)
                Impacts.Play(at + UnityEngine.Random.insideUnitSphere * 0.45f, Vector3.up);
            BlastFlash.Spawn(at, radius, 9f, 0.5f);
            SfxBank.Explosion();
            CameraShake.Shake(0.11f, 0.3f);
            Exploded?.Invoke(at, radius);
            Destroy(gameObject);
        }
    }
}
