using Ecos.Items;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Analgésicos, curativos, aviso de sangramento e de cura em andamento no HUD.</summary>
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

        private void DrawFirstAid()
        {
            if (firstAid == null) return;
            var rules = firstAid.Rules;

            // Empilhado acima do painel de munição: ao lado dele bateria na barra do chefe em telas estreitas.
            var panel = new Rect(Screen.width - 238f, Screen.height - 170f, 216f, 62f);
            HudTheme.Panel(panel, 0.62f);
            HudTheme.AccentTick(panel, rules.Bleeding ? HudTheme.Danger : HudTheme.Good);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, 196f, 14f), "PRIMEIROS SOCORROS", _tiny);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 22f, 196f, 26f),
                $"{rules.Painkillers:00} · {rules.Bandages:00}",
                HudTheme.Style(20, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(panel.x + 12f, panel.y + 47f, 200f, 12f), "[C] ANALGÉSICO · [B] CURATIVO", _tiny);

            if (_aidNotice != null && Time.unscaledTime < _aidNoticeUntil)
            {
                var note = new Rect(panel.x, panel.y - 30f, panel.width, 24f);
                HudTheme.Fill(note, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.8f));
                GUI.Label(note, _aidNotice, HudTheme.Style(11, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleCenter));
            }

            // Estado do corpo, logo abaixo do painel de vida: vermelho sangra, verde cura.
            var state = new Rect(22f, 122f, 332f, 22f);
            if (rules.Bleeding)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
                HudTheme.Fill(state, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.8f));
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, pulse);
                GUI.Label(state, "SANGRANDO · [B] CURATIVO",
                    HudTheme.Style(11, HudTheme.Danger, FontStyle.Bold, TextAnchor.MiddleCenter));
                GUI.color = old;
            }
            else if (rules.PendingHeal > 0f)
            {
                HudTheme.Fill(state, new Color(HudTheme.Ink.r, HudTheme.Ink.g, HudTheme.Ink.b, 0.8f));
                GUI.Label(state, "ANALGÉSICO AGINDO",
                    HudTheme.Style(11, HudTheme.Good, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }
    }
}
