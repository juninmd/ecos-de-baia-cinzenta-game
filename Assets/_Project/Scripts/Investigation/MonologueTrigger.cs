using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>Zona que enfileira uma fala do monólogo interno quando o Gabo passa.</summary>
    [RequireComponent(typeof(Collider))]
    public class MonologueTrigger : MonoBehaviour
    {
        [SerializeField] private string lineId = "fala";
        [SerializeField, TextArea(2, 4)] private string text = "";
        [SerializeField] private int priority;

        public void Configure(string id, string line, int prio = 0) { lineId = id; text = line; priority = prio; }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Ecos.Player.PlayerController>() == null) return;
            InnerMonologue.Instance?.Queue.Enqueue(lineId, text, priority);
        }
    }
}
