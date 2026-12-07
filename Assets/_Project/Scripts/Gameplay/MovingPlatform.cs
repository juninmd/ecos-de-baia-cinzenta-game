using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Plataforma / elevador de carga: vai e volta entre dois pontos com pausa nas pontas.</summary>
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new(0f, 3f, 0f);
        [SerializeField] private float travelSeconds = 4f;
        [SerializeField] private float pauseSeconds = 2f;
        [SerializeField] private Ease ease = Ease.InOutSine;
        private Vector3 _start, _last;

        public void Configure(Vector3 move, float travel, float pause) { offset = move; travelSeconds = travel; pauseSeconds = pause; }

        private void Start() { _start = transform.position; _last = _start; }

        private void FixedUpdate()
        {
            float k = Easing.Evaluate(ease, Easing.PingPong(Time.time, travelSeconds, pauseSeconds));
            Vector3 next = _start + offset * k;
            Vector3 delta = next - _last;
            transform.position = next;
            _last = next;
            // Leva o Gabo junto se ele estiver em cima.
            var pc = PlayerRef.Controller;
            if (pc != null && pc.IsGrounded && Physics.Raycast(pc.transform.position, Vector3.down, out var hit, 1.4f)
                && hit.transform == transform)
            {
                var cc = pc.GetComponent<CharacterController>();
                if (cc != null && cc.enabled) cc.Move(delta);
            }
        }
    }
}
