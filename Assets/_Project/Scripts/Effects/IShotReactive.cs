using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>Objeto do cenário que reage a bala (vidro quebra, cano vaza, caixa de luz faísca).</summary>
    public interface IShotReactive
    {
        void OnShot(RaycastHit hit, Vector3 direction);
    }
}
