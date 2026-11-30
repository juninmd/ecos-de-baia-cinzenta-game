using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Assenta o modelo no chão medindo os renderers no primeiro quadro. O pivô do manequim
    /// importado fica no quadril, então só a posição do prefab não garante os pés no asfalto.
    /// Funciona também em cima da passarela, porque procura o collider mais próximo abaixo.
    /// </summary>
    public class VisualFootAlign : MonoBehaviour
    {
        private bool _aligned;

        private void Start() => Align();

        private void LateUpdate()
        {
            if (_aligned) return;
            _aligned = true;
            Align();
        }

        public void Align()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            if (bounds.size.y < 0.05f) return;

            float ground = FindGround();
            transform.position += Vector3.up * (ground - bounds.min.y);
        }

        private float FindGround()
        {
            Transform owner = transform.parent != null ? transform.parent : transform;
            Vector3 origin = owner.position + Vector3.up * 2f;
            var hits = Physics.RaycastAll(origin, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            float y = owner.position.y;
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(owner)) continue;
                if (hit.distance >= nearest) continue;
                nearest = hit.distance;
                y = hit.point.y;
            }
            return y;
        }
    }
}
