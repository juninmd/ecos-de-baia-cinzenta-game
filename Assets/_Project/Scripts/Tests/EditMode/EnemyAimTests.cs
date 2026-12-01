using Ecos.Combat;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class EnemyAimTests
    {
        [Test]
        public void Rajada_apertaOGrupoAToCadaTiro()
        {
            float first = EnemyAim.SpreadDegrees(0f, 0);
            float second = EnemyAim.SpreadDegrees(0f, 1);
            float third = EnemyAim.SpreadDegrees(0f, 2);
            Assert.Greater(first, second);
            Assert.Greater(second, third);
            Assert.That(third, Is.GreaterThanOrEqualTo(EnemyAim.MinSpreadDegrees - 1e-4f));
        }

        [Test]
        public void Distancia_AbreAMira()
        {
            Assert.Greater(EnemyAim.SpreadDegrees(20f, 0), EnemyAim.SpreadDegrees(2f, 0));
            Assert.Greater(EnemyAim.MissRadius(20f, 0), EnemyAim.MissRadius(20f, 2));
            Assert.Greater(EnemyAim.MissRadius(20f, 0), EnemyAim.MissRadius(5f, 0));
        }

        [Test]
        public void Erro_NuncaEhZero_ParaOTiroNaoSerFatalSempre()
        {
            Assert.Greater(EnemyAim.MissRadius(1f, 99), 0f, "mesmo no último tiro há erro");
            Assert.Less(EnemyAim.MissRadius(8f, 0), 0.7f, "no primeiro tiro dá para escapar andando");
        }
    }
}
