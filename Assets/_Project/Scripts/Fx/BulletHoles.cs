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
            if (hit.collider != null && hit.collider.GetComponentInParent<Ecos.Combat.Health>() != null) return;
            Place(hit.point, hit.normal);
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
