using Ecos.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class DamageDirectionTests
    {
        [Test]
        public void Tiro_DaFrenteEEsquerdaEDireita()
        {
            Vector3 forward = Vector3.forward;
            Assert.AreEqual(0f, DamageDirection.ScreenAngle(forward, Vector3.forward), 0.5f);
            Assert.AreEqual(90f, DamageDirection.ScreenAngle(forward, Vector3.right), 0.5f);
            Assert.AreEqual(-90f, DamageDirection.ScreenAngle(forward, Vector3.left), 0.5f);
            Assert.AreEqual(180f, Mathf.Abs(DamageDirection.ScreenAngle(forward, Vector3.back)), 0.5f);
        }

        [Test]
        public void Tiro_IgnoraAAlturaDoAtirador()
        {
            Assert.AreEqual(90f, DamageDirection.ScreenAngle(Vector3.forward, new Vector3(1f, 8f, 0f)), 0.5f);
        }
    }
}
