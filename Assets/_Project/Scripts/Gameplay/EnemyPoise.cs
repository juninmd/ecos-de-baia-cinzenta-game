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
    /// Postura do capanga: golpes enchem, a guarda quebra e ele cambaleia, aberto para execução.
    /// Fica no inimigo junto do <see cref="Health"/> e do <see cref="Combatant"/>.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class EnemyPoise : MonoBehaviour
    {
        [SerializeField] private float maxPoise = 60f;
        [SerializeField] private float stunSeconds = 1.6f;

        private PoiseMeter _poise;
        private Combatant _combatant;
        private Health _health;

        public PoiseMeter Meter => _poise ??= new PoiseMeter(maxPoise) { StunSeconds = stunSeconds };
        public bool Broken => Meter.Broken;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _combatant = GetComponent<Combatant>();
            if (_combatant != null && _combatant.IsBoss) maxPoise *= 3f; // chefe aguenta mais
            _health.Damaged += (info, dealt) => Meter.Add(PoiseMeter.PoiseDamage(info.Kind, dealt));
            Meter.GuardBroken += OnBroken;
        }

        private void Update() => Meter.Tick(Time.deltaTime);

        private void OnBroken()
        {
            if (_health.IsDead) return;
            // Mesmo caminho do contra-ataque: o cérebro do capanga cambaleia e larga o golpe.
            _combatant?.Countered?.Invoke(PlayerRef.Controller != null ? PlayerRef.Controller.gameObject : null);
            SfxBank.Blocked();
            Ecos.UI.TutorialHints.Instance?.Once("execucao", "Guarda quebrada! Aperte E perto dele para executar.");
        }
    }
}
