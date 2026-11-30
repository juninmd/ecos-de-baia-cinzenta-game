using Ecos.Combat;
using Ecos.Items;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class FirstAidTests
    {
        private static HealthPool Hurt(float max, float current)
        {
            var hp = new HealthPool(max);
            hp.Set(current);
            return hp;
        }

        [Test]
        public void Analgesico_CuraAosPoucos_ENaoNaHora()
        {
            var hp = Hurt(100f, 40f);
            var aid = new FirstAid(1, 0);

            Assert.AreEqual(FirstAidResult.Used, aid.Use(FirstAidItem.Painkiller, hp));
            Assert.AreEqual(40f, hp.Current, 1e-4f, "Tomar o comprimido não cura na hora");
            Assert.AreEqual(0, aid.Painkillers);

            aid.Tick(hp, 1f);
            Assert.AreEqual(40f + FirstAid.HealPerSecond, hp.Current, 1e-4f);

            aid.Tick(hp, 60f);
            Assert.AreEqual(40f + FirstAid.PainkillerHeal, hp.Current, 1e-3f, "Um quadro longo não cura além do comprimido");
            Assert.AreEqual(0f, aid.PendingHeal, 1e-4f);
        }

        [Test]
        public void Analgesico_NaoEDesperdicado_QuandoNaoFazDiferenca()
        {
            var full = new HealthPool(100f);
            var aid = new FirstAid(2, 0);
            Assert.AreEqual(FirstAidResult.NotNeeded, aid.Use(FirstAidItem.Painkiller, full));
            Assert.AreEqual(2, aid.Painkillers, "Vida cheia não gasta comprimido");

            var hp = Hurt(100f, 80f);
            Assert.AreEqual(FirstAidResult.Used, aid.Use(FirstAidItem.Painkiller, hp));
            Assert.AreEqual(FirstAidResult.NotNeeded, aid.Use(FirstAidItem.Painkiller, hp),
                "O que já está agindo cobre a vida que falta");
            Assert.AreEqual(1, aid.Painkillers);

            aid.Tick(hp, 2.5f); // cura 22,5 de 35: a vida enche antes de o comprimido acabar
            Assert.AreEqual(100f, hp.Current, 1e-4f, "Cura não passa do máximo");
            Assert.AreEqual(0f, aid.PendingHeal, "O que sobra do comprimido se perde com a vida cheia");
        }

        [Test]
        public void SemItem_NaoUsa()
        {
            var hp = Hurt(100f, 30f);
            var aid = new FirstAid(0, 0);
            Assert.AreEqual(FirstAidResult.Empty, aid.Use(FirstAidItem.Painkiller, hp));
            Assert.AreEqual(FirstAidResult.Empty, aid.Use(FirstAidItem.Bandage, hp));
            Assert.AreEqual(30f, hp.Current);
        }

        [Test]
        public void Sangramento_TiraVidaDevagar_MasNuncaMata()
        {
            var hp = Hurt(100f, 50f);
            var aid = new FirstAid(0, 0);
            aid.StartBleeding();

            aid.Tick(hp, 2f);
            Assert.AreEqual(50f - 2f * FirstAid.BleedPerSecond, hp.Current, 1e-4f);

            aid.Tick(hp, 999f);
            Assert.IsFalse(aid.Bleeding, "O sangramento para sozinho depois de um tempo");
            Assert.AreEqual(50f - FirstAid.BleedSeconds * FirstAid.BleedPerSecond, hp.Current, 1e-3f,
                "Um quadro longo não sangra além da duração");

            var weak = Hurt(100f, FirstAid.BleedFloor + 1f);
            aid.StartBleeding();
            aid.Tick(weak, 10f);
            Assert.AreEqual(FirstAid.BleedFloor, weak.Current, 1e-4f, "Sangrar não passa do piso");
            Assert.IsFalse(weak.IsDead);

            var critical = Hurt(100f, 5f);
            aid.StartBleeding();
            aid.Tick(critical, 10f);
            Assert.AreEqual(5f, critical.Current, 1e-4f, "Abaixo do piso o sangramento não tira nada");
        }

        [Test]
        public void SoGolpeForteOuMuitoPesado_AbreSangramento()
        {
            Assert.IsFalse(FirstAid.CausesBleeding(AttackKind.Light, 10f), "Soco de capanga não faz sangrar");
            Assert.IsTrue(FirstAid.CausesBleeding(AttackKind.Heavy, 10f), "Golpe forte não dá para defender");
            Assert.IsTrue(FirstAid.CausesBleeding(AttackKind.Unblockable, 30f));
            Assert.IsTrue(FirstAid.CausesBleeding(AttackKind.Ranged, FirstAid.BleedThreshold));
            Assert.IsFalse(FirstAid.CausesBleeding(AttackKind.Ranged, FirstAid.BleedThreshold - 0.1f));
            Assert.IsFalse(FirstAid.CausesBleeding(AttackKind.Heavy, 0f), "Golpe que não tirou vida não abre ferida");
        }

        [Test]
        public void Curativo_EstancaECuraUmPouco()
        {
            var hp = Hurt(100f, 50f);
            var aid = new FirstAid(0, 2);
            aid.StartBleeding();

            Assert.AreEqual(FirstAidResult.Used, aid.Use(FirstAidItem.Bandage, hp));
            Assert.IsFalse(aid.Bleeding);
            Assert.AreEqual(50f + FirstAid.BandageHeal, hp.Current, 1e-4f);
            aid.Tick(hp, 5f);
            Assert.AreEqual(50f + FirstAid.BandageHeal, hp.Current, 1e-4f, "Estancado não perde mais vida");

            var full = new HealthPool(100f);
            Assert.AreEqual(FirstAidResult.NotNeeded, aid.Use(FirstAidItem.Bandage, full));
            Assert.AreEqual(1, aid.Bandages, "Sem sangrar e com vida cheia, o curativo fica no bolso");

            aid.StartBleeding();
            Assert.AreEqual(FirstAidResult.Used, aid.Use(FirstAidItem.Bandage, full),
                "Sangrando, o curativo vale mesmo com vida cheia");
        }

        [Test]
        public void Bolso_TemLimite_EDevolveQuantoCoube()
        {
            var aid = new FirstAid(99, -3);
            Assert.AreEqual(FirstAid.MaxPainkillers, aid.Painkillers);
            Assert.AreEqual(0, aid.Bandages);

            Assert.AreEqual(0, aid.Add(FirstAidItem.Painkiller, 1), "Bolso cheio recusa");
            Assert.AreEqual(FirstAid.MaxBandages, aid.Add(FirstAidItem.Bandage, 50));
            Assert.AreEqual(0, aid.Add(FirstAidItem.Bandage, -2), "Quantidade negativa não tira itens");
            Assert.AreEqual(FirstAid.MaxBandages, aid.Bandages);
        }

        [Test]
        public void Morto_NaoCuraNemSangra()
        {
            var hp = Hurt(100f, 40f);
            var aid = new FirstAid(2, 2);
            aid.Use(FirstAidItem.Painkiller, hp);
            aid.StartBleeding();
            hp.Damage(999f);

            aid.Tick(hp, 1f);
            Assert.IsTrue(hp.IsDead, "Analgésico não levanta quem caiu");
            Assert.AreEqual(0f, aid.PendingHeal);
            Assert.IsFalse(aid.Bleeding);
            Assert.AreEqual(FirstAidResult.NotNeeded, aid.Use(FirstAidItem.Painkiller, hp));
            Assert.AreEqual(1, aid.Painkillers);
        }

        [Test]
        public void TempoParadoOuNegativo_NaoMudaNada()
        {
            var hp = Hurt(100f, 40f);
            var aid = new FirstAid(1, 0);
            aid.Use(FirstAidItem.Painkiller, hp);
            aid.StartBleeding();
            aid.Tick(hp, 0f);
            aid.Tick(hp, -1f);
            Assert.AreEqual(40f, hp.Current);
            Assert.AreEqual(FirstAid.BleedSeconds, aid.BleedLeft);
        }
    }
}
