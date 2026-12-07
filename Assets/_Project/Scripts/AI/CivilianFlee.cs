using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Civil assustado: ouve tiro ou explosão perto e corre para longe por alguns segundos.
    /// Funciona com ou sem CharacterController (NPC de cena costuma não ter).
    /// </summary>
    public class CivilianFlee : MonoBehaviour
    {
        [SerializeField] private float panicSeconds = 6f;
        [SerializeField] private float runSpeed = 3.2f;
        [SerializeField] private float hearRadiusScale = 1f;

        private CharacterController _cc;
        private AnimatorBridge _anim;
        private Vector3 _from;
        private float _panicUntil;

        public bool Panicking => Time.time < _panicUntil;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
        }

        private void OnEnable() => NoiseSystem.Emitted += OnNoise;
        private void OnDisable() => NoiseSystem.Emitted -= OnNoise;

        private void OnNoise(Vector3 pos, float radius, NoiseKind kind, GameObject source)
        {
            if (kind is not (NoiseKind.Gunshot or NoiseKind.Explosion)) return;
            if (Vector3.Distance(pos, transform.position) > radius * hearRadiusScale) return;
            _from = pos;
            _panicUntil = Time.time + panicSeconds;
        }

        private void Update()
        {
            if (!Panicking) { _anim.Float("Speed", 0f); return; }
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;
            Vector3 away = transform.position - _from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            away.Normalize();
            // Não corre contra a parede: tenta 45° para os lados se a frente estiver bloqueada.
            if (Physics.Raycast(transform.position + Vector3.up, away, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                away = Quaternion.Euler(0f, 60f, 0f) * away;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(away), 360f * Time.deltaTime);
            Vector3 step = transform.forward * runSpeed * Time.deltaTime;
            if (_cc != null && _cc.enabled) _cc.Move(step + Vector3.down * 0.1f);
            else transform.position += step;
            _anim.Float("Speed", runSpeed);
        }
    }
}
