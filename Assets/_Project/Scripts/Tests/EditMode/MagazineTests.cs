using Ecos.Combat;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class MagazineTests
    {
        [Test]
        public void Carregador_DisparaAteVazio()
        {
            var mag = new Magazine(3, 1.2f);
            Assert.IsTrue(mag.TryFire());
            Assert.IsTrue(mag.TryFire());
            Assert.IsTrue(mag.TryFire());
            Assert.AreEqual(0, mag.Loaded);
            Assert.IsFalse(mag.TryFire(), "Carregador vazio não dispara");
        }

        [Test]
        public void Carregador_RecarregaNoTempo()
        {
            var mag = new Magazine(3, 1.2f);
            mag.TryFire();
            mag.TryFire();
            Assert.IsTrue(mag.BeginReload());
            Assert.IsTrue(mag.Reloading);
            Assert.IsFalse(mag.TryFire(), "Não atira durante a recarga");

            mag.Tick(1.1f);
            Assert.AreEqual(1, mag.Loaded, "Ainda recarregando");
            mag.Tick(0.2f);
            Assert.IsFalse(mag.Reloading);
            Assert.AreEqual(3, mag.Loaded);
        }

        [Test]
        public void Carregador_CheioNaoRecarrega()
        {
            var mag = new Magazine(6, 1f);
            Assert.IsFalse(mag.BeginReload());
            mag.TryFire();
            Assert.IsTrue(mag.BeginReload());
        }
    }
}
