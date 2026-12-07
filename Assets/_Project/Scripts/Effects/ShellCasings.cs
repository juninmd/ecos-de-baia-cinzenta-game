using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Cápsulas ejetadas: latão (pistola/fuzil) ou cartucho vermelho (escopeta). Física simples
    /// feita à mão (gravidade, giro, quique por raycast), som de "tim" no chão e respingo se cair
    /// na poça. Pool fixo de 48; ficam no chão por um tempo e somem encolhendo.
    /// </summary>
    public class ShellCasings : MonoBehaviour
    {
        private const int Pool = 48;
        private const float Life = 9f;

        public static ShellCasings Instance { get; private set; }

        private Transform[] _shells;
        private Vector3[] _velocity, _spin;
        private float[] _born;
        private int[] _bounces;
        private bool[] _resting, _shotgun;
        private Material _brass, _red;
        private int _next;

        private void Awake()
        {
            Instance = this;
            _brass = FxAssets.Lit("Cápsula de latão (runtime)", new Color(0.78f, 0.58f, 0.24f), 0.9f, 0.7f);
            _red = FxAssets.Lit("Cartucho (runtime)", new Color(0.55f, 0.06f, 0.05f), 0.1f, 0.5f);
            _shells = new Transform[Pool];
            _velocity = new Vector3[Pool];
            _spin = new Vector3[Pool];
            _born = new float[Pool];
            _bounces = new int[Pool];
            _resting = new bool[Pool];
            _shotgun = new bool[Pool];
            for (int i = 0; i < Pool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Cápsula";
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(transform, false);
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                _shells[i] = go.transform;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_brass != null) Destroy(_brass);
            if (_red != null) Destroy(_red);
        }

        /// <summary>Ejeta uma cápsula de <paramref name="port"/> para a direita/cima da arma.</summary>
        public static void Eject(Vector3 port, Vector3 right, Vector3 up, bool shotgun)
        {
            if (Instance == null || !EffectsSettings.Casings) return;
            Instance.Spawn(port, right, up, shotgun);
        }

        private void Spawn(Vector3 port, Vector3 right, Vector3 up, bool shotgun)
        {
            int i = _next;
            _next = EffectsMath.NextIndex(_next, Pool);
            var t = _shells[i];
            t.position = port;
            t.rotation = Random.rotation;
            t.localScale = shotgun ? new Vector3(0.022f, 0.032f, 0.022f) : new Vector3(0.011f, 0.011f, 0.011f);
            var r = t.GetComponent<Renderer>();
            r.sharedMaterial = shotgun ? _red : _brass;
            _velocity[i] = right * Random.Range(1.6f, 2.6f) + up * Random.Range(1.4f, 2.4f) + Random.insideUnitSphere * 0.3f;
            _spin[i] = Random.insideUnitSphere * 1400f;
            _born[i] = Time.time;
            _bounces[i] = 0;
            _resting[i] = false;
            _shotgun[i] = shotgun;
            t.gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            for (int i = 0; i < Pool; i++)
            {
                var t = _shells[i];
                if (t == null || !t.gameObject.activeSelf) continue;
                float age = now - _born[i];
                if (age > Life)
                {
                    // Some encolhendo no último segundo, em vez de piscar.
                    float k = 1f - (age - Life);
                    if (k <= 0f) { t.gameObject.SetActive(false); continue; }
                    t.localScale *= Mathf.Max(0.9f, k);
                    continue;
                }
                if (_resting[i]) continue;

                _velocity[i] += Physics.gravity * dt;
                Vector3 step = _velocity[i] * dt;
                if (Physics.Raycast(t.position, step.normalized, out var hit, step.magnitude + 0.01f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<Ecos.Combat.Health>() == null)
                {
                    Land(i, hit);
                }
                else
                {
                    t.position += step;
                    t.Rotate(_spin[i] * dt, Space.Self);
                }
            }
        }

        private void Land(int i, RaycastHit hit)
        {
            var t = _shells[i];
            Vector3 n = hit.normal;
            float vn = Vector3.Dot(_velocity[i], n);
            Vector3 tangent = _velocity[i] - n * vn;
            var (newN, tangentScale) = EffectsMath.Bounce(vn, tangent.magnitude);
            Vector3 tDir = tangent.sqrMagnitude > 0.0001f ? tangent.normalized : Vector3.zero;
            _velocity[i] = n * newN + tDir * tangentScale;
            _spin[i] *= 0.45f;
            t.position = hit.point + n * 0.006f;

            bool water = PuddleRegistry.Contains(hit.point);
            if (_bounces[i] < 3 && Mathf.Abs(vn) > 0.6f)
            {
                if (water)
                {
                    if (_bounces[i] == 0 && SurfaceImpacts.Instance != null) SurfaceImpacts.Instance.Ripple(hit.point, 0.12f);
                    SynthBank.PlayAt(SynthSound.WaterDrip, hit.point, 0.25f, 0.2f, 14f);
                }
                else
                {
                    SynthBank.PlayAt(_shotgun[i] ? SynthSound.ShellThud : SynthSound.CasingTink, hit.point,
                        0.35f / (1 + _bounces[i]), 0.12f, 16f);
                }
            }
            _bounces[i]++;

            if (newN == 0f && n.y > 0.6f)
            {
                // Assenta deitada, girada ao acaso em volta da normal (cápsula não fica em pé).
                _resting[i] = true;
                t.rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            }
        }
    }
}
