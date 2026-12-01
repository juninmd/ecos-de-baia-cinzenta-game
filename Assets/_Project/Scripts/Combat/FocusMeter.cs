using System;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Medidor do Foco (câmera lenta). Gasta enquanto ativo, recarrega ao acertar golpes.
    /// Usa tempo real (unscaled) para não durar mais só porque o mundo ficou lento.
    /// </summary>
    [Serializable]
    public class FocusMeter
    {
        [SerializeField] private float capacity = 5f;      // segundos de Foco com a barra cheia
        [SerializeField] private float minToActivate = 1f; // não liga com menos que isso
        [SerializeField] private float current;

        public FocusMeter(float capacity, float minToActivate, float start)
        {
            this.capacity = Mathf.Max(0.1f, capacity);
            this.minToActivate = Mathf.Clamp(minToActivate, 0f, this.capacity);
            current = Mathf.Clamp(start, 0f, this.capacity);
        }

        public float Current => current;
        public float Normalized => current / capacity;
        public bool Active { get; private set; }

        /// <summary>Atualiza o estado; devolve se o Foco está ativo neste quadro.</summary>
        public bool Tick(bool wantsFocus, float unscaledDelta)
        {
            if (!wantsFocus) Active = false;
            else if (!Active && current >= minToActivate) Active = true;

            if (Active)
            {
                current = Mathf.Max(0f, current - unscaledDelta);
                if (current <= 0f) Active = false;
            }
            return Active;
        }

        public void Add(float seconds) => current = Mathf.Min(capacity, current + Mathf.Max(0f, seconds));

        /// <summary>
        /// Gasta um bloco de uma vez (mergulho em câmera lenta). Sem saldo, não gasta nada:
        /// quem chama decide se ainda dá o golpe.
        /// </summary>
        public bool Drain(float seconds)
        {
            if (seconds <= 0f || current < seconds) return false;
            current -= seconds;
            return true;
        }
    }
}
