using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// Traçantes do tiro inimigo: uma piscada curta na linha do disparo, com um punhado de
    /// LineRenderers reaproveitados. Sem prefab e sem instanciar objeto por bala.
    /// </summary>
    public class Tracers : MonoBehaviour
    {
        private const int Max = 24;
        private const float Seconds = 0.07f;

        private static Tracers Instance;

        [SerializeField] private Material tracerMaterial;

        private LineRenderer[] _lines;
        private float[] _until;
        private int _next;

        /// <summary>Material criado pelo gerador de cena (garante o shader no build).</summary>
        public void Configure(Material tracer) => tracerMaterial = tracer;

        private void Awake()
        {
            Instance = this;
            var material = tracerMaterial != null ? tracerMaterial : DefaultMaterial();
            _lines = new LineRenderer[Max];
            _until = new float[Max];
            for (int i = 0; i < Max; i++)
            {
                var go = new GameObject($"Traçante {i}");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.widthMultiplier = 0.02f;
                line.numCapVertices = 2;
                line.material = material;
                line.startColor = new Color(1f, 0.72f, 0.3f, 1f);
                line.endColor = new Color(1f, 0.72f, 0.3f, 0.05f);
                line.enabled = false;
                _lines[i] = line;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Desenha um traçante de <paramref name="from"/> a <paramref name="to"/>.</summary>
        public static void Draw(Vector3 from, Vector3 to)
        {
            if (Instance == null || Instance._lines == null) return;
            int i = Instance._next;
            Instance._next = (i + 1) % Max;
            var line = Instance._lines[i];
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
            Instance._until[i] = Time.unscaledTime + Seconds;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _lines.Length; i++)
                if (_lines[i].enabled && now >= _until[i]) _lines[i].enabled = false;
        }

        private static Material DefaultMaterial()
        {
            foreach (var name in new[] { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default" })
            {
                var shader = Shader.Find(name);
                if (shader != null) return new Material(shader) { color = new Color(1f, 0.8f, 0.45f) };
            }
            return null;
        }
    }
}
