using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Contas do pulo, isoladas para serem testadas fora do Play Mode.
    /// Gravidade negativa; a queda usa um multiplicador para o salto não parecer flutuante.
    /// </summary>
    public static class JumpMath
    {
        public const float TerminalVelocity = -45f;

        /// <summary>Velocidade inicial para atingir a altura pedida: v = sqrt(2 · g · h).</summary>
        public static float JumpVelocity(float height, float gravity) =>
            Mathf.Sqrt(2f * Mathf.Abs(gravity) * Mathf.Max(0f, height));

        public static float GravityFor(float velocityY, float gravity, float fallMultiplier) =>
            velocityY < 0f ? gravity * Mathf.Max(1f, fallMultiplier) : gravity;

        public static float NextVertical(float velocityY, float gravity, float fallMultiplier, float delta) =>
            Mathf.Max(TerminalVelocity, velocityY + GravityFor(velocityY, gravity, fallMultiplier) * delta);

        /// <summary>Pulo enfileirado (buffer) e tolerância de borda (coyote) no mesmo teste.</summary>
        public static bool CanJump(bool grounded, float coyoteLeft, float bufferLeft) =>
            bufferLeft > 0f && (grounded || coyoteLeft > 0f);

        /// <summary>Variável: soltar o botão cedo corta a subida.</summary>
        public static float CutJump(float velocityY, float cut) =>
            velocityY > 0f ? velocityY * Mathf.Clamp01(cut) : velocityY;
    }
}
