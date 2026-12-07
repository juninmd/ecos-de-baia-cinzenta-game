using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Opções dos efeitos, salvas no PlayerPrefs: sangue, intensidade do tremor e cápsulas.
    /// Sem tela própria ainda: dá para mudar pelo console/MCP (<c>EffectsSettings.Blood = false</c>).
    /// </summary>
    public static class EffectsSettings
    {
        private const string BloodKey = "ecos.fx.sangue";
        private const string ShakeKey = "ecos.fx.tremor";
        private const string CasingsKey = "ecos.fx.capsulas";

        private static bool _loaded, _blood, _casings;
        private static float _shake;

        /// <summary>Sangue estilizado (névoa escura e poças). Desligado vira poeira cinza.</summary>
        public static bool Blood
        {
            get { Load(); return _blood; }
            set { _blood = value; PlayerPrefs.SetInt(BloodKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Multiplicador do tremor de câmera dos efeitos (0 desliga, 1 padrão).</summary>
        public static float ShakeScale
        {
            get { Load(); return _shake; }
            set { _shake = Mathf.Clamp(value, 0f, 2f); PlayerPrefs.SetFloat(ShakeKey, _shake); PlayerPrefs.Save(); }
        }

        /// <summary>Cápsulas ejetadas com física e som.</summary>
        public static bool Casings
        {
            get { Load(); return _casings; }
            set { _casings = value; PlayerPrefs.SetInt(CasingsKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _blood = PlayerPrefs.GetInt(BloodKey, 1) == 1;
            _shake = Mathf.Clamp(PlayerPrefs.GetFloat(ShakeKey, 1f), 0f, 2f);
            _casings = PlayerPrefs.GetInt(CasingsKey, 1) == 1;
        }
    }
}
