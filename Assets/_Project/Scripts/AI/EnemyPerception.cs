using System.Collections.Generic;
using Ecos.Combat;
using Ecos.Player;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Olhos e ouvidos de um capanga furtivo: cone de visão com linha de visada, luz e postura,
    /// audição pelo <see cref="NoiseSystem"/>, medidor de suspeita e alerta em grupo (esquadrão).
    /// Opcional: capanga sem este componente continua com o raio de aggro fixo do <see cref="EnemyBrain"/>.
    /// </summary>
    public class EnemyPerception : MonoBehaviour
    {
        /// <summary>Corpos de capangas caídos (visíveis a quem patrulha).</summary>
        public static readonly List<Transform> Bodies = new();

        [SerializeField] private float fov = 110f;
        [SerializeField] private float range = 14f;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float alertShareRadius = 15f;
        [SerializeField] private string squadId = "";
        [SerializeField] private LayerMask occluders = ~0;

        private readonly AwarenessMeter _meter = new();
        private Transform _player;
        private PlayerController _pc;
        private Health _health;
        private float _heard;
        private readonly HashSet<Transform> _seenBodies = new();

        public AwarenessMeter Meter => _meter;
        public Awareness State => _meter.State;
        public bool Aware => _meter.State == Awareness.Alerted;
        public float Visibility { get; private set; }
        /// <summary>Ponto que chamou atenção (barulho ou onde o Gabo foi visto).</summary>
        public Vector3 PointOfInterest { get; private set; }
        public bool HasPointOfInterest { get; private set; }
        public SquadTactics Squad { get; private set; }
        public float Fov => fov;
        public float Range => range;

        public void Configure(float fieldOfView, float sightRange, string squad)
        {
            fov = fieldOfView;
            range = sightRange;
            squadId = squad;
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (_health != null)
            {
                _health.Damaged += (info, _) => { _meter.ForceAlert(); ShareAlert(); };
                _health.Died += () => { if (!Bodies.Contains(transform)) Bodies.Add(transform); };
                _health.Revived += () => Bodies.Remove(transform);
            }
            if (!string.IsNullOrEmpty(squadId)) { Squad = SquadRegistry.Get(squadId); Squad.Join(this); }
        }

        private void OnEnable() => NoiseSystem.Emitted += OnNoise;
        private void OnDisable() => NoiseSystem.Emitted -= OnNoise;

        private void OnDestroy()
        {
            Squad?.Leave(this);
            Bodies.Remove(transform);
        }

        private void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p == null) return;
            _pc = p.GetComponentInParent<PlayerController>();
            _player = _pc != null ? _pc.transform : p.transform;
        }

        private void Update()
        {
            if (_health != null && _health.IsDead) return;
            Visibility = ComputeVisibility();
            if (Visibility > 0f) { PointOfInterest = _player.position; HasPointOfInterest = true; }
            _meter.Tick(Visibility, _heard, Time.deltaTime);
            _heard = Mathf.MoveTowards(_heard, 0f, Time.deltaTime * 2f);

            if (Aware && Visibility > 0f) ShareAlert();
            if (!Aware && Squad != null && Squad.Alerted && Squad.TryLastSeen(out float x, out float y, out float z)
                && (new Vector3(x, y, z) - transform.position).sqrMagnitude < alertShareRadius * alertShareRadius)
            {
                PointOfInterest = new Vector3(x, y, z);
                HasPointOfInterest = true;
                _meter.ForceAlert();
            }
            if (!Aware) CheckBodies();
        }

        private Vector3 Eye => transform.position + Vector3.up * (eyeHeight - 1f); // pivô no meio do corpo

        private float ComputeVisibility()
        {
            if (_player == null) return 0f;
            Vector3 target = _player.position + Vector3.up * (_pc != null && _pc.Crouched ? 0.1f : 0.6f);
            Vector3 to = target - Eye;
            float dist = to.magnitude;
            float angle = Vector3.Angle(transform.forward, to);
            float light = LightLevel.At(target);
            // Lanterna acesa denuncia: o facho é visto de longe mesmo no breu.
            var torch = Ecos.Gameplay.PlayerRef.Get<Ecos.Gameplay.Flashlight>();
            if (torch != null && torch.On) light = Mathf.Max(light, 0.85f);
            bool crouched = _pc != null && _pc.Crouched;
            float v = PerceptionMath.Visibility(angle, dist, fov, range, light, crouched);
            if (v <= 0f) return 0f;
            if (Physics.Raycast(Eye, to / dist, out var hit, dist, occluders, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(_player) && hit.transform != _player)
                return 0f;
            return v;
        }

        private void CheckBodies()
        {
            foreach (var b in Bodies)
            {
                if (b == null || b == transform || _seenBodies.Contains(b)) continue;
                Vector3 to = b.position - Eye;
                if (to.magnitude > range || Vector3.Angle(transform.forward, to) > fov * 0.5f) continue;
                if (Physics.Linecast(Eye, b.position + Vector3.up * 0.3f, out var hit, occluders, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(b)) continue;
                _seenBodies.Add(b);
                PointOfInterest = b.position;
                HasPointOfInterest = true;
                _meter.StartSearch();
                return;
            }
        }

        private void OnNoise(Vector3 pos, float radius, NoiseKind kind, GameObject source)
        {
            if (_health != null && _health.IsDead) return;
            if (source == gameObject) return;
            int walls = Physics.Linecast(Eye, pos + Vector3.up * 0.5f, occluders, QueryTriggerInteraction.Ignore) ? 1 : 0;
            float v = PerceptionMath.HeardLoudness(radius, Vector3.Distance(transform.position, pos), walls);
            if (v <= 0f) return;
            if (kind is NoiseKind.Gunshot or NoiseKind.Explosion) { _meter.ForceAlert(); ShareAlert(); }
            _heard = Mathf.Max(_heard, v);
            PointOfInterest = pos;
            HasPointOfInterest = true;
        }

        /// <summary>Esquece o ponto de interesse (chegou lá e não achou nada).</summary>
        public void ClearPointOfInterest() => HasPointOfInterest = false;

        private void ShareAlert()
        {
            if (_player == null) return;
            Squad?.ReportSighting(_player.position.x, _player.position.y, _player.position.z, Time.time);
            // Sem esquadrão: grita para quem estiver perto.
            if (Squad != null) return;
            foreach (var c in Combatant.All)
            {
                if (c == null || c.gameObject == gameObject) continue;
                if ((c.transform.position - transform.position).sqrMagnitude > alertShareRadius * alertShareRadius) continue;
                if (c.TryGetComponent(out EnemyPerception other) && !other.Aware)
                {
                    other.PointOfInterest = _player.position;
                    other.HasPointOfInterest = true;
                    other._meter.ForceAlert();
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Aware ? Color.red : State == Awareness.Unaware ? Color.green : Color.yellow;
            Vector3 l = Quaternion.Euler(0f, -fov * 0.5f, 0f) * transform.forward;
            Vector3 r = Quaternion.Euler(0f, fov * 0.5f, 0f) * transform.forward;
            Gizmos.DrawLine(Eye, Eye + l * range);
            Gizmos.DrawLine(Eye, Eye + r * range);
        }
    }

    /// <summary>Esquadrões por nome (todos os capangas com o mesmo id dividem a memória).</summary>
    public static class SquadRegistry
    {
        private static readonly Dictionary<string, SquadTactics> Squads = new();

        public static SquadTactics Get(string id)
        {
            if (!Squads.TryGetValue(id, out var s)) Squads[id] = s = new SquadTactics();
            return s;
        }

        public static void Clear() => Squads.Clear();

        // Sem recarregar o domínio (Enter Play Mode rápido) as listas estáticas sobreviviam ao Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Squads.Clear();
            EnemyPerception.Bodies.Clear();
        }
    }
}
