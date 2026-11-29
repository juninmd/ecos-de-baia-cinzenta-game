using UnityEngine;

namespace Ecos.Save
{
    /// <summary>Gatilho invisível: ao passar, o jogo salva aqui.</summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "checkpoint";
        private bool _used;

        public void Configure(string id) => checkpointId = id;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (_used || other.GetComponentInParent<Ecos.Player.PlayerController>() == null) return;
            _used = true;
            CheckpointManager.Instance?.Record(checkpointId);
            Debug.Log($"[Save] Checkpoint '{checkpointId}' salvo.");
        }
    }
}
