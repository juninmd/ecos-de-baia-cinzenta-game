using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Patrulha do capanga enquanto ele não sabe do Gabo: anda entre pontos, para e olha em volta;
    /// desconfiado, vira para o barulho; procurando, vasculha em espiral o último ponto suspeito.
    /// Quando a <see cref="EnemyPerception"/> dá alerta, o <see cref="EnemyBrain"/> assume a luta.
    /// </summary>
    [RequireComponent(typeof(EnemyPerception))]
    public class EnemyPatrol : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [SerializeField] private PatrolMode mode = PatrolMode.PingPong;
        [SerializeField] private float walkSpeed = 1.4f;
        [SerializeField] private float searchSpeed = 2.2f;
        [SerializeField] private float waitAtPoint = 2f;
        [SerializeField] private float turnSpeed = 240f;

        private EnemyPerception _perception;
        private EnemyBrain _brain;
        private CharacterController _cc;
        private AnimatorBridge _anim;
        private PatrolRoute _route;
        private float _waitLeft;
        private (float x, float z)[] _search;
        private int _searchIndex;
        private Awareness _lastState;

        public void Configure(Transform[] points, PatrolMode patrolMode)
        {
            waypoints = points;
            mode = patrolMode;
            _route = new PatrolRoute(points.Length, patrolMode);
        }

        private void Awake()
        {
            _perception = GetComponent<EnemyPerception>();
            _brain = GetComponent<EnemyBrain>();
            _cc = GetComponent<CharacterController>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _route ??= new PatrolRoute(waypoints.Length, mode);
        }

        private void Update()
        {
            if (_brain != null && _brain.Current != EnemyBrain.State.Idle) return;
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            if (_perception.Aware) return;

            var state = _perception.State;
            if (state != _lastState && state == Awareness.Searching && _perception.HasPointOfInterest)
            {
                var p = _perception.PointOfInterest;
                _search = TacticsMath.SearchPoints(p.x, p.z, transform.eulerAngles.y, 5, 4f);
                _searchIndex = -1; // primeiro vai ao ponto em si
            }
            _lastState = state;

            switch (state)
            {
                case Awareness.Suspicious:
                    _anim.Float("Speed", 0f);
                    if (_perception.HasPointOfInterest) Face(_perception.PointOfInterest);
                    break;
                case Awareness.Searching:
                    Search();
                    break;
                default:
                    Patrol();
                    break;
            }
        }

        private void Patrol()
        {
            if (waypoints.Length == 0) { _anim.Float("Speed", 0f); return; }
            if (_waitLeft > 0f) { _waitLeft -= Time.deltaTime; _anim.Float("Speed", 0f); return; }
            var target = waypoints[_route.Index];
            if (target == null) { _route.Advance(); return; }
            if (MoveTo(target.position, walkSpeed)) { _waitLeft = waitAtPoint; _route.Advance(); }
        }

        private void Search()
        {
            if (_search == null) { Patrol(); return; }
            Vector3 goal;
            if (_searchIndex < 0) goal = _perception.PointOfInterest;
            else if (_searchIndex < _search.Length) goal = new Vector3(_search[_searchIndex].x, transform.position.y, _search[_searchIndex].z);
            else { _anim.Float("Speed", 0f); return; }
            if (MoveTo(goal, searchSpeed))
            {
                _searchIndex++;
                if (_searchIndex == 0) _perception.ClearPointOfInterest();
            }
        }

        /// <summary>Anda até o ponto; devolve verdadeiro ao chegar.</summary>
        private bool MoveTo(Vector3 goal, float speed)
        {
            Vector3 to = goal - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.5f) { _anim.Float("Speed", 0f); return true; }
            Face(goal);
            Vector3 step = transform.forward * speed;
            if (_cc != null && _cc.enabled) _cc.Move(step * Time.deltaTime);
            else transform.position += step * Time.deltaTime;
            _anim.Float("Speed", speed);
            return false;
        }

        private void Face(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            var rot = Quaternion.LookRotation(d);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f);
            for (int i = 0; i + 1 < waypoints.Length; i++)
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }
    }
}
