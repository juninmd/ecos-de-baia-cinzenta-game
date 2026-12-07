using Ecos.Combat;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Câmera de segurança: varre de um lado para o outro; vendo o Gabo por tempo suficiente,
    /// dispara o alarme do esquadrão (todo capanga com o mesmo id fica alerta e sabe onde ele está).
    /// Dá para destruir com um tiro (tem <see cref="Health"/>).
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        [SerializeField] private string squadId = "galpao";
        [SerializeField] private float sweepDegrees = 70f;
        [SerializeField] private float sweepSeconds = 5f;
        [SerializeField] private float fov = 50f;
        [SerializeField] private float range = 16f;
        [SerializeField] private Light lamp;

        private readonly AwarenessMeter _meter = new() { FillRate = 0.9f, DecayRate = 0.35f };
        private Quaternion _base;
        private Health _health;
        private Transform _player;

        public bool Triggered { get; private set; }
        public AwarenessMeter Meter => _meter;

        public void Configure(string squad, Light statusLamp) { squadId = squad; lamp = statusLamp; }

        private void Start()
        {
            _base = transform.localRotation;
            _health = GetComponent<Health>();
            var p = GameObject.FindWithTag("Player");
            if (p != null) _player = p.transform.root;
        }

        private void Update()
        {
            if (_health != null && _health.IsDead) { if (lamp) lamp.enabled = false; return; }
            float k = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.5f, sweepSeconds));
            transform.localRotation = _base * Quaternion.Euler(0f, k * sweepDegrees * 0.5f, 0f);

            float v = 0f;
            if (_player != null)
            {
                Vector3 target = _player.position + Vector3.up * 0.5f;
                Vector3 to = target - transform.position;
                v = PerceptionMath.Visibility(Vector3.Angle(transform.forward, to), to.magnitude, fov, range, LightLevel.At(target), false);
                if (v > 0f && Physics.Raycast(transform.position, to.normalized, out var hit, to.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(_player)) v = 0f;
            }
            _meter.Tick(v, 0f, Time.deltaTime);
            if (lamp) lamp.color = _meter.State == Awareness.Alerted ? Color.red : _meter.Value > 0.3f ? new Color(1f, 0.7f, 0.1f) : Color.green;
            if (_meter.State == Awareness.Alerted && !Triggered)
            {
                Triggered = true;
                SquadRegistry.Get(squadId).ReportSighting(_player.position.x, _player.position.y, _player.position.z, Time.time);
                NoiseSystem.Emit(transform.position, 20f, NoiseKind.Voice, gameObject);
            }
            if (_meter.State == Awareness.Unaware) Triggered = false;
        }
    }
}
