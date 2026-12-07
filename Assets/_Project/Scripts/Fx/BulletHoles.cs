using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// Buracos de bala: um disco escuro no ponto do impacto, com um pool fixo (64) que recicla o mais
    /// antigo. Sem decal projectado e sem shader extra — lê como marca de tiro e não custa por quadro.
    /// </summary>
    public class BulletHoles : MonoBehaviour
    {
        private const int Pool = 64;

        private static BulletHoles Instance;

        [SerializeField] private Material holeMaterial;

        private Transform[] _holes;
        private Renderer[] _renderers;
        private int _next;

        /// <summary>Material criado pelo gerador de cena (garante o shader no build).</summary>
        public void Configure(Material material) => holeMaterial = material;

        private void Awake()
        {
            Instance = this;
            var material = holeMaterial != null ? holeMaterial : Fallback();
            _holes = new Transform[Pool];
            _renderers = new Renderer[Pool];
            for (int i = 0; i < Pool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Buraco de bala";
                var collider = go.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                go.transform.SetParent(transform, false);
                _renderers[i] = go.GetComponent<Renderer>();
                _renderers[i].sharedMaterial = material;
                _holes[i] = go.transform;
                go.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Marca o impacto de um RaycastHit. Em corpo (Health) não cola: o decalque fica no mundo
        /// e o personagem anda, então sobrava um disco preto flutuando na cena.
        /// </summary>
        public static void Place(RaycastHit hit)
        {
            // Porta de entrada dos impactos por material (poeira, farpa, sangue, respingo...).
            Ecos.Effects.SurfaceImpacts.Hit(hit, Vector3.zero);
            if (hit.collider != null && hit.collider.GetComponentInParent<Ecos.Combat.Health>() != null) return;
            if (!Ecos.Effects.SurfaceImpacts.Active) { Place(hit.point, hit.normal); return; }

            var kind = Ecos.Effects.SurfaceDetector.Resolve(hit.collider);
            if (kind == Ecos.Effects.SurfaceKind.Concrete && hit.normal.y > 0.8f && Ecos.Effects.PuddleRegistry.Contains(hit.point))
                kind = Ecos.Effects.SurfaceKind.Water;
            // Vidro ganha trinca (no SurfaceImpacts); água e carne não guardam furo.
            if (!Ecos.Effects.SurfaceMath.LeavesHole(kind) || kind == Ecos.Effects.SurfaceKind.Glass) return;
            Place(hit.point, hit.normal, Ecos.Effects.SurfaceMath.HoleSize(kind), HoleColor(kind));
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock _mpb;

        private static Color HoleColor(Ecos.Effects.SurfaceKind kind) => kind switch
        {
            Ecos.Effects.SurfaceKind.Wood => new Color(0.1f, 0.06f, 0.03f),
            Ecos.Effects.SurfaceKind.Metal => new Color(0.16f, 0.16f, 0.18f),
            Ecos.Effects.SurfaceKind.Fabric => new Color(0.05f, 0.05f, 0.05f),
            Ecos.Effects.SurfaceKind.Plastic => new Color(0.06f, 0.07f, 0.09f),
            _ => new Color(0.02f, 0.02f, 0.02f)
        };

        /// <summary>Marca com tamanho e cor por material (metal fica cinza-claro, madeira marrom).</summary>
        public static void Place(Vector3 point, Vector3 normal, float size, Color color)
        {
            if (Instance == null || Instance._holes == null) return;
            int i = Instance._next;
            Place(point, normal);
            float jitter = Random.Range(0.8f, 1.2f);
            Instance._holes[i].localScale = new Vector3(size * jitter, 0.004f, size * jitter);
            _mpb ??= new MaterialPropertyBlock();
            _mpb.SetColor(BaseColorId, color);
            Instance._renderers[i].SetPropertyBlock(_mpb);
        }

        /// <summary>Marca o impacto na superfície, alinhado pela normal.</summary>
        public static void Place(Vector3 point, Vector3 normal)
        {
            if (Instance == null || Instance._holes == null) return;
            int i = Instance._next;
            Instance._next = (i + 1) % Pool;

            var hole = Instance._holes[i];
            hole.position = point + normal * 0.008f;
            hole.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            float size = Random.Range(0.07f, 0.11f);
            hole.localScale = new Vector3(size, 0.004f, size);
            if (!hole.gameObject.activeSelf) hole.gameObject.SetActive(true);
        }

        private static Material Fallback()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            return shader != null ? new Material(shader) { color = new Color(0.02f, 0.02f, 0.02f) } : null;
        }
    }
}
