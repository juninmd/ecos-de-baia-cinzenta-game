using Ecos.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class JumpMathTests
    {
        [Test]
        public void Pulo_AtingeAAlturaPedida()
        {
            const float gravity = -22f;
            const float height = 1.15f;
            float vy = JumpMath.JumpVelocity(height, gravity);
            Assert.AreEqual(Mathf.Sqrt(2f * 22f * height), vy, 1e-4f);

            float y = 0f;
            const float dt = 1f / 120f;
            for (int i = 0; i < 2000 && vy > 0f; i++)
            {
                vy = JumpMath.NextVertical(vy, gravity, 1.7f, dt);
                y += vy * dt;
            }
            Assert.AreEqual(height, y, 0.1f, "A simulação tem que chegar perto da altura configurada");
        }

        [Test]
        public void Queda_CaiMaisRapidoQueASubida()
        {
            Assert.AreEqual(-22f, JumpMath.GravityFor(1f, -22f, 1.7f), 1e-4f);
            Assert.AreEqual(-37.4f, JumpMath.GravityFor(-1f, -22f, 1.7f), 1e-3f);
            Assert.AreEqual(JumpMath.TerminalVelocity, JumpMath.NextVertical(JumpMath.TerminalVelocity, -22f, 1.7f, 1f), 1e-4f);
        }

        [Test]
        public void Pulo_UsaBufferECoyote()
        {
            Assert.IsFalse(JumpMath.CanJump(true, 0f, 0f), "Sem comando não pula");
            Assert.IsTrue(JumpMath.CanJump(true, 0f, 0.1f), "Comando no chão pula");
            Assert.IsTrue(JumpMath.CanJump(false, 0.05f, 0.1f), "Coyote time segura o pulo na borda");
            Assert.IsFalse(JumpMath.CanJump(false, 0f, 0.1f), "Sem chão e sem coyote, não pula");
        }

        [Test]
        public void Pulo_CortarSoReduzASubida()
        {
            Assert.AreEqual(4f, JumpMath.CutJump(8f, 0.5f), 1e-4f);
            Assert.AreEqual(-3f, JumpMath.CutJump(-3f, 0.5f), 1e-4f, "Na queda o corte não faz nada");
        }
    }
}
