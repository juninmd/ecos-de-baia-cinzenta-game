using Ecos.Combat;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Vida volta sozinha só até o topo do bloco atual (5 blocos de 20%) depois de 6 s sem apanhar.
    /// Mantém o analgésico importante (estilo Max Payne) e perdoa o arranhão.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class SegmentedRegen : MonoBehaviour
    {
        [SerializeField] private int segments = 5;
        [SerializeField] private float delay = 6f;
        [SerializeField] private float perSecond = 0.04f;

        private Health _health;
        private float _lastHit = -99f;

        public int Segments => segments;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _health.Damaged += (_, __) => _lastHit = Time.time;
        }

        private void Update()
        {
            if (_health.IsDead) return;
            float cur = _health.Pool.Normalized;
            float next = SegmentRegen.Step(cur, segments, Time.time - _lastHit, delay, perSecond, Time.deltaTime);
            if (next > cur) _health.Pool.Set(next * _health.Pool.Max);
        }
    }
}
