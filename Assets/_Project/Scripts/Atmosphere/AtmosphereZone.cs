using Ecos.Level;
using UnityEngine;

namespace Ecos.Atmosphere
{
    /// <summary>
    /// Caixa de clima na cena (beco, galpão, sala). O <see cref="AtmosphereDirector"/> mistura as zonas pela
    /// posição da câmera. Coberta, ela também leva um gatilho onde a chuva morre.
    /// </summary>
    public class AtmosphereZone : MonoBehaviour
    {
        [SerializeField] private Mood mood = Mood.Alley;
        [SerializeField] private Vector3 size = new(10f, 4f, 10f);
        [Tooltip("Metros de transição para fora da caixa.")]
        [SerializeField] private float falloff = 3f;
        [SerializeField] private bool roofed;

        public bool Roofed => roofed;

        public void Configure(Mood zoneMood, Vector3 boxSize, float falloffMeters, bool hasRoof)
        {
            mood = zoneMood;
            size = boxSize;
            falloff = falloffMeters;
            roofed = hasRoof;
        }

        public ZoneSpec ToSpec() => new()
        {
            Name = name, Mood = mood, Center = transform.position, Size = size, Falloff = falloff, Roofed = roofed
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = roofed ? new Color(1f, 0.6f, 0.2f, 0.8f) : new Color(0.3f, 0.7f, 1f, 0.8f);
            Gizmos.DrawWireCube(transform.position, size);
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawWireCube(transform.position, size + Vector3.one * (falloff * 2f));
        }
    }
}
