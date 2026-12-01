using System;

namespace Ecos.CameraRig
{
    /// <summary>
    /// Conta pura da câmera orbital: quanto girar neste quadro (testável, sem Unity).
    /// O mouse entrega pixels já acumulados no quadro (não multiplica pelo tempo);
    /// o analógico entrega uma posição de -1 a 1 e vira graus por segundo × tempo do quadro.
    /// Assim a câmera gira igual a 30 ou a 240 quadros por segundo.
    /// </summary>
    public static class LookMath
    {
        /// <summary>Graus por pixel do mouse com sensibilidade 1.</summary>
        public const float MouseDegreesPerPixel = 0.18f;

        /// <summary>Graus por segundo do analógico no fim do curso, com sensibilidade 1.</summary>
        public const float StickDegreesPerSecond = 220f;

        /// <summary>Zona morta do analógico.</summary>
        public const float StickDeadZone = 0.12f;

        public static float Delta(float mousePixels, float stick, float sensitivity, float dt)
        {
            float s = MathF.Abs(stick) < StickDeadZone ? 0f : stick;
            // Curva: pequenos toques mais precisos, curso inteiro continua rápido.
            float curved = MathF.Sign(s) * s * s;
            return (mousePixels * MouseDegreesPerPixel + curved * StickDegreesPerSecond * dt) * sensitivity;
        }
    }
}
