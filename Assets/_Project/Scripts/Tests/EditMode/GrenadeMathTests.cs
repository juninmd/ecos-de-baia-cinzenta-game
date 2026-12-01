using Ecos.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class GrenadeMathTests
    {
        [Test]
        public void Granada_DanoCaiComADistancia_NuncaAbaixoDoMinimo()
        {
            Assert.AreEqual(55f, GrenadeMath.DamageAt(0f, 4.5f, 55f, 12f), 0.01f);
            Assert.AreEqual(12f, GrenadeMath.DamageAt(4.5f, 4.5f, 55f, 12f), 0.01f);
            Assert.Less(GrenadeMath.DamageAt(3f, 4.5f, 55f, 12f), GrenadeMath.DamageAt(1f, 4.5f, 55f, 12f));
            Assert.AreEqual(0f, GrenadeMath.DamageAt(1f, 0f, 55f, 12f), 0.01f, "raio zero não machuca");
        }

        [Test]
        public void Granada_PavioAvisaEObrigaASair()
        {
            Assert.IsFalse(GrenadeMath.Warning(2f));
            Assert.IsTrue(GrenadeMath.Warning(GrenadeMath.WarnSeconds));
            Assert.IsFalse(GrenadeMath.ForcesOut(GrenadeMath.WarnSeconds));
            Assert.IsTrue(GrenadeMath.ForcesOut(GrenadeMath.ForceLeaveSeconds));
            Assert.AreEqual(0f, GrenadeMath.FuseLeft(10f, 12f), 0.001f, "nunca fica negativo");
        }

        [Test]
        public void Granada_ArremessoCaiNoAlvo()
        {
            Vector3 from = new(0f, 1.5f, 0f);
            Vector3 target = new(6f, 0f, 2f);
            float gravity = Physics.gravity.y;
            const float flight = 1.1f;
            Vector3 v = GrenadeMath.Velocity(from, target, flight, gravity);
            Vector3 landed = from + v * flight + 0.5f * gravity * flight * flight * Vector3.up;
            Assert.AreEqual(target.x, landed.x, 0.01f);
            Assert.AreEqual(target.z, landed.z, 0.01f);
            Assert.AreEqual(target.y, landed.y, 0.01f);
            Assert.AreEqual(Vector3.zero, GrenadeMath.Velocity(from, target, 0f, gravity));
        }

        [Test]
        public void Granada_AlcanceDoArremessoEhLimitado()
        {
            Vector3 from = new(0f, 1f, 0f);
            Vector3 far = new(40f, 3f, 0f);
            Vector3 clamped = GrenadeMath.ClampTarget(from, far, 15f);
            Assert.AreEqual(15f, clamped.x, 0.01f);
            Assert.AreEqual(3f, clamped.y, 0.01f, "mantém a altura pedida");
            Assert.AreEqual(new Vector3(5f, 3f, 0f), GrenadeMath.ClampTarget(from, new Vector3(5f, 3f, 0f), 15f), "perto não muda");
        }
    }
}
