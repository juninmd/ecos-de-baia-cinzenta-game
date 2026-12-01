using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Regras do Último Recurso (o "last man standing" de Max Payne 3), sem MonoBehaviour.
    /// Um tiro que levaria o Gabo a zero abre uma janela em câmera lenta: derrubar quem atirou
    /// gasta um analgésico e devolve parte da vida; deixar a janela passar é morte.
    /// </summary>
    public static class LastStandMath
    {
        /// <summary>Tempo real, não de jogo: a janela não encolhe junto com a câmera lenta.</summary>
        public const float WindowSeconds = 3.2f;

        /// <summary>Fração da vida com que o Gabo levanta depois de acertar a conta.</summary>
        public const float ReviveFraction = 0.35f;

        /// <summary>Invulnerabilidade logo após levantar, para não morrer no tiro seguinte.</summary>
        public const float GraceSeconds = 1.4f;

        /// <summary>
        /// Só entra quem levaria o golpe fatal, não estiver já no chão, e tiver analgésico no bolso.
        /// </summary>
        public static bool CanStart(bool lethal, bool alreadyDown, bool dead, int painkillers) =>
            lethal && !alreadyDown && !dead && painkillers > 0;

        public static float ReviveHealth(float max) => Mathf.Max(1f, max * ReviveFraction);

        public static float TimeLeft(float elapsed) => Mathf.Max(0f, WindowSeconds - elapsed);

        public static bool TimedOut(float elapsed) => elapsed >= WindowSeconds;

        /// <summary>1 = janela cheia, 0 = acabou (a barra do HUD).</summary>
        public static float Normalized(float elapsed) =>
            1f - Mathf.Clamp01(elapsed / WindowSeconds);
    }
}
