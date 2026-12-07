using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Bafo de frio: noite de chuva em Baía Cinzenta, a respiração vira fumaça a cada poucos
    /// segundos — mais rápida depois de correr. Usa o osso da cabeça do Animator se houver.
    /// </summary>
    public class BreathFog : MonoBehaviour
    {
        private static ParticleSystem _shared;

        [SerializeField] private float interval = 3.2f;

        private Transform _head;
        private Vector3 _last;
        private float _next;
        private float _exertion;

        private void Start()
        {
            var animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman) _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _next = Time.time + Random.Range(0.5f, interval);
            _last = transform.position;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            float speed = (transform.position - _last).magnitude / Time.deltaTime;
            _last = transform.position;
            _exertion = Mathf.MoveTowards(_exertion, speed > 4f ? 1f : 0f, Time.deltaTime * (speed > 4f ? 0.3f : 0.08f));
            if (Time.time < _next) return;
            _next = Time.time + Mathf.Lerp(interval, interval * 0.4f, _exertion) * Random.Range(0.85f, 1.15f);
            Puff();
        }

        private void Puff()
        {
            var ps = Shared();
            if (ps == null) return;
            Vector3 mouth = _head != null
                ? _head.position + transform.forward * 0.14f - Vector3.up * 0.06f
                : TopOfBody() + transform.forward * 0.18f;
            ParticleKit.Burst(ps, 3, mouth, transform.forward + Vector3.down * 0.2f, 30f, new Vector2(0.25f, 0.55f),
                new Vector2(0.9f, 1.5f), new Vector2(0.05f, 0.08f), new Color(0.8f, 0.82f, 0.86f, 0.16f + 0.08f * _exertion));
        }

        private Vector3 TopOfBody()
        {
            var cc = GetComponent<CharacterController>();
            return cc != null ? new Vector3(transform.position.x, cc.bounds.max.y - 0.2f, transform.position.z)
                : transform.position + Vector3.up * 1.62f;
        }

        private static ParticleSystem Shared()
        {
            if (_shared != null) return _shared;
            var root = EffectsDirector.Instance != null ? EffectsDirector.Instance.transform : null;
            if (root == null) return null;
            _shared = ParticleKit.Build(root, new ParticleKit.Spec
                { Name = "Bafo de frio", Material = FxAssets.SmokeMat, Gravity = -0.01f, Max = 200, Drag = 2f, SizeGrowth = 4f, FadeOut = true, Noise = 0.2f, Rotate = true });
            return _shared;
        }
    }
}
