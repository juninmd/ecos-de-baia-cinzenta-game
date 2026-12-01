using Ecos.Player;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class DiveMathTests
    {
        private const float Gravity = 22f;

        [Test]
        public void Mergulho_VelocidadeInicialPercorreADistanciaPedida()
        {
            float up = DiveMath.UpwardSpeed(0.85f, Gravity);
            float air = DiveMath.AirTime(up, Gravity);
            float speed = DiveMath.InitialSpeedFor(4.4f, air, 1.2f);
            Assert.AreEqual(4.4f, DiveMath.Distance(speed, 1.2f, air), 1e-3f);
        }

        [Test]
        public void Mergulho_ImpulsoVerticalChegaAoApex()
        {
            float up = DiveMath.UpwardSpeed(0.85f, Gravity);
            float apex = up * up / (2f * Gravity);
            Assert.AreEqual(0.85f, apex, 1e-4f);
            Assert.AreEqual(2f * up / Gravity, DiveMath.AirTime(up, Gravity), 1e-4f);
            Assert.Greater(DiveMath.AirTime(up, Gravity), 0.5f, "mergulho tem de durar o suficiente para mirar");
        }

        [Test]
        public void Mergulho_ArrastoFreiaSemInverter()
        {
            Assert.AreEqual(8f, DiveMath.DragSpeed(8f, 1.2f, 0f), 1e-4f);
            Assert.Less(DiveMath.DragSpeed(8f, 1.2f, 0.5f), 8f);
            Assert.Greater(DiveMath.DragSpeed(8f, 1.2f, 0.5f), 0f);
            Assert.AreEqual(8f, DiveMath.DragSpeed(8f, 0f, 10f), 1e-4f, "sem arrasto a velocidade é constante");
        }

        [Test]
        public void Mergulho_DistanciaSemArrastoEhVelocidadeVezesTempo()
        {
            Assert.AreEqual(2f, DiveMath.Distance(4f, 0f, 0.5f), 1e-4f);
            Assert.AreEqual(4f, DiveMath.InitialSpeedFor(2f, 0.5f, 0f), 1e-4f);
            Assert.AreEqual(0f, DiveMath.Distance(4f, 1f, 0f), 1e-4f, "duração zero não anda");
        }
    }
}
