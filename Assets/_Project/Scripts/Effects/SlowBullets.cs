using Ecos.Core;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// A bala que dá para ver no bullet time: um risco brilhante com rastro e anéis de ar
    /// deslocado, que viaja do cano até o ponto atingido. É só visual — o acerto já aconteceu no
    /// raycast — mas é a assinatura do gênero. Em tempo normal não desenha nada.
    /// </summary>
    public class SlowBullets : MonoBehaviour
    {
        private const int Pool = 24;

        public static SlowBullets Instance { get; private set; }

        private Transform[] _bullets;
        private TrailRenderer[] _trails;
        private Vector3[] _from, _to;
        private float[] _speed, _travelled, _nextRing;
        private ParticleSystem _rings;
        private int _next;

        private void Awake()
        {
            Instance = this;
            _rings = ParticleKit.Build(transform, new ParticleKit.Spec
                { Name = "Bala lenta: anéis de ar", Material = FxAssets.RingMat, Max = 256, SizeGrowth = 2.5f, FadeOut = true });
            _bullets = new Transform[Pool];
            _trails = new TrailRenderer[Pool];
            _from = new Vector3[Pool];
            _to = new Vector3[Pool];
            _speed = new float[Pool];
            _travelled = new float[Pool];
            _nextRing = new float[Pool];
            var glow = FxAssets.GlowMat;
            var trailMat = FxAssets.SparkMat;
            for (int i = 0; i < Pool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Bala lenta";
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(0.018f, 0.04f, 0.018f);
                var r = go.GetComponent<Renderer>();
                if (glow != null) r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var trail = go.AddComponent<TrailRenderer>();
                trail.time = 0.35f;
                trail.minVertexDistance = 0.05f;
                trail.widthMultiplier = 0.025f;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.startColor = new Color(1f, 0.85f, 0.6f, 0.8f);
                trail.endColor = new Color(1f, 0.7f, 0.4f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (trailMat != null) trail.sharedMaterial = trailMat;
                trail.emitting = false;
                _trails[i] = trail;
                _bullets[i] = go.transform;
                go.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Mundo devagar o bastante para valer a pena desenhar a bala?</summary>
        public static bool WorthIt => Time.timeScale < 0.95f
            && (TimeController.Instance == null || !TimeController.Instance.Paused);

        public static void Fire(Vector3 from, Vector3 to)
        {
            if (Instance == null || !WorthIt) return;
            float speed = EffectsMath.SlowBulletSpeed(Time.timeScale);
            if (speed <= 0f) return;
            int i = Instance._next;
            Instance._next = EffectsMath.NextIndex(i, Pool);
            var b = Instance._bullets[i];
            Instance._from[i] = from;
            Instance._to[i] = to;
            Instance._speed[i] = speed; // metros por segundo REAL: em câmera lenta a bala anda devagar na tela
            Instance._travelled[i] = 0f;
            Instance._nextRing[i] = 0.4f;
            Vector3 dir = (to - from).normalized;
            b.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, dir));
            b.gameObject.SetActive(true);
            Instance._trails[i].Clear();
            Instance._trails[i].emitting = true;
        }

        private void Update()
        {
            if (TimeController.Instance != null && TimeController.Instance.Paused) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < Pool; i++)
            {
                var b = _bullets[i];
                if (b == null || !b.gameObject.activeSelf) continue;
                float total = Vector3.Distance(_from[i], _to[i]);
                _travelled[i] += _speed[i] * dt;
                if (_travelled[i] >= total)
                {
                    _trails[i].emitting = false;
                    b.gameObject.SetActive(false);
                    continue;
                }
                Vector3 dir = (_to[i] - _from[i]) / Mathf.Max(0.001f, total);
                b.position = _from[i] + dir * _travelled[i];
                if (_travelled[i] >= _nextRing[i])
                {
                    _nextRing[i] += 0.9f;
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = b.position,
                        velocity = Vector3.zero,
                        startLifetime = 0.5f,
                        startSize = 0.07f,
                        startColor = new Color(0.85f, 0.9f, 1f, 0.25f)
                    };
                    _rings.Emit(emit, 1);
                }
            }
        }
    }
}
