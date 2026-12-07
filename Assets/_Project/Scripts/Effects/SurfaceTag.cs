using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>Força a superfície de um objeto quando o nome não basta (ex.: um cubo que é vidro).</summary>
    public class SurfaceTag : MonoBehaviour
    {
        [SerializeField] private SurfaceKind kind = SurfaceKind.Concrete;

        public SurfaceKind Kind => kind;

        public void Configure(SurfaceKind surface) => kind = surface;
    }
}
