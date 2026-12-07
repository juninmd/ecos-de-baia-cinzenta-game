using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Vidro que quebra no tiro (ou num golpe forte): chuva de cacos pelos dois lados, som de
    /// estilhaço, e o vão fica aberto. A primeira bala só trinca se <see cref="hitsToBreak"/> &gt; 1.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BreakableGlass : MonoBehaviour, IShotReactive
    {
        [SerializeField] private int hitsToBreak = 1;

        private int _hits;
        private bool _broken;

        public bool Broken => _broken;

        public void Configure(int hits) => hitsToBreak = Mathf.Max(1, hits);

        public void OnShot(RaycastHit hit, Vector3 direction)
        {
            if (_broken) return;
            _hits++;
            if (_hits < hitsToBreak) return;
            Shatter(hit.point, direction);
        }

        public void Shatter(Vector3 point, Vector3 direction)
        {
            if (_broken) return;
            _broken = true;
            var impacts = SurfaceImpacts.Instance;
            if (impacts != null)
            {
                var bounds = GetComponent<Collider>().bounds;
                // Cacos espalhados pela área do vidro, não só no furo.
                for (int i = 0; i < 6; i++)
                {
                    Vector3 p = new(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y), Random.Range(bounds.min.z, bounds.max.z));
                    impacts.Play(SurfaceKind.Glass, Vector3.Lerp(p, point, 0.3f), -direction, direction, 1.6f);
                }
            }
            SynthBank.PlayAt(SynthSound.GlassShatter, point, 1f, 0.05f, 45f);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }
    }
}
