using System;

namespace Ecos.Weapons
{
    /// <summary>Como o gatilho responde: um tiro por clique, rajada fixa ou automático.</summary>
    public enum FireMode { Semi, Burst, Auto }

    /// <summary>Modos que a arma aceita (a tecla T roda entre eles).</summary>
    [Flags]
    public enum FireModeFlags { None = 0, Semi = 1, Burst = 2, Auto = 4 }

    /// <summary>
    /// Mecanismo da arma. Muda o ritmo e a recarga: a escopeta de bomba recarrega cartucho a cartucho,
    /// o cano serrado abre e troca os dois de uma vez, o ferrolho manda a mão no ferrolho a cada tiro.
    /// </summary>
    public enum ActionType { SemiAuto, Pump, Bolt, Revolver, BreakAction, Automatic }

    /// <summary>
    /// Regras do gatilho, sem MonoBehaviour: modo de tiro, rajada e a troca de modo.
    /// </summary>
    public static class FireModeMath
    {
        public static FireModeFlags Flag(FireMode mode) => mode switch
        {
            FireMode.Semi => FireModeFlags.Semi,
            FireMode.Burst => FireModeFlags.Burst,
            _ => FireModeFlags.Auto
        };

        public static bool Allows(FireModeFlags allowed, FireMode mode) => (allowed & Flag(mode)) != 0;

        /// <summary>Primeiro modo permitido, na ordem Semi, Rajada, Auto. Sem nenhum, Semi.</summary>
        public static FireMode Default(FireModeFlags allowed)
        {
            if (Allows(allowed, FireMode.Semi)) return FireMode.Semi;
            if (Allows(allowed, FireMode.Burst)) return FireMode.Burst;
            if (Allows(allowed, FireMode.Auto)) return FireMode.Auto;
            return FireMode.Semi;
        }

        /// <summary>Próximo modo permitido depois de <paramref name="current"/>; volta ao começo.</summary>
        public static FireMode Next(FireMode current, FireModeFlags allowed)
        {
            for (int i = 1; i <= 3; i++)
            {
                var candidate = (FireMode)(((int)current + i) % 3);
                if (Allows(allowed, candidate)) return candidate;
            }
            return current;
        }

        /// <summary>
        /// O jogador está pedindo tiro neste quadro? Na rajada, os tiros que faltam saem sozinhos
        /// mesmo depois de soltar o botão.
        /// </summary>
        public static bool WantsShot(FireMode mode, bool pressed, bool held, int burstLeft) => mode switch
        {
            FireMode.Semi => pressed,
            FireMode.Auto => held,
            _ => burstLeft > 0 || pressed
        };

        /// <summary>Tiros que restam na rajada depois de um disparo.</summary>
        public static int AfterShot(FireMode mode, int burstLeft, int burstSize)
        {
            if (mode != FireMode.Burst) return 0;
            int left = burstLeft > 0 ? burstLeft : Math.Max(1, burstSize);
            return Math.Max(0, left - 1);
        }

        public static string Label(FireMode mode) => mode switch
        {
            FireMode.Semi => "Semi",
            FireMode.Burst => "Rajada",
            _ => "Auto"
        };
    }
}
