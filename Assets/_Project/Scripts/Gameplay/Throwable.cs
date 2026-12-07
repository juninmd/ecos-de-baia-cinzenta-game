using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Objeto que o Gabo pega e arremessa (garrafa, tijolo, lata): distrai capangas com o barulho,
    /// atordoa quem acertar e quebra conforme a <see cref="Durability"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Throwable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Garrafa";
        [SerializeField] private int hitsToBreak = 1;
        [SerializeField] private float noiseRadius = 12f;
        [SerializeField] private float baseDamage = 8f;

        private Rigidbody _rb;
        private Durability _durability;
        private bool _thrown;
        private GameObject _thrower;

        public string DisplayName => displayName;
        public Rigidbody Body => _rb;

        public void Configure(string name, int hits, float noise) { displayName = name; hitsToBreak = hits; noiseRadius = noise; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _durability = new Durability(hitsToBreak);
        }

        public string Prompt => $"Pegar {displayName}";
        public bool CanInteract => !_thrown && ObjectCarrier.Instance != null && !ObjectCarrier.Instance.Carrying;

        public void Interact(GameObject interactor) => ObjectCarrier.Instance?.PickUp(this);

        public void OnThrown(GameObject thrower) { _thrown = true; _thrower = thrower; }

        private void OnCollisionEnter(Collision c)
        {
            if (!_thrown) return;
            float speed = c.relativeVelocity.magnitude;
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Impact, _thrower);
            float dmg = ThrowMath.ImpactDamage(speed, _rb.mass, baseDamage);
            var target = c.collider.GetComponentInParent<IDamageable>();
            if (dmg > 0f && target != null && target.Team == Team.Enemy)
            {
                target.TakeDamage(new DamageInfo(dmg, AttackKind.Heavy, _thrower, c.relativeVelocity.normalized));
                SfxBank.Impact();
            }
            if (speed > 4f && _durability.Use()) Shatter();
            else if (speed < 1.5f) _thrown = false; // parou: dá para pegar de novo
        }

        private void Shatter()
        {
            SfxBank.Blocked();
            var shards = 5;
            for (int i = 0; i < shards; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.transform.position = transform.position + Random.insideUnitSphere * 0.1f;
                s.transform.localScale = Vector3.one * Random.Range(0.03f, 0.07f);
                var r = s.GetComponent<Renderer>();
                var mine = GetComponentInChildren<Renderer>();
                if (mine != null) r.sharedMaterial = mine.sharedMaterial;
                var rb = s.AddComponent<Rigidbody>();
                rb.mass = 0.05f;
                rb.AddExplosionForce(2f, transform.position, 1f, 0.3f, ForceMode.Impulse);
                Destroy(s, 4f);
            }
            Destroy(gameObject);
        }
    }
}
