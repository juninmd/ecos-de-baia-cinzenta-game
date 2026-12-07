using System;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Fica no jogador: faz barulho de passos conforme a velocidade (agachado quase não faz).
    /// Os tiros já chamam <see cref="NoiseSystem.Emit"/> pelo <see cref="PlayerGunNoise"/>.
    /// </summary>
    public class PlayerNoise : MonoBehaviour
    {
        [SerializeField] private float interval = 0.4f;

        private Ecos.Player.PlayerController _pc;
        private float _next;

        /// <summary>Alcance do último passo (o HUD mostra como "ruído").</summary>
        public float LastRadius { get; private set; }

        private void Awake() => _pc = GetComponent<Ecos.Player.PlayerController>();

        private void Update()
        {
            if (_pc == null) return;
            LastRadius = Mathf.MoveTowards(LastRadius, 0f, Time.deltaTime * 6f);
            if (!_pc.IsGrounded || Time.time < _next) return;
            float r = PerceptionMath.FootstepNoise(_pc.CurrentSpeed, _pc.Crouched, _pc.CurrentSpeed > 5.5f);
            if (r <= 0f) return;
            _next = Time.time + interval;
            LastRadius = r;
            NoiseSystem.Emit(transform.position, r, NoiseKind.Footstep, gameObject);
        }
    }
}
