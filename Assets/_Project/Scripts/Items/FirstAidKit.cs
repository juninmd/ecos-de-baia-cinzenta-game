using System;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Items
{
    /// <summary>
    /// Bolso de primeiros socorros do Gabo: C / ← toma um analgésico (cura aos poucos),
    /// B / → aplica um curativo (estanca o sangramento). Golpes fortes abrem um sangramento.
    /// As contas ficam em <see cref="FirstAid"/>; aqui só entram input, tempo e eventos.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class FirstAidKit : MonoBehaviour
    {
        [SerializeField] private int startPainkillers = 2;
        [SerializeField] private int startBandages = 1;

        private Health _health;
        private FirstAid _rules;
        private LastStand _lastStand;

        public FirstAid Rules => _rules ??= new FirstAid(startPainkillers, startBandages);

        /// <summary>Item pego, usado ou recusado: o HUD mostra o aviso.</summary>
        public event Action<FirstAidItem, FirstAidResult> Changed;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _lastStand = GetComponent<LastStand>();
            _health.Damaged += OnDamaged;
            _health.Revived += OnRevived;
        }

        private void OnDestroy()
        {
            if (_health == null) return;
            _health.Damaged -= OnDamaged;
            _health.Revived -= OnRevived;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.WorldFrozen) return; // pausa e cutscene não sangram nem curam
            Rules.Tick(_health.Pool, Time.deltaTime);

            if (gm != null && !gm.CanPlayerMove) return;
            // No chão do Último Recurso quem paga o analgésico é o Resolve: usar aqui gastava a
            // pílula e a janela ainda cobrava outra, matando o jogador que tinha sobrevivido.
            if (_lastStand != null && _lastStand.Down) return;
            if (GameInput.PainkillerPressed()) Use(FirstAidItem.Painkiller);
            if (GameInput.BandagePressed()) Use(FirstAidItem.Bandage);
        }

        private void Use(FirstAidItem item) => Report(item, Rules.Use(item, _health.Pool));

        /// <summary>
        /// Gasta um analgésico sem passar pelo <see cref="FirstAid.Use"/>: quem chama já sabe
        /// quanto vai devolver de vida (o Último Recurso).
        /// </summary>
        public bool SpendPainkiller()
        {
            bool spent = Rules.TrySpendPainkiller();
            if (spent) Report(FirstAidItem.Painkiller, FirstAidResult.Used);
            return spent;
        }

        /// <summary>Guarda itens pegos no cenário; devolve quantos couberam.</summary>
        public int Collect(FirstAidItem item, int amount)
        {
            int taken = Rules.Add(item, amount);
            Report(item, taken > 0 ? FirstAidResult.Collected : FirstAidResult.Full);
            return taken;
        }

        private void Report(FirstAidItem item, FirstAidResult result)
        {
            if (result is FirstAidResult.Used or FirstAidResult.Collected) SfxBank.Ui();
            Changed?.Invoke(item, result);
        }

        private void OnDamaged(DamageInfo info, float dealt)
        {
            if (FirstAid.CausesBleeding(info.Kind, dealt)) Rules.StartBleeding();
        }

        private void OnRevived() => Rules.Clear();
    }
}
