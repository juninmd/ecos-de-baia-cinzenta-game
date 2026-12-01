using Ecos.Combat;
using Ecos.Core;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class CombatRulesTests
    {
        [Test]
        public void Health_NaoFicaNegativa_EMorreNoZero()
        {
            var hp = new HealthPool(50f);
            Assert.AreEqual(30f, hp.Damage(30f));
            Assert.AreEqual(20f, hp.Damage(999f));
            Assert.AreEqual(0f, hp.Current);
            Assert.IsTrue(hp.IsDead);
            Assert.AreEqual(0f, hp.Damage(10f), "Morto não leva mais dano");
        }

        [Test]
        public void Health_CuraNaoPassaDoMaximo()
        {
            var hp = new HealthPool(100f);
            hp.Damage(40f);
            hp.Heal(100f);
            Assert.AreEqual(100f, hp.Current);
        }

        [Test]
        public void Foco_PrecisaDoMinimoParaLigar_EGastaComOTempo()
        {
            var m = new FocusMeter(capacity: 5f, minToActivate: 1f, start: 0.5f);
            Assert.IsFalse(m.Tick(true, 0.1f), "Abaixo do mínimo não liga");
            m.Add(2f);
            Assert.IsTrue(m.Tick(true, 1f));
            Assert.AreEqual(1.5f, m.Current, 1e-4f);
            Assert.IsFalse(m.Tick(false, 0.1f), "Soltar o botão desliga");
            Assert.IsTrue(m.Tick(true, 5f) == false && m.Current == 0f, "Acaba quando o medidor zera");
        }

        [Test]
        public void Foco_RecargaNaoPassaDaCapacidade()
        {
            var m = new FocusMeter(5f, 1f, 4.8f);
            m.Add(3f);
            Assert.AreEqual(1f, m.Normalized, 1e-4f);
        }

        [Test]
        public void Foco_DrainDeUmGesto_NaoGastaPelaMetade()
        {
            var m = new FocusMeter(5f, 1f, 2f);
            Assert.IsFalse(m.Drain(3f), "sem saldo para o mergulho inteiro");
            Assert.AreEqual(2f, m.Current, 1e-4f);
            Assert.IsTrue(m.Drain(1.5f));
            Assert.AreEqual(0.5f, m.Current, 1e-4f);
        }

        [Test]
        public void Coordenador_PermiteNoMaximoDoisAtacantes()
        {
            AttackCoordinator.Clear();
            object a = new(), b = new(), c = new();
            Assert.IsTrue(AttackCoordinator.TryAcquire(a));
            Assert.IsTrue(AttackCoordinator.TryAcquire(b));
            Assert.IsFalse(AttackCoordinator.TryAcquire(c));
            AttackCoordinator.Release(a);
            Assert.IsTrue(AttackCoordinator.TryAcquire(c));
            AttackCoordinator.Clear();
        }

        [Test]
        public void Tempo_PausaZeraEFocoDesacelera()
        {
            Assert.AreEqual(0f, TimeMath.EffectiveScale(true, 0.35f));
            Assert.AreEqual(0.35f, TimeMath.EffectiveScale(false, 0.35f), 1e-4f);
            Assert.AreEqual(0.02f * 0.35f, TimeMath.FixedDelta(0.02f, 0.35f), 1e-6f);
            Assert.AreEqual(0.02f, TimeMath.FixedDelta(0.02f, 0f), "Pausado mantém o passo base");
        }

        [Test]
        public void Tempo_HitStopMultiplicaComOFoco_SemVencerAPausa()
        {
            Assert.AreEqual(0.2f, TimeMath.EffectiveScale(false, 1f, 0.2f), 1e-4f);
            Assert.AreEqual(0.175f, TimeMath.EffectiveScale(false, 0.5f, 0.35f), 1e-4f);
            Assert.AreEqual(0f, TimeMath.EffectiveScale(true, 0.35f, 0.05f), "Pausa vence tudo");
            Assert.AreEqual(1f, TimeMath.EffectiveScale(false, 1f, 1f), 1e-4f);
        }

        [Test]
        public void Jump_InitialVelocityMatchesRequestedHeight()
        {
            float v = JumpMath.JumpVelocity(1.15f, -22f);
            Assert.AreEqual(1.15f, v * v / (2f * 22f), 1e-3f);
            Assert.Greater(v, 6f);
        }

        [Test]
        public void Jump_CoyoteAndBufferGateTheCommand()
        {
            Assert.IsTrue(JumpMath.CanJump(false, 0.1f, 0.1f));
            Assert.IsFalse(JumpMath.CanJump(false, 0f, 0.1f));
            Assert.IsFalse(JumpMath.CanJump(true, 0f, 0f));
        }

        [Test]
        public void Jump_ReleasingEarlyCutsTheAscend()
        {
            Assert.AreEqual(3f, JumpMath.CutJump(6f, 0.5f), 1e-4f);
            Assert.AreEqual(-3f, JumpMath.CutJump(-3f, 0.5f), 1e-4f);
        }

        [Test]
        public void Magazine_FiresReloadsAndRefills()
        {
            var m = new Magazine(12, 1f);
            for (int i = 0; i < 12; i++) Assert.IsTrue(m.TryFire());
            Assert.IsFalse(m.TryFire());
            Assert.IsTrue(m.BeginReload());
            m.Tick(0.5f);
            Assert.AreEqual(0, m.Loaded);
            m.Tick(0.6f);
            Assert.AreEqual(12, m.Loaded);
        }
    }
}
