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

        [Test]
        public void Carregador_RecargaSoEncheOQueAReservaTem()
        {
            var mag = new Magazine(6, 1f);
            for (int i = 0; i < 6; i++) mag.TryFire();
            mag.SetLoaded(2);
            Assert.IsTrue(mag.BeginReload());
            Assert.AreEqual(2, mag.LoadedAtReloadStart);
            Assert.IsTrue(mag.Tick(1f), "Tick avisa que a recarga terminou");
            // O Arsenal devolve o carregador ao que a reserva permitiu: 2 + 3.
            mag.SetLoaded(mag.LoadedAtReloadStart + 3);
            Assert.AreEqual(5, mag.Loaded);
        }
    }
}
