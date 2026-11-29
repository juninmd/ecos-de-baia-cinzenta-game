using System;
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
            if (other.GetComponentInParent<PlayerController>() == null) return;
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
