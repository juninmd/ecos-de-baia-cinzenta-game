using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Respingo nos pés: a cada passada, onda e gotas na poça, ou um borrifo baixo no asfalto
    /// molhado; aterrissar solta um respingo grande. Só visual (o som do Gabo é do PlayerFootsteps).
    /// Mede a velocidade pela própria posição, então serve para o Gabo, capangas e chefe.
    /// </summary>
    public class FootstepFx : MonoBehaviour
    {
        [SerializeField] private float strideLength = 1.05f;
        [SerializeField] private bool playSound;

        private CharacterController _cc;
        private Vector3 _last;
        private float _walked;
        private float _airTime;
        private bool _leftFoot;

        public void Configure(bool sound) => playSound = sound;

        private void Awake() => _cc = GetComponent<CharacterController>();
        private void OnEnable() => _last = transform.position;

        /// <summary>Altura dos pés: o pivô dos personagens fica no meio da cápsula.</summary>
        private float FeetY => _cc != null && _cc.enabled ? _cc.bounds.min.y : transform.position.y;

        private void Update()
        {
            if (SurfaceImpacts.Instance == null || Time.deltaTime <= 0f) return;
            Vector3 pos = transform.position;
            Vector3 delta = pos - _last;
            _last = pos;

            if (_cc != null && !_cc.enabled) return; // ragdoll/caído: sem passo
            Vector3 feet = new(pos.x, FeetY, pos.z);
            bool grounded = _cc != null
                ? _cc.isGrounded || Physics.Raycast(feet + Vector3.up * 0.2f, Vector3.down, 0.35f, ~0, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, 0.55f, ~0, QueryTriggerInteraction.Ignore);
            if (!grounded) { _airTime += Time.deltaTime; return; }
            if (_airTime > 0.35f) Land(feet, Mathf.Clamp(_airTime, 0.4f, 1.5f));
            _airTime = 0f;

            float speed = new Vector2(delta.x, delta.z).magnitude / Time.deltaTime;
            if (speed < 0.4f || speed > 15f) { _walked = 0f; return; }
            _walked += speed * Time.deltaTime;
            float stride = strideLength * Mathf.Lerp(0.9f, 1.4f, Mathf.InverseLerp(1.5f, 6f, speed));
            if (_walked < stride) return;
            _walked = 0f;
            Step(feet, speed);
        }

        private void Step(Vector3 pos, float speed)
        {
            _leftFoot = !_leftFoot;
            Vector3 side = transform.right * (_leftFoot ? -0.12f : 0.12f);
            Vector3 foot = pos + side + Vector3.up * 0.02f;
            float power = Mathf.Lerp(0.35f, 0.9f, Mathf.InverseLerp(1f, 6f, speed));
            if (PuddleRegistry.Contains(foot))
            {
                SurfaceImpacts.Instance.Splash(foot, power);
            }
            else
            {
                // Asfalto molhado: borrifo pequeno, sem onda.
                SurfaceImpacts.Instance.Ripple(foot, 0.06f * power);
                if (playSound) SynthBank.PlayAt(SynthSound.WaterDrip, foot, 0.08f * power, 0.2f, 10f);
            }
        }

        private void Land(Vector3 pos, float power)
        {
            if (PuddleRegistry.Contains(pos)) SurfaceImpacts.Instance.Splash(pos, 1.2f * power);
            else SurfaceImpacts.Instance.DustPuff(pos, 0.5f * power, new Color(0.45f, 0.47f, 0.5f, 0.35f));
        }
    }
}
