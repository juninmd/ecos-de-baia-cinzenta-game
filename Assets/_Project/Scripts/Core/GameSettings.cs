using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Como o Gabo se orienta ao andar.</summary>
    public enum FacingStyle
    {
        /// <summary>Encara a câmera: para trás recua, para os lados anda de lado (Max Payne).</summary>
        Camera = 0,
        /// <summary>Vira para onde anda: para trás dá meia-volta e vem até a câmera.</summary>
        Movement = 1
    }

    /// <summary>
    /// Opções do jogador, salvas no PlayerPrefs: estilo de controle, sensibilidade, eixo Y e música.
    /// Alteradas na tela de pausa.
    /// </summary>
    public static class GameSettings
    {
        private const string FacingKey = "ecos.controle.estilo";
        private const string SensitivityKey = "ecos.camera.sensibilidade";
        private const string InvertKey = "ecos.camera.inverterY";
        private const string MusicKey = "ecos.audio.musica";

        public const float MinSensitivity = 0.3f;
        public const float MaxSensitivity = 3f;

        // Lidas a cada quadro: ficam em memória e só vão ao disco quando mudam.
        private static bool _loaded;
        private static FacingStyle _facing;
        private static float _sensitivity;
        private static bool _invertY;
        private static float _music;

        public static FacingStyle Facing
        {
            get { Load(); return _facing; }
            set { _facing = value; PlayerPrefs.SetInt(FacingKey, (int)value); PlayerPrefs.Save(); }
        }

        public static float Sensitivity
        {
            get { Load(); return _sensitivity; }
            set
            {
                _sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, _sensitivity);
                PlayerPrefs.Save();
            }
        }

        public static bool InvertY
        {
            get { Load(); return _invertY; }
            set { _invertY = value; PlayerPrefs.SetInt(InvertKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Volume da trilha, 0 a 1.</summary>
        public static float MusicVolume
        {
            get { Load(); return _music; }
            set { _music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, _music); PlayerPrefs.Save(); }
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _facing = (FacingStyle)PlayerPrefs.GetInt(FacingKey, (int)FacingStyle.Camera);
            _sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            _invertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            _music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.7f));
        }
    }
}
