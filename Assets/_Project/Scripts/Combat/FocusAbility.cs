using Ecos.Core;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Bullet time do Gabo: Tab / RT liga e desliga a câmera lenta enquanto houver medidor.
    /// O medidor recarrega a cada golpe acertado. O mundo desacelera, a mira continua ágil.
    /// </summary>
    public class FocusAbility : MonoBehaviour
    {
        [SerializeField] private float slowScale = 0.3f;
        [SerializeField] private float capacitySeconds = 5f;
        [SerializeField] private float refillPerHit = 0.6f;
        [SerializeField] private float regenPerSecond = 0.18f;

        private FocusMeter _meter;
        private bool _wanted;

        public FocusMeter Meter => _meter ??= new FocusMeter(capacitySeconds, 1f, capacitySeconds);
        public bool Active => Meter.Active;
        public float SlowScale => slowScale;

        /// <summary>Simula o botão segurado (usado pelo tour de prints).</summary>
        public bool ForceHeld { get; set; }

        /// <summary>Liga/desliga por código (tour, tutoriais).</summary>
        public void SetWanted(bool on) => _wanted = on;

        public void OnHitLanded() => Meter.Add(refillPerHit);

        private void Update()
        {
            var gm = GameManager.Instance;
            bool canUse = gm == null || gm.CanPlayerMove;
            if (!canUse) _wanted = false;
            else if (GameInput.FocusPressed()) _wanted = !_wanted;

            bool wasActive = Meter.Active;
            bool active = Meter.Tick(canUse && (_wanted || ForceHeld), Time.unscaledDeltaTime);
            if (wasActive && !active) _wanted = false; // o medidor acabou: precisa apertar de novo
            if (!active && canUse) Meter.Add(regenPerSecond * Time.unscaledDeltaTime);

            var tc = TimeController.Instance;
            if (tc != null && !tc.Paused) tc.SetFocus(active ? slowScale : 1f);
        }

        private void OnDisable()
        {
            if (TimeController.Instance != null) TimeController.Instance.SetFocus(1f);
        }
    }
}
