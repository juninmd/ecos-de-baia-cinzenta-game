using Ecos.Player;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class MovementMathTests
    {
        [Test]
        public void Gruda_SoQuemPerdeuOChaoSemSubirEDevagar()
        {
            Assert.IsTrue(MovementMath.ShouldSnapToGround(true, false, -2f, 3f, 7f));
            Assert.IsFalse(MovementMath.ShouldSnapToGround(false, false, -2f, 3f, 7f), "já estava no ar");
            Assert.IsFalse(MovementMath.ShouldSnapToGround(true, true, -2f, 3f, 7f), "ainda no chão");
            Assert.IsFalse(MovementMath.ShouldSnapToGround(true, false, 4f, 3f, 7f), "subindo (pulo)");
            Assert.IsFalse(MovementMath.ShouldSnapToGround(true, false, -2f, 9f, 7f), "rápido demais: voa");
        }

        [Test]
        public void Ingreme_AcimaDoLimite()
        {
            Assert.IsFalse(MovementMath.IsSteep(1f, 50f));
            Assert.IsFalse(MovementMath.IsSteep(0.7f, 50f)); // ~45°
            Assert.IsTrue(MovementMath.IsSteep(0.5f, 50f));  // 60°
        }

        [Test]
        public void Escorregar_GSenoDoAngulo()
        {
            Assert.AreEqual(0f, MovementMath.SteepSlideAcceleration(1f, 20f), 1e-4f);
            Assert.AreEqual(10f, MovementMath.SteepSlideAcceleration(0.8660254f, 20f), 1e-3f); // 30°
            Assert.AreEqual(20f, MovementMath.SteepSlideAcceleration(0f, -20f), 1e-4f);
        }

        [Test]
        public void Rampa_SubirCansaMaisQueDescerAjuda()
        {
            Assert.AreEqual(1f, MovementMath.SlopeSpeedFactor(0f), 1e-4f);
            float up = MovementMath.SlopeSpeedFactor(0.4f);
            float down = MovementMath.SlopeSpeedFactor(-0.4f);
            Assert.Less(up, 1f);
            Assert.Greater(down, 1f);
            Assert.Greater(1f - up, down - 1f);
            Assert.GreaterOrEqual(MovementMath.SlopeSpeedFactor(1f), 0.55f);
            Assert.LessOrEqual(MovementMath.SlopeSpeedFactor(-1f), 1.15f);
        }

        [Test]
        public void Giro_MaisLentoCorrendo()
        {
            Assert.AreEqual(540f, MovementMath.TurnRate(540f, 2.5f, 2.5f, 5f), 1e-3f);
            Assert.AreEqual(540f * 0.6f, MovementMath.TurnRate(540f, 5f, 2.5f, 5f), 1e-3f);
            Assert.AreEqual(540f * 0.8f, MovementMath.TurnRate(540f, 3.75f, 2.5f, 5f), 1e-3f);
        }

        [Test]
        public void MeiaVolta_SoEmVelocidadeEParaTras()
        {
            Assert.IsTrue(MovementMath.IsPivot(0f, 5f, 0f, -5f, 3f));
            Assert.IsFalse(MovementMath.IsPivot(0f, 2f, 0f, -5f, 3f), "devagar vira na hora");
            Assert.IsFalse(MovementMath.IsPivot(0f, 5f, 5f, 0f, 3f), "90° é curva, não meia-volta");
            Assert.IsFalse(MovementMath.IsPivot(0f, 5f, 0f, 0f, 3f), "soltou o analógico");
        }

        [Test]
        public void Inclinacao_ParaDentroDaCurvaELimitada()
        {
            Assert.AreEqual(0f, MovementMath.LeanAngle(0f, 5f, 8f), 1e-4f);
            Assert.AreEqual(0f, MovementMath.LeanAngle(180f, 0f, 8f), 1e-4f);
            Assert.Less(MovementMath.LeanAngle(30f, 2.5f, 8f), 0f, "direita = roll negativo");
            Assert.Greater(MovementMath.LeanAngle(-30f, 2.5f, 8f), 0f);
            Assert.AreEqual(-8f, MovementMath.LeanAngle(720f, 5f, 8f), 1e-4f);
        }

        [Test]
        public void Queda_DanoSoAcimaDoSeguro()
        {
            Assert.AreEqual(0f, MovementMath.FallDamage(10f, 15f, 30f, 120f));
            Assert.AreEqual(60f, MovementMath.FallDamage(22.5f, 15f, 30f, 120f), 1e-3f);
            Assert.AreEqual(120f, MovementMath.FallDamage(50f, 15f, 30f, 120f), 1e-3f);
        }

        [Test]
        public void Pouso_PesadoDaTempoDeRecompor()
        {
            Assert.AreEqual(0f, MovementMath.LandingRecovery(9f, 10f, 15f));
            float leve = MovementMath.LandingRecovery(11f, 10f, 15f);
            float forte = MovementMath.LandingRecovery(20f, 10f, 15f);
            Assert.Greater(leve, 0f);
            Assert.Greater(forte, leve);
            Assert.AreEqual(0.6f, forte, 1e-4f);
        }

        [Test]
        public void Obstaculo_DegrauVaultEscaladaOuNada()
        {
            const float step = 0.4f, vault = 1.1f, mantle = 1.9f, thin = 0.7f;
            Assert.AreEqual(LedgeKind.None, MovementMath.ClassifyLedge(0.3f, 0.3f, step, vault, mantle, thin), "degrau: a cápsula sobe");
            Assert.AreEqual(LedgeKind.Vault, MovementMath.ClassifyLedge(0.9f, 0.4f, step, vault, mantle, thin));
            Assert.AreEqual(LedgeKind.Mantle, MovementMath.ClassifyLedge(0.9f, 99f, step, vault, mantle, thin), "largo: sobe em cima");
            Assert.AreEqual(LedgeKind.Mantle, MovementMath.ClassifyLedge(1.6f, 0.4f, step, vault, mantle, thin), "alto demais para pular por cima");
            Assert.AreEqual(LedgeKind.None, MovementMath.ClassifyLedge(2.5f, 0.4f, step, vault, mantle, thin), "fora do alcance");
        }

        [Test]
        public void Escalada_SobeAntesDeAvancar()
        {
            MovementMath.MantleProgress(0f, 0.55f, out float up0, out float fwd0);
            Assert.AreEqual(0f, up0, 1e-4f);
            Assert.AreEqual(0f, fwd0, 1e-4f);
            MovementMath.MantleProgress(0.3f, 0.55f, out float up1, out float fwd1);
            Assert.Greater(up1, fwd1);
            MovementMath.MantleProgress(1f, 0.55f, out float up2, out float fwd2);
            Assert.AreEqual(1f, up2, 1e-4f);
            Assert.AreEqual(1f, fwd2, 1e-4f);
        }

        [Test]
        public void Arco_ZeroNasPontasUmNoMeio()
        {
            Assert.AreEqual(0f, MovementMath.Arc(0f), 1e-4f);
            Assert.AreEqual(1f, MovementMath.Arc(0.5f), 1e-4f);
            Assert.AreEqual(0f, MovementMath.Arc(1f), 1e-4f);
        }

        [Test]
        public void Deslize_FreiaAteParar()
        {
            Assert.AreEqual(6f, MovementMath.SlideSpeed(6f, 4f, 0f), 1e-4f);
            Assert.AreEqual(4f, MovementMath.SlideSpeed(6f, 4f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, MovementMath.SlideSpeed(6f, 4f, 5f), 1e-4f);
            Assert.IsTrue(MovementMath.CanStartSlide(true, 4.5f, 3.8f));
            Assert.IsFalse(MovementMath.CanStartSlide(true, 2.5f, 3.8f), "andando só agacha");
            Assert.IsFalse(MovementMath.CanStartSlide(false, 5f, 3.8f), "no ar não");
        }

        [Test]
        public void Agachar_MantemOsPesNoLugar()
        {
            float c = MovementMath.CapsuleCenterY(0f, 2f, 1.25f);
            Assert.AreEqual(-1f, c - 1.25f * 0.5f, 1e-4f); // base continua em y = -1
        }
    }
}
