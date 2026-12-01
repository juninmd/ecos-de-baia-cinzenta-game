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
        private float _burstUntil;

        public FocusMeter Meter => _meter ??= new FocusMeter(capacitySeconds, 1f, capacitySeconds);
        public bool Active => Meter.Active;
        public float SlowScale => slowScale;

        /// <summary>
        /// Câmera lenta de um gesto só (mergulho): desconta do medidor e vale por
        /// <paramref name="seconds"/> de tempo real. Devolve falso se não havia saldo.
        /// </summary>
        public bool DiveBurst(float seconds)
        {
            if (seconds <= 0f || !Meter.Drain(seconds)) return false;
            _burstUntil = Mathf.Max(_burstUntil, Time.unscaledTime + seconds);
            return true;
        }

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
            if (tc != null && !tc.Paused) tc.SetFocus(active || Time.unscaledTime < _burstUntil ? slowScale : 1f);
        }

        private void OnDisable()
        {
            if (TimeController.Instance != null) TimeController.Instance.SetFocus(1f);
        }
    }
}
