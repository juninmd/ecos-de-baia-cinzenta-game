using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>Ajustes de modelo de arma: escala pelo comprimento, caixa envolvente e colisores fora.</summary>
    public static class ModelFit
    {
        /// <summary>Escala o modelo para o maior lado ter <paramref name="length"/> metros (os FBX vêm em cm).</summary>
        public static void FitLength(GameObject go, float length)
        {
            if (length <= 0f || !TryBounds(go, out var b)) return;
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (longest < 0.0001f) return;
            go.transform.localScale *= length / longest;
        }

        public static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        public static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        }
    }
}
