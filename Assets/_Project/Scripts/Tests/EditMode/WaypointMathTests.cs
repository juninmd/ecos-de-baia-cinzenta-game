using Ecos.UI;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class WaypointMathTests
    {
        private const float Margin = 0.1f;

        [Test]
        public void NaFrenteEDentroDaTela_FicaOndeEsta()
        {
            Assert.IsTrue(WaypointMath.ToScreenEdge(0.3f, 0.7f, 5f, Margin, out float x, out float y));
            Assert.AreEqual(0.3f, x, 1e-5f);
            Assert.AreEqual(0.7f, y, 1e-5f);
        }

        [Test]
        public void ForaDaTela_PrendeNaBordaDoMesmoLado()
        {
            Assert.IsFalse(WaypointMath.ToScreenEdge(1.8f, 0.5f, 5f, Margin, out float x, out float y));
            Assert.AreEqual(1f - Margin, x, 1e-5f, "Destino à direita: marcador na borda direita");
            Assert.AreEqual(0.5f, y, 1e-5f);

            Assert.IsFalse(WaypointMath.ToScreenEdge(0.5f, -3f, 5f, Margin, out x, out y));
            Assert.AreEqual(Margin, y, 1e-5f, "Destino abaixo: marcador na borda de baixo");
        }

        [Test]
        public void AtrasDaCamera_EspelhaEVaiParaABorda()
        {
            // Atrás e à direita do jogador: a projeção crua cai à esquerda; o marcador tem de ir para a direita.
            Assert.IsFalse(WaypointMath.ToScreenEdge(0.2f, 0.5f, -4f, Margin, out float x, out float y));
            Assert.AreEqual(1f - Margin, x, 1e-5f);
            Assert.AreEqual(0.5f, y, 1e-5f);
        }

        [Test]
        public void AtrasMesmoQueCaiaNoMeioDaTela_NuncaContaComoVisivel()
        {
            Assert.IsFalse(WaypointMath.ToScreenEdge(0.45f, 0.5f, -4f, Margin, out float x, out _));
            Assert.AreEqual(1f - Margin, x, 1e-5f, "Vai até a borda, não fica flutuando no meio");

            Assert.IsFalse(WaypointMath.ToScreenEdge(0.5f, 0.5f, -4f, Margin, out x, out float y));
            Assert.AreEqual(0.5f, x, 1e-5f);
            Assert.AreEqual(Margin, y, 1e-5f, "Exatamente atrás: aponta para baixo");
        }

        [Test]
        public void MarcadorSempreDentroDaMargem()
        {
            foreach (float vx in new[] { -50f, -0.2f, 0.02f, 0.5f, 0.98f, 1.3f, 40f })
            foreach (float vy in new[] { -50f, 0.01f, 0.5f, 0.99f, 40f })
            foreach (float vz in new[] { -3f, 0f, 3f })
            {
                WaypointMath.ToScreenEdge(vx, vy, vz, Margin, out float x, out float y);
                Assert.That(x, Is.InRange(Margin - 1e-4f, 1f - Margin + 1e-4f), $"x fora da margem em ({vx}, {vy}, {vz})");
                Assert.That(y, Is.InRange(Margin - 1e-4f, 1f - Margin + 1e-4f), $"y fora da margem em ({vx}, {vy}, {vz})");
            }
        }
    }
}
