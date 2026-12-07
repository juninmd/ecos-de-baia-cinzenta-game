using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Marcas no mundo (sangue, queimado, vidro trincado): quads deitados na superfície, num pool
    /// fixo que recicla o mais antigo. Cor por MaterialPropertyBlock; crescimento opcional (poça).
    /// </summary>
    public class DecalPool
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Transform[] _quads;
        private readonly Renderer[] _renderers;
        private readonly float[] _born, _grow, _target;
        private readonly MaterialPropertyBlock _mpb = new();
        private int _next;

        public DecalPool(Transform parent, string name, Material material, int size)
        {
            _quads = new Transform[size];
            _renderers = new Renderer[size];
            _born = new float[size];
            _grow = new float[size];
            _target = new float[size];
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            for (int i = 0; i < size; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
                go.transform.SetParent(root, false);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                _renderers[i] = r;
                _quads[i] = go.transform;
                go.SetActive(false);
            }
        }

        /// <summary>
        /// Cola uma marca. <paramref name="growSeconds"/> &gt; 0 faz ela crescer de 20% até o tamanho
        /// (poça de sangue embaixo do corpo).
        /// </summary>
        public void Place(Vector3 point, Vector3 normal, float size, Color color, float growSeconds = 0f)
        {
            if (_quads.Length == 0 || _quads[0] == null) return;
            int i = _next;
            _next = EffectsMath.NextIndex(_next, _quads.Length);
            var q = _quads[i];
            Vector3 n = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            q.position = point + n * (0.006f + i * 0.00002f); // evita briga de profundidade entre marcas
            // O quad olha para -Z: alinhar -forward com a normal e girar aleatório em volta dela.
            q.rotation = Quaternion.LookRotation(-n) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            _born[i] = Time.time;
            _grow[i] = growSeconds;
            _target[i] = size;
            q.localScale = Vector3.one * (growSeconds > 0f ? size * 0.2f : size);
            _mpb.SetColor(BaseColorId, color);
            _renderers[i].SetPropertyBlock(_mpb);
            if (!q.gameObject.activeSelf) q.gameObject.SetActive(true);
        }

        /// <summary>Anima as marcas que crescem. Chamar no Update do dono.</summary>
        public void Tick()
        {
            float now = Time.time;
            for (int i = 0; i < _quads.Length; i++)
            {
                if (_grow[i] <= 0f || _quads[i] == null || !_quads[i].gameObject.activeSelf) continue;
                float t = Mathf.Clamp01((now - _born[i]) / _grow[i]);
                float eased = 1f - (1f - t) * (1f - t);
                _quads[i].localScale = Vector3.one * Mathf.Lerp(_target[i] * 0.2f, _target[i], eased);
                if (t >= 1f) _grow[i] = 0f;
            }
        }
    }
}
