using UnityEngine;

namespace Ecos.Chapter
{
    /// <summary>
    /// Portão que o roteiro abre e fecha: só sobe quando a etapa anterior acabou e desce atrás do jogador.
    /// É o que mantém o capítulo num caminho só.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ChapterGate : MonoBehaviour
    {
        [SerializeField] private float lift = 3.3f;
        [SerializeField] private float speed = 2.2f;

        private Rigidbody _body;
        private Vector3 _closed;
        private bool _open;

        public void Configure(float liftMeters) => lift = liftMeters;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _closed = transform.position;
        }

        public void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            Ecos.Effects.SynthBank.PlayAt(Ecos.Effects.SynthSound.MetalGroan, _closed, 0.7f);
        }

        private void FixedUpdate()
        {
            Vector3 goal = _open ? _closed + Vector3.up * lift : _closed;
            if ((_body.position - goal).sqrMagnitude < 1e-6f) return;
            _body.MovePosition(Vector3.MoveTowards(_body.position, goal, speed * Time.fixedDeltaTime));
        }
    }
}
