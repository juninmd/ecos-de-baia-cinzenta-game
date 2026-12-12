using System.Collections.Generic;
using Ecos.Combat;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Descobre de que é feito um collider: <see cref="SurfaceTag"/> explícita, corpo com vida (carne),
    /// ou palavras-chave nos nomes do objeto, dos pais e do material. Guarda o resultado por collider.
    /// </summary>
    public static class SurfaceDetector
    {
        private static readonly Dictionary<EntityId, SurfaceKind> Cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Cache.Clear();

        public static SurfaceKind Resolve(Collider collider)
        {
            if (collider == null) return SurfaceKind.Concrete;
            EntityId id = collider.GetEntityId();
            if (Cache.TryGetValue(id, out var cached)) return cached;
            var kind = Compute(collider);
            if (Cache.Count > 4096) Cache.Clear(); // cena recarregada várias vezes: não cresce para sempre
            Cache[id] = kind;
            return kind;
        }

        /// <summary>Superfície embaixo de um ponto (pés, cápsula caindo). Sem chão, concreto.</summary>
        public static SurfaceKind Below(Vector3 point, float distance = 1.5f)
        {
            if (PuddleRegistry.Contains(point)) return SurfaceKind.Water;
            return Physics.Raycast(point + Vector3.up * 0.2f, Vector3.down, out var hit, distance + 0.2f, ~0, QueryTriggerInteraction.Ignore)
                ? Resolve(hit.collider)
                : SurfaceKind.Concrete;
        }

        private static SurfaceKind Compute(Collider collider)
        {
            var tag = collider.GetComponentInParent<SurfaceTag>();
            if (tag != null) return tag.Kind;
            if (collider.GetComponentInParent<Health>() != null) return SurfaceKind.Flesh;

            var names = new List<string>(8);
            var t = collider.transform;
            for (int depth = 0; t != null && depth < 4; depth++, t = t.parent) names.Add(t.name);
            var renderer = collider.GetComponent<Renderer>();
            if (renderer == null) renderer = collider.GetComponentInChildren<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null) names.Add(renderer.sharedMaterial.name);
            if (collider.sharedMaterial != null) names.Add(collider.sharedMaterial.name);
            return SurfaceMath.Classify(names.ToArray());
        }
    }
}
