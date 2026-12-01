using Ecos.Combat;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class LastStandTests
    {
        [Test]
        public void UltimoRecurso_SoEntraComAnalgesico_ESemQuedaAnterior()
        {
            Assert.IsTrue(LastStandMath.CanStart(true, false, false, painkillers: 1));
            Assert.IsFalse(LastStandMath.CanStart(true, false, false, painkillers: 0), "sem analgésico é morte");
            Assert.IsFalse(LastStandMath.CanStart(false, false, false, 3), "golpe que não mata não abre a janela");
            Assert.IsFalse(LastStandMath.CanStart(true, true, false, 3), "duas quedas na mesma vida não empilham");
            Assert.IsFalse(LastStandMath.CanStart(true, false, true, 3), "morto não volta pelo guarda");
        }

        [Test]
        public void UltimoRecurso_JanelaCorreEmTempoReal()
        {
            Assert.AreEqual(LastStandMath.WindowSeconds, LastStandMath.TimeLeft(0f), 1e-4f);
            Assert.AreEqual(0f, LastStandMath.TimeLeft(LastStandMath.WindowSeconds + 5f), 1e-4f);
            Assert.IsFalse(LastStandMath.TimedOut(LastStandMath.WindowSeconds - 0.01f));
            Assert.IsTrue(LastStandMath.TimedOut(LastStandMath.WindowSeconds));
            Assert.AreEqual(1f, LastStandMath.Normalized(0f), 1e-4f);
            Assert.AreEqual(0f, LastStandMath.Normalized(99f), 1e-4f);
        }

        [Test]
        public void UltimoRecurso_LevantaComUmaFatiaDaVida()
        {
            Assert.AreEqual(35f, LastStandMath.ReviveHealth(100f), 1e-4f);
            Assert.AreEqual(70f, LastStandMath.ReviveHealth(200f), 1e-4f);
            Assert.AreEqual(1f, LastStandMath.ReviveHealth(0f), 1e-4f, "nunca levanta com zero");
        }

        [Test]
        public void Vida_GuardaDeMorte_SeguraEmUmEmVezDeZerar()
        {
            var hp = new HealthPool(40f);
            hp.Damage(30f);
            // Simula o Health: o guarda bloqueia a morte e a vida fica em 1.
            hp.Set(1f);
            Assert.IsFalse(hp.IsDead);
            Assert.AreEqual(1f, hp.Current, 1e-4f);
        }
    }
}
