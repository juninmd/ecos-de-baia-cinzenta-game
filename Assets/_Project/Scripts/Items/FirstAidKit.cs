using System;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Items
{
    /// <summary>
    /// Bolso de primeiros socorros do Gabo: C / ← toma um analgésico (cura aos poucos),
    /// B / → aplica um curativo (estanca o sangramento). Golpes pesados abrem um sangramento.
    /// As contas ficam em <see cref="FirstAid"/>; aqui só entram input, tempo e eventos.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class FirstAidKit : MonoBehaviour
    {
        [SerializeField] private int startPainkillers = 2;
        [SerializeField] private int startBandages = 1;
        [Tooltip("Dano de um único golpe a partir do qual o Gabo começa a sangrar.")]
        [SerializeField] private float bleedThreshold = 18f;

        private Health _health;
        private FirstAid _rules;

        public FirstAid Rules => _rules ??= new FirstAid(startPainkillers, startBandages);

        /// <summary>Item pego, usado ou recusado: o HUD mostra o aviso.</summary>
        public event Action<FirstAidItem, FirstAidResult> Changed;

        private void Awake()
        {
            _health = GetComponent<Health>();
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
            if (GameInput.PainkillerPressed()) Use(FirstAidItem.Painkiller);
            if (GameInput.BandagePressed()) Use(FirstAidItem.Bandage);
        }

        /// <summary>Usa um item do bolso. Público para o tour de prints e tutoriais.</summary>
        public FirstAidResult Use(FirstAidItem item)
        {
            var result = Rules.Use(item, _health.Pool);
            Report(item, result);
            return result;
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
            if (dealt >= bleedThreshold) Rules.StartBleeding();
        }

        private void OnRevived() => Rules.Clear();
    }
}
