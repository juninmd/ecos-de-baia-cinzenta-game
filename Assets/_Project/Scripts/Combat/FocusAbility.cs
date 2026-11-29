using Ecos.Core;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// "Foco" do Gabo: segurar V / LT desacelera o mundo enquanto houver medidor.
    /// O medidor recarrega a cada golpe acertado.
    /// </summary>
    public class FocusAbility : MonoBehaviour
    {
        [SerializeField] private float slowScale = 0.35f;
        [SerializeField] private float capacitySeconds = 5f;
        [SerializeField] private float refillPerHit = 0.6f;

        private FocusMeter _meter;
        public FocusMeter Meter => _meter ??= new FocusMeter(capacitySeconds, 1f, capacitySeconds * 0.5f);
        public bool Active => Meter.Active;

        /// <summary>Simula o botão segurado (usado pelo tour de prints).</summary>
        public bool ForceHeld { get; set; }

        public void OnHitLanded() => Meter.Add(refillPerHit);

        private void Update()
        {
            var gm = GameManager.Instance;
            bool canUse = gm == null || gm.CanPlayerMove;
            bool active = Meter.Tick(canUse && (ForceHeld || GameInput.FocusHeld()), Time.unscaledDeltaTime);
            var tc = TimeController.Instance;
            if (tc != null && !tc.Paused) tc.SetFocus(active ? slowScale : 1f);
        }

        private void OnDisable()
        {
            if (TimeController.Instance != null) TimeController.Instance.SetFocus(1f);
        }
    }
}
