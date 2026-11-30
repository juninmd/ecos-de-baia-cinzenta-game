using Ecos.Characters;
using Ecos.Combat;
using Ecos.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class CharacterPhysicsTests
    {
        [Test]
        public void MassFractionsSumToOne() =>
            Assert.AreEqual(1f, RagdollMath.TotalFraction, 0.02f);

        [Test]
        public void FlinchSpringSettlesBackToRest()
        {
            Vector3 angle = Vector3.zero, vel = new(300f, 0f, 0f);
            for (int i = 0; i < 120; i++) RagdollMath.SpringStep(ref angle, ref vel, 170f, 16f, 1f / 60f);
            Assert.Less(angle.magnitude, 0.5f, "Depois de 2 s o tronco volta à pose da animação");
        }

        [Test]
        public void FinalBlowIsBossOrLastEnemy()
        {
            Assert.IsTrue(RagdollMath.IsFinalBlow(true, 3));
            Assert.IsTrue(RagdollMath.IsFinalBlow(false, 0));
            Assert.IsFalse(RagdollMath.IsFinalBlow(false, 2));
        }

        [Test]
        public void HeavierHitsThrowFarther()
        {
            Assert.Less(RagdollMath.ImpulsePerKg(AttackKind.Light, false), RagdollMath.ImpulsePerKg(AttackKind.Heavy, false));
            Assert.Less(RagdollMath.ImpulsePerKg(AttackKind.Heavy, false), RagdollMath.ImpulsePerKg(AttackKind.Heavy, true));
        }

        [Test]
        public void FootIkFadesWhenRunning()
        {
            Assert.AreEqual(1f, RagdollMath.FootIkWeight(0f));
            Assert.AreEqual(0f, RagdollMath.FootIkWeight(5f));
        }

        [Test]
        public void SnapAxisPicksDominantLocalAxis()
        {
            Assert.AreEqual(Vector3.right, RagdollRig.SnapAxis(new Vector3(0.9f, 0.2f, -0.1f)));
            Assert.AreEqual(Vector3.back, RagdollRig.SnapAxis(new Vector3(0.1f, 0.2f, -0.7f)));
        }

        [Test]
        public void ImpactScalesMultiplyWithFocusAndNeverFreeze()
        {
            Assert.AreEqual(0.35f * 0.2f, TimeMath.EffectiveScale(false, 0.35f, 0.2f), 1e-4f);
            Assert.AreEqual(0f, TimeMath.EffectiveScale(true, 1f, 1f));
            Assert.Greater(TimeMath.EffectiveScale(false, 0.05f, 0.05f), 0f);
        }

        [Test]
        public void SlowMotionEasesBackToNormal()
        {
            Assert.AreEqual(0.2f, TimeMath.EaseBack(0.2f, 0.1f, 1.6f), 1e-4f);
            float mid = TimeMath.EaseBack(0.2f, 1.4f, 1.6f);
            Assert.That(mid, Is.GreaterThan(0.2f).And.LessThan(1f));
            Assert.AreEqual(1f, TimeMath.EaseBack(0.2f, 1.6f, 1.6f));
        }
    }
}
