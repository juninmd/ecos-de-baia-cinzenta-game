using Ecos.Combat;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Recado curto das armas acima da munição (modo de tiro, arma emperrada, skin nova, arma achada)
    /// e o cartão da inspeção (Y): nome, skin, desgaste, baixas e estado da arma.
    /// Desenha na mesma tela virtual de 1080 do HUD (<see cref="HudTheme"/>).
    /// </summary>
    public class WeaponToast : MonoBehaviour
    {
        private const float Seconds = 2.2f;

        private Arsenal _arsenal;
        private WeaponVisuals _visuals;
        private MeleeWeaponHolder _melee;
        private string _text;
        private float _until;
        private GUIStyle _style, _small;

        private void Awake()
        {
            _arsenal = GetComponent<Arsenal>();
            _visuals = GetComponent<WeaponVisuals>();
            _melee = GetComponent<MeleeWeaponHolder>();
        }

        private void OnEnable()
        {
            if (_arsenal != null) _arsenal.Notice += Show;
            if (_arsenal != null) _arsenal.WeaponChanged += OnChanged;
            if (_melee != null) _melee.Notice += Show;
        }

        private void OnDisable()
        {
            if (_arsenal != null) _arsenal.Notice -= Show;
            if (_arsenal != null) _arsenal.WeaponChanged -= OnChanged;
            if (_melee != null) _melee.Notice -= Show;
        }

        private void Start()
        {
            if (_melee != null) return;
            _melee = GetComponent<MeleeWeaponHolder>();
            if (_melee != null) _melee.Notice += Show;
        }

        private void OnChanged(WeaponData w)
        {
            if (w != null) Show($"{w.displayName} · {FireModeMath.Label(_arsenal.CurrentMode)}");
        }

        public void Show(string text)
        {
            _text = text;
            _until = Time.unscaledTime + Seconds;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var state = Ecos.Core.GameManager.Instance != null ? Ecos.Core.GameManager.Instance.State : Ecos.Core.GameState.Exploring;
            if (state != Ecos.Core.GameState.Exploring) return;

            bool inspecting = _visuals != null && _visuals.Inspecting && _arsenal != null && _arsenal.Current != null;
            if (!inspecting && (string.IsNullOrEmpty(_text) || Time.unscaledTime > _until)) return;

            HudTheme.BeginScaled();
            try
            {
                _style ??= HudTheme.Style(20, HudTheme.Paper, FontStyle.Bold, TextAnchor.MiddleRight);
                _small ??= HudTheme.Style(15, HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleRight);
                float right = HudTheme.W - 48f, bottom = HudTheme.H - 150f;

                if (inspecting)
                {
                    var w = _arsenal.Current;
                    var skin = WeaponSkinStore.Skin(w.Id);
                    float wear = WeaponSkinStore.Wear(w.Id, skin);
                    HudTheme.Text(new Rect(right - 520f, bottom - 110f, 520f, 26f), w.displayName, _style);
                    HudTheme.Text(new Rect(right - 520f, bottom - 84f, 520f, 22f),
                        $"{skin.DisplayName} · {SkinMath.WearTier(wear)} ({wear:0.00})", _small);
                    HudTheme.Text(new Rect(right - 520f, bottom - 62f, 520f, 22f),
                        $"Baixas: {WeaponSkinStore.Kills(w.Id)} · Estado: {_arsenal.Condition * 100f:0}% · {FireModeMath.Label(_arsenal.CurrentMode)}", _small);
                    HudTheme.Text(new Rect(right - 520f, bottom - 40f, 520f, 22f), skin.Flavor, _small);
                    return;
                }
                float alpha = Mathf.Clamp01((_until - Time.unscaledTime) / 0.4f);
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                HudTheme.Text(new Rect(right - 620f, bottom - 30f, 620f, 28f), _text, _style);
                GUI.color = old;
            }
            finally
            {
                GUI.matrix = Matrix4x4.identity;
            }
        }
    }
}
