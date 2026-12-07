using Ecos.Weapons;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class SkinMathTests
    {
        [Test]
        public void Papel_PelaCorOriginal()
        {
            Assert.AreEqual(SkinRole.Metal, SkinMath.Classify(0.3f, 0.3f, 0.32f), "cinza = aço");
            Assert.AreEqual(SkinRole.Metal, SkinMath.Classify(0.05f, 0.05f, 0.05f), "preto = aço");
            Assert.AreEqual(SkinRole.Grip, SkinMath.Classify(0.42f, 0.27f, 0.15f), "marrom = cabo");
            Assert.AreEqual(SkinRole.Accent, SkinMath.Classify(0.1f, 0.3f, 0.8f), "azul = detalhe");
            Assert.AreEqual(SkinRole.Accent, SkinMath.Classify(0.8f, 0.1f, 0.1f), "vermelho = detalhe");
        }

        [Test]
        public void Desgaste_NomeEBrilho()
        {
            Assert.AreEqual("Nova de fábrica", SkinMath.WearTier(0f));
            Assert.AreEqual("Pouco usada", SkinMath.WearTier(0.1f));
            Assert.AreEqual("Testada na rua", SkinMath.WearTier(0.2f));
            Assert.AreEqual("Bem gasta", SkinMath.WearTier(0.4f));
            Assert.AreEqual("Veterana do porto", SkinMath.WearTier(2f));
            Assert.AreEqual(0.3f, SkinMath.WornSmoothness(1f, 1f), 1e-5f);
            Assert.AreEqual(0.55f, SkinMath.GrimeAmount(1f), 1e-5f);
            Assert.AreEqual(0.5f, SkinMath.Mix(0f, 1f, 0.5f), 1e-5f);
        }

        [Test]
        public void Desgaste_SobeComTirosAteOTeto()
        {
            Assert.AreEqual(0.1f, SkinMath.WearAfterShots(0.1f, 0, 0.6f), 1e-5f);
            Assert.AreEqual(0.35f, SkinMath.WearAfterShots(0.1f, 1000, 0.6f), 1e-5f);
            Assert.AreEqual(0.6f, SkinMath.WearAfterShots(0.1f, 100000, 0.6f), 1e-5f);
        }

        [Test]
        public void Desbloqueio_PorBaixasEProximaLiberada()
        {
            int[] req = { 0, 0, 5, 20 };
            Assert.IsTrue(SkinMath.Unlocked(0, 0));
            Assert.IsFalse(SkinMath.Unlocked(4, 5));
            Assert.AreEqual(1, SkinMath.NextUnlocked(0, req, 0));
            Assert.AreEqual(0, SkinMath.NextUnlocked(1, req, 0), "pula as trancadas e volta ao começo");
            Assert.AreEqual(2, SkinMath.NextUnlocked(1, req, 5));
            Assert.AreEqual(3, SkinMath.NextUnlocked(2, req, 25));
            Assert.AreEqual(0, SkinMath.NextUnlocked(0, new int[0], 99));
        }
    }
}
