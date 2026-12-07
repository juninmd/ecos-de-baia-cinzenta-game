using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>Zona que conclui um objetivo do diário quando o Gabo entra.</summary>
    [RequireComponent(typeof(Collider))]
    public class ObjectiveTrigger : MonoBehaviour
    {
        [SerializeField] private string objectiveId = "seguir_rastro";
        public void Configure(string id) => objectiveId = id;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Ecos.Player.PlayerController>() == null) return;
            Journal.Instance?.Objectives.Complete(objectiveId);
        }
    }
}
