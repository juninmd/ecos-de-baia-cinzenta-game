using Ecos.CameraRig;
using Ecos.Player;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class LocomotionMathTests
    {
        [Test]
        public void Frente_NaoGiraENaoRecua()
        {
            float yaw = LocomotionMath.LegYaw(0f, 1f, false, out bool back);
            Assert.AreEqual(0f, yaw, 1e-4f);
            Assert.IsFalse(back);
        }

        [Test]
        public void Tras_RecuaSemDarMeiaVolta()
        {
            float yaw = LocomotionMath.LegYaw(0f, -1f, false, out bool back);
            Assert.IsTrue(back);
            Assert.AreEqual(0f, yaw, 1e-4f);
        }

        [Test]
        public void Lado_AndaDeLadoGirandoAsPernas()
        {
            Assert.AreEqual(90f, LocomotionMath.LegYaw(1f, 0f, false, out bool back), 1e-4f);
            Assert.IsFalse(back);
            Assert.AreEqual(-90f, LocomotionMath.LegYaw(-1f, 0f, false, out _), 1e-4f);
        }

        [Test]
        public void DiagonalParaTras_RecuaComAsPernasViradas()
        {
            // Trás-direita: recua com o modelo virado 45° para a esquerda (os pés apontam para longe do passo).
            float yaw = LocomotionMath.LegYaw(1f, -1f, false, out bool back);
            Assert.IsTrue(back);
            Assert.AreEqual(-45f, yaw, 1e-3f);
        }

        [Test]
        public void Histerese_NaoFicaTrocandoNaFronteira()
        {
            // 105°: entrando de frente continua de frente; vindo de costas continua de costas.
            float x = System.MathF.Sin(105f * System.MathF.PI / 180f);
            float z = System.MathF.Cos(105f * System.MathF.PI / 180f);
            LocomotionMath.LegYaw(x, z, false, out bool fromFront);
            LocomotionMath.LegYaw(x, z, true, out bool fromBack);
            Assert.IsFalse(fromFront);
            Assert.IsTrue(fromBack);
        }

        [Test]
        public void SemRecuo_TrasDaMeiaVoltaEAndaDeFrente()
        {
            float yaw = LocomotionMath.LegYaw(0f, -1f, false, false, out bool back);
            Assert.IsFalse(back);
            Assert.AreEqual(180f, System.MathF.Abs(yaw), 1e-3f);
        }

        [Test]
        public void SemRecuo_DiagonalParaTrasViraParaOPasso()
        {
            // Trás-direita: o modelo gira 135° para a direita e anda de frente para lá.
            float yaw = LocomotionMath.LegYaw(1f, -1f, true, false, out bool back);
            Assert.IsFalse(back);
            Assert.AreEqual(135f, yaw, 1e-3f);
        }

        [Test]
        public void ParadoNaoGira()
        {
            Assert.AreEqual(0f, LocomotionMath.LegYaw(0f, 0f, true, out bool back));
            Assert.IsFalse(back);
        }

        [Test]
        public void Recuando_NuncaCorre()
        {
            Assert.AreEqual(2f, LocomotionMath.BackwardSpeed(5f, 2.5f), 1e-4f);
            Assert.AreEqual(1.5f, LocomotionMath.BackwardSpeed(1.5f, 2.5f), 1e-4f);
        }

        [Test]
        public void Wrap_FicaEntreMenos180E180()
        {
            Assert.AreEqual(-90f, LocomotionMath.Wrap(270f), 1e-4f);
            Assert.AreEqual(90f, LocomotionMath.Wrap(-270f), 1e-4f);
            Assert.AreEqual(0f, LocomotionMath.Wrap(720f), 1e-4f);
        }

        [Test]
        public void Analogico_GiraIgualEmQualquerTaxaDeQuadros()
        {
            // Um segundo inteiro com o analógico no fim do curso: 30 ou 240 quadros dão o mesmo giro.
            float at30 = 0f, at240 = 0f;
            for (int i = 0; i < 30; i++) at30 += LookMath.Delta(0f, 1f, 1f, 1f / 30f);
            for (int i = 0; i < 240; i++) at240 += LookMath.Delta(0f, 1f, 1f, 1f / 240f);
            Assert.AreEqual(LookMath.StickDegreesPerSecond, at30, 0.01f);
            Assert.AreEqual(at30, at240, 0.01f);
        }

        [Test]
        public void Analogico_ZonaMortaIgnoraDrift()
        {
            Assert.AreEqual(0f, LookMath.Delta(0f, 0.08f, 1f, 0.016f));
        }

        [Test]
        public void Mouse_NaoDependeDoTempoDoQuadro()
        {
            Assert.AreEqual(LookMath.Delta(10f, 0f, 1f, 0.004f), LookMath.Delta(10f, 0f, 1f, 0.05f), 1e-5f);
            Assert.AreEqual(10f * LookMath.MouseDegreesPerPixel * 2f, LookMath.Delta(10f, 0f, 2f, 0.016f), 1e-5f);
        }
    }
}
