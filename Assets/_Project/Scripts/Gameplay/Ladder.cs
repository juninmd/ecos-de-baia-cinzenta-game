using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Escada de mão: E sobe ou desce até a outra ponta, com o controle travado no caminho.</summary>
    public class Ladder : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform bottom, top;
        [SerializeField] private float climbSpeed = 2.2f;
        private bool _busy;

        public void Configure(Transform bottomPoint, Transform topPoint) { bottom = bottomPoint; top = topPoint; }

        public string Prompt => IsNearTop ? "Descer escada" : "Subir escada";
        public bool CanInteract => !_busy && bottom != null && top != null;

        private bool IsNearTop
        {
            get
            {
                var p = PlayerRef.Transform;
                return p != null && top != null && bottom != null
                    && Vector3.Distance(p.position, top.position) < Vector3.Distance(p.position, bottom.position);
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            StartCoroutine(Climb(IsNearTop ? top.position : bottom.position, IsNearTop ? bottom.position : top.position));
        }

        private IEnumerator Climb(Vector3 from, Vector3 to)
        {
            var pc = PlayerRef.Controller;
            if (pc == null) yield break;
            _busy = true;
            var cc = pc.GetComponent<CharacterController>();
            pc.MovementLocked = true;
            if (cc != null) cc.enabled = false;
            float dur = Vector3.Distance(from, to) / Mathf.Max(0.1f, climbSpeed);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                pc.transform.position = Vector3.Lerp(from, to, Easing.Evaluate(Ease.InOutSine, t / dur)) + Vector3.up;
                yield return null;
            }
            pc.transform.position = to + Vector3.up;
            if (cc != null) cc.enabled = true;
            pc.MovementLocked = false;
            _busy = false;
        }
    }
}
