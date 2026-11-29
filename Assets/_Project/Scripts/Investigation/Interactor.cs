using Ecos.Core;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Fica no jogador: encontra o interagível mais próximo à frente e aciona com E / botão Sul.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] private float radius = 1.5f;
        [SerializeField] private Vector3 offset = new(0f, 1f, 0.8f);
        [SerializeField] private LayerMask mask = ~0;

        private readonly Collider[] _hits = new Collider[16];

        public IInteractable Current { get; private set; }

        private void Update()
        {
            Current = FindBest();
            bool canAct = GameManager.Instance == null || GameManager.Instance.CanPlayerMove;
            if (canAct && Current != null && GameInput.InteractPressed())
                Current.Interact(gameObject);
        }

        private IInteractable FindBest()
        {
            Vector3 center = transform.TransformPoint(offset);
            int count = Physics.OverlapSphereNonAlloc(center, radius, _hits, mask, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent(out IInteractable it) || !it.CanInteract) continue;
                if (it is Behaviour b && !b.enabled) continue;
                float d = (_hits[i].transform.position - center).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }

        private void OnGUI()
        {
            // HUD provisório até a UI definitiva.
            if (Current == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18 };
            GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height - 90, 400, 40), $"[E] {Current.Prompt}", style);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.TransformPoint(offset), radius);
        }
    }
}
