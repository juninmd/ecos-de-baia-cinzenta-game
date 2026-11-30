using Ecos.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Fx
{
    /// <summary>Liga o volume de pós-processamento do Foco (cores lavadas, aberração) enquanto ele está ativo.</summary>
    public class FocusVolumeDriver : MonoBehaviour
    {
        [SerializeField] private Volume volume;
        [SerializeField] private FocusAbility focus;
        [SerializeField] private float speed = 6f;

        public void Configure(Volume v, FocusAbility f) { volume = v; focus = f; }

        private void Update()
        {
            if (volume == null) return;
            bool slow = Ecos.Core.TimeController.Instance != null && Ecos.Core.TimeController.Instance.InSlowMotion;
            float goal = (focus != null && focus.Active) || slow ? 1f : 0f;
            volume.weight = Mathf.MoveTowards(volume.weight, goal, Time.unscaledDeltaTime * speed);
        }
    }
}
