using Ecos.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class CoverMathTests
    {
        [Test]
        public void Cobertura_ParedeServe_ChaoECaixoteBaixoNao()
        {
            Assert.IsTrue(CoverMath.IsCover(Vector3.forward, 0.75f));
            Assert.IsFalse(CoverMath.IsCover(Vector3.up, 0.75f), "chão não esconde ninguém");
            Assert.IsFalse(CoverMath.IsCover(Vector3.forward, 0.2f), "abaixo do tronco não é cobertura");
        }

        [Test]
        public void Cobertura_EncaixeFicaAFrenteDaParede_NaMesmaAltura()
        {
            var player = new Vector3(0f, 1f, 0f);
            var snapped = CoverMath.SnapPosition(player, new Vector3(0f, 0.75f, 1f), Vector3.back, 0.45f);
            Assert.AreEqual(0.55f, snapped.z, 1e-3f);
            Assert.AreEqual(1f, snapped.y, 1e-3f, "o encaixe não muda a altura do corpo");
        }

        [Test]
        public void Cobertura_TangenteEhHorizontalEPerpendicular()
        {
            Vector3 t = CoverMath.Tangent(Vector3.forward);
            Assert.AreEqual(0f, t.y, 1e-4f);
            Assert.AreEqual(0f, Vector3.Dot(t, Vector3.forward), 1e-4f);
            Assert.AreEqual(1f, t.magnitude, 1e-4f);
            Assert.AreEqual(Vector3.right, CoverMath.Tangent(Vector3.zero), "normal degenerada não quebra o deslize");
        }

        [Test]
        public void Cobertura_DeslizeParaNoCanto()
        {
            Vector3 t = Vector3.right;
            Assert.AreEqual(0.2f, CoverMath.Slide(t, 1f, 2f, 0.1f, 0f, 1.8f).x, 1e-3f);
            Assert.AreEqual(0.1f, CoverMath.Slide(t, 1f, 2f, 1f, 1.7f, 1.8f).x, 1e-3f, "não passa do canto");
            Assert.AreEqual(0f, CoverMath.Slide(t, 1f, 2f, 1f, 1.8f, 1.8f).x, 1e-3f);
            Assert.AreEqual(-0.2f, CoverMath.Slide(t, -1f, 2f, 0.1f, 0f, 1.8f).x, 1e-3f, "desliza para os dois lados");
        }

        [Test]
        public void Cobertura_DeslizeVoltaDoCanto()
        {
            // Regressão: no limite do canto o deslize voltava zero também para trás e o A/D morria.
            Assert.AreEqual(-0.2f, CoverMath.Slide(Vector3.right, -1f, 2f, 0.1f, 1.8f, 1.8f).x, 1e-3f,
                "na ponta do canto ainda dá para voltar");
        }

        [Test]
        public void Cobertura_TiroAsCegasAbreAMira()
        {
            Assert.AreEqual(0.7f * CoverMath.BlindFireSpread, CoverMath.BlindSpread(0.7f), 1e-4f);
            Assert.Greater(CoverMath.BlindSpread(1.4f), CoverMath.BlindSpread(0.7f));
            Assert.AreEqual(0f, CoverMath.BlindSpread(0f), 1e-4f);
        }
    }
}
