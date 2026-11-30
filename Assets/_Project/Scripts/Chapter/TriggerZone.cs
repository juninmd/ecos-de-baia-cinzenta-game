using System;
using Ecos.Combat;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Chapter
{
    /// <summary>Área invisível que avisa quando o Gabo entra (dispara cutscenes e eventos).</summary>
    [RequireComponent(typeof(Collider))]
    public class TriggerZone : MonoBehaviour
    {
        [SerializeField] private bool once = true;
        private bool _fired;

        public event Action Entered;
        public bool PlayerInside { get; private set; }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            // O corpo caído (ragdoll) não dispara evento: a cutscene passaria por cima da tela de queda.
            if (player.TryGetComponent(out Health health) && health.IsDead) return;
            PlayerInside = true;
            if (once && _fired) return;
            _fired = true;
            Entered?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() != null) PlayerInside = false;
        }
    }
}
