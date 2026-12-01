using Ecos.Items;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Analgésicos e curativos: avisos de item. Contadores e estado do corpo ficam em DrawVitals.</summary>
    public partial class PrototypeHud
    {
        [SerializeField] private FirstAidKit firstAid;

        private string _aidNotice;
        private float _aidNoticeUntil;

        public void ConfigureFirstAid(FirstAidKit kit) => firstAid = kit;

        private void OnFirstAid(FirstAidItem item, FirstAidResult result)
        {
            bool pills = item == FirstAidItem.Painkiller;
            string name = pills ? "ANALGÉSICO" : "CURATIVO";
            _aidNotice = result switch
            {
                FirstAidResult.Collected => $"+ {name}",
                FirstAidResult.Used => pills ? "ANALGÉSICO · A DOR VAI CEDENDO" : "CURATIVO · SANGRAMENTO ESTANCADO",
                FirstAidResult.Full => $"BOLSO CHEIO · {name}",
                FirstAidResult.Empty => $"SEM {name}",
                _ => "NÃO PRECISA AGORA",
            };
            _aidNoticeUntil = Time.unscaledTime + 2.2f;
        }

        /// <summary>Aviso curto de item (pegou, usou, bolso cheio) logo acima da vida.</summary>
        private void DrawAidNotice(float x, float y)
        {
            if (_aidNotice == null || Time.unscaledTime >= _aidNoticeUntil) return;
            float alpha = Mathf.Clamp01((_aidNoticeUntil - Time.unscaledTime) / 0.4f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudTheme.Text(new Rect(x, y, 360f, 20f), _aidNotice, HudTheme.Style(14, HudTheme.Paper, FontStyle.Bold));
            GUI.color = old;
        }
    }
}
