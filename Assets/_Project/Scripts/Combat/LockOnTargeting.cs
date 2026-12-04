using Ecos.Core;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Trava a câmera e o Gabo no inimigo mais próximo do centro da tela.
    /// Botão do meio / R3 liga e desliga. Solta sozinho se o alvo morrer ou se afastar.
    /// </summary>
    public class LockOnTargeting : MonoBehaviour
    {
        [SerializeField] private float maxDistance = 15f;
        [SerializeField] private Transform viewSource;

        public Combatant Current { get; private set; }

        private void Start()
        {
            if (viewSource == null && Camera.main != null) viewSource = Camera.main.transform;
        }

        private void Update()
        {
            if (Current != null && (!Current.Alive || Distance(Current) > maxDistance * 1.3f))
                Current = null;

            bool canAct = GameManager.Instance == null || GameManager.Instance.CanPlayerMove;
            if (canAct && GameInput.LockOnPressed())
                Current = Current != null ? null : FindBest();
        }

        /// <summary>Alvo para golpes automáticos: o travado ou o mais próximo à frente.</summary>
        public Combatant BestAttackTarget(float range)
        {
            if (Current != null && Distance(Current) <= range) return Current;
            Combatant best = null;
            float bestScore = float.MaxValue;
            foreach (var c in Combatant.All)
            {
                if (!c.Alive) continue;
                Vector3 to = c.transform.position - transform.position;
                to.y = 0f;
                float d = to.magnitude;
                if (d > range) continue;
                float angle = Vector3.Angle(transform.forward, to);
                float score = d + angle * 0.03f;
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private Combatant FindBest()
        {
            Transform view = viewSource != null ? viewSource : transform;
            // Do peito do Gabo (dentro da cápsula dele, que o Linecast ignora): travar inimigo do
            // outro lado da parede prendia a câmera na parede e tirava o controle do mouse.
            Vector3 chest = transform.position + Vector3.up * 1.2f;
            Combatant best = null;
            float bestScore = float.MaxValue;
            foreach (var c in Combatant.All)
            {
                if (!c.Alive) continue;
                float d = Distance(c);
                if (d > maxDistance) continue;
                float angle = Vector3.Angle(view.forward, c.AimPoint - view.position);
                if (angle > 70f) continue;
                if (!Ballistics.LineOfSight(chest, c.AimPoint, c.Health.Team)) continue;
                float score = angle + d * 2f;
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private float Distance(Combatant c) => Vector3.Distance(transform.position, c.transform.position);
    }
}
