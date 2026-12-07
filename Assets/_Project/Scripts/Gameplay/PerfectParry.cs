using System.Collections;
using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Defesa perfeita: apertar Q / LB até 0,18 s antes do golpe anula o dano, quebra boa parte da
    /// postura do atacante e dá um respiro de câmera lenta. Encadeia no modificador de dano que o
    /// <see cref="MeleeCombat"/> já usa (não substitui a defesa comum).
    /// </summary>
    public class PerfectParry : MonoBehaviour
    {
        [SerializeField] private float window = ParryRules.DefaultWindow;
        [SerializeField] private float poiseOnParry = 45f;

        private Health _health;
        private MeleeCombat _melee;
        private float _blockPressedAt = -99f;
        private bool _wasBlocking;

        public int Count { get; private set; }

        private IEnumerator Start()
        {
            _health = GetComponent<Health>();
            _melee = GetComponent<MeleeCombat>();
            yield return null; // depois do MeleeCombat instalar o modificador dele
            var previous = _health.Modifier;
            _health.Modifier = info =>
            {
                bool meleeHit = info.Kind is AttackKind.Light or AttackKind.Counter or AttackKind.Heavy;
                bool perfect = meleeHit && _melee != null && _melee.Blocking
                               && ParryRules.IsPerfect(Time.time - _blockPressedAt, window);
                if (perfect) { OnParry(info); return 0f; }
                return previous != null ? previous(info) : info.Amount;
            };
        }

        private void Update()
        {
            bool blocking = _melee != null && _melee.Blocking;
            if (blocking && !_wasBlocking) _blockPressedAt = Time.time;
            _wasBlocking = blocking;
        }

        private void OnParry(DamageInfo info)
        {
            Count++;
            SfxBank.Blocked();
            if (TimeController.Instance != null) TimeController.Instance.HitStop(0.1f, 0.2f);
            if (info.Source != null && info.Source.TryGetComponent(out EnemyPoise poise)) poise.Meter.Add(poiseOnParry);
            EventBus<ParryLanded>.Publish(default);
            Ecos.UI.TutorialHints.Instance?.Once("parry", "Defesa perfeita! Defender na hora certa desequilibra o capanga.");
        }
    }
}
