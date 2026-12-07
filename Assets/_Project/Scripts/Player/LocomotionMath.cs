using System;

namespace Ecos.Player
{
    /// <summary>
    /// Contas puras da locomoção (testáveis, sem Unity).
    /// No estilo "câmera" (Max Payne): o corpo encara a câmera e o modelo (filho) gira para o passo,
    /// inclusive para trás: o Gabo dá meia-volta e anda de frente para onde vai.
    /// Só com inimigo travado ele recua de costas (andar tocado ao contrário), sem tirar o olho do alvo.
    /// </summary>
    public static class LocomotionMath
    {
        /// <summary>Ângulo (graus) a partir do qual o passo vira "para trás".</summary>
        public const float EnterBackward = 112.5f;

        /// <summary>Ângulo (graus) abaixo do qual o passo volta a ser "para frente" (histerese).</summary>
        public const float ExitBackward = 100f;

        /// <summary>
        /// Recebe a direção do input no espaço do personagem (x = direita, z = frente).
        /// Devolve quanto girar o modelo (graus, + = direita) e se ele anda de costas.
        /// </summary>
        public static float LegYaw(float localX, float localZ, bool wasBackward, out bool backward)
            => LegYaw(localX, localZ, wasBackward, true, out backward);

        /// <summary>
        /// Igual ao de cima, mas com <paramref name="allowBackward"/> = false o modelo nunca recua:
        /// gira até 180° e sempre encara a direção do passo.
        /// </summary>
        public static float LegYaw(float localX, float localZ, bool wasBackward, bool allowBackward, out bool backward)
        {
            if (localX * localX + localZ * localZ < 1e-6f)
            {
                backward = false;
                return 0f;
            }

            float angle = MathF.Atan2(localX, localZ) * (180f / MathF.PI); // -180..180, 0 = frente
            if (!allowBackward)
            {
                backward = false;
                return angle;
            }

            float abs = MathF.Abs(angle);
            backward = wasBackward ? abs > ExitBackward : abs > EnterBackward;

            float yaw = backward ? Wrap(angle - 180f) : angle;
            return Clamp(yaw, -90f, 90f);
        }

        /// <summary>Velocidade máxima andando de costas: nunca corre, e um pouco mais devagar que andar.</summary>
        public static float BackwardSpeed(float wanted, float walkSpeed) => MathF.Min(wanted, walkSpeed * 0.8f);

        /// <summary>Leva qualquer ângulo para o intervalo -180..180.</summary>
        public static float Wrap(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            else if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
