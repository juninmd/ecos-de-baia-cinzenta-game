using System;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>Regras de vida sem MonoBehaviour (testável).</summary>
    [Serializable]
    public class HealthPool
    {
        [SerializeField] private float max = 100f;
        [SerializeField] private float current = 100f;

        public HealthPool(float max)
        {
            this.max = Mathf.Max(1f, max);
            current = this.max;
        }

        public float Max => max;
        public float Current => current;
        public float Normalized => current / max;
        public bool IsDead => current <= 0f;

        /// <summary>Aplica dano e devolve quanto foi realmente tirado.</summary>
        public float Damage(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;
            float before = current;
            current = Mathf.Max(0f, current - amount);
            return before - current;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            current = Mathf.Min(max, current + amount);
        }

        public void Set(float value) => current = Mathf.Clamp(value, 0f, max);

        public void Reset() => current = max;
    }
}
