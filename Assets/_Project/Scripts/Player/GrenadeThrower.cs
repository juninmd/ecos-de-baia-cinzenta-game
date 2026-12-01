using System;
using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Granada na mão do Gabo: G (ou segurar LB + RB) joga na direção da mira, com arremesso
    /// balístico de verdade. Reusa <see cref="Grenade"/> e <see cref="GrenadeMath"/> — o mesmo
    /// estouro de pressão que tira o capanga de trás do caixote, agora do outro lado.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class GrenadeThrower : MonoBehaviour
    {
        [SerializeField] private int startGrenades = 2;
        [SerializeField] private int maxGrenades = 3;
        [SerializeField] private float cooldown = 5f;
        [SerializeField] private float flightSeconds = 0.9f;
        [SerializeField] private float fuseSeconds = 2.2f;
        [SerializeField] private float maxRange = 15f;

        private Health _health;
        private float _nextThrowAt;

        public int Grenades { get; private set; }
        public bool CanThrow => Grenades > 0 && Time.time >= _nextThrowAt;
        public float CooldownLeft => Mathf.Max(0f, _nextThrowAt - Time.time);
        public float Cooldown => cooldown;

        /// <summary>Mudou a quantidade (pegou, jogou): o HUD pisca.</summary>
        public event Action<int> Changed;

        private void Awake()
        {
            _health = GetComponent<Health>();
            Grenades = Mathf.Clamp(startGrenades, 0, maxGrenades);
        }

        private void Update()
        {
            var manager = GameManager.Instance;
            if (manager != null && !manager.CanPlayerMove) return;
            if (_health != null && _health.IsDead) return;
            if (GameInput.GrenadePressed()) Throw();
        }

        /// <summary>Guarda granadas achadas no cenário; devolve se entrou alguma.</summary>
        public bool AddGrenades(int amount)
        {
            int before = Grenades;
            Grenades = Mathf.Clamp(Grenades + Mathf.Max(0, amount), 0, maxGrenades);
            if (Grenades == before) return false;
            Changed?.Invoke(Grenades);
            return true;
        }

        /// <summary>Joga na direção da câmera (mira), até <see cref="maxRange"/>.</summary>
        public bool Throw()
        {
            if (!CanThrow) return false;
            Transform view = Camera.main != null ? Camera.main.transform : transform;
            Vector3 target = view.position + view.forward * maxRange;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, maxRange, ~0, QueryTriggerInteraction.Ignore))
                target = hit.point;
            return ThrowAt(target);
        }

        /// <summary>Joga em um ponto (input, tour e testes de leitura). Gasta a granada e entra em recarga.</summary>
        public bool ThrowAt(Vector3 target)
        {
            if (Grenades <= 0) return false;
            Grenades--;
            _nextThrowAt = Time.time + cooldown;

            Vector3 from = transform.position + Vector3.up * 1.4f + transform.forward * 0.3f;
            target = GrenadeMath.ClampTarget(from, target, maxRange);
            Grenade.ThrowAt(from, target, flightSeconds, fuseSeconds, gameObject, Team.Player);
            Changed?.Invoke(Grenades);
            return true;
        }
    }
}
