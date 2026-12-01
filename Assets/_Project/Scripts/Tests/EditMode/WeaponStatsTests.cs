using Ecos.Combat;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class WeaponStatsTests
    {
        [Test]
        public void Dano_CaiComADistancia_SemPassarDoPiso()
        {
            Assert.AreEqual(1f, WeaponStats.DamageMultiplier(3f, 6f, 20f, 0.25f), 1e-4f, "de perto, dano cheio");
            Assert.AreEqual(0.25f, WeaponStats.DamageMultiplier(35f, 6f, 20f, 0.25f), 1e-4f, "longe, no piso");
            float mid = WeaponStats.DamageMultiplier(13f, 6f, 20f, 0.25f);
            Assert.That(mid, Is.InRange(0.25f, 1f));
            Assert.AreEqual(30f, WeaponStats.Damage(30f, 0f, 6f, 20f, 0.25f), 1e-4f);
        }

        [Test]
        public void Dispersao_AbrePorTiro_EFechaComOTempo()
        {
            float b = WeaponStats.Bloom(0f, 0.9f, 6f, 0.7f);
            Assert.AreEqual(0.9f, b, 1e-4f);
            b = WeaponStats.Bloom(b, 99f, 6f, 0.7f);
            Assert.AreEqual(6f - 0.7f, b, 1e-4f, "não passa do teto da arma");
            Assert.AreEqual(0f, WeaponStats.Recover(0.5f, 8f, 1f), 1e-4f);
            Assert.AreEqual(0.42f, WeaponStats.Recover(0.5f, 8f, 0.01f), 1e-4f);
        }

        [Test]
        public void Cone_ViraTangenteEmGraus()
        {
            Assert.AreEqual(0f, WeaponStats.ConeRadius(0f), 1e-4f);
            Assert.AreEqual(1f, WeaponStats.ConeRadius(45f), 1e-3f);
            Assert.That(WeaponStats.ConeRadius(3.4f), Is.GreaterThan(WeaponStats.ConeRadius(0.7f)),
                "escopeta abre mais que pistola");
        }

        [Test]
        public void Escopeta_DePerdaMachucaMaisQueDeLonge()
        {
            float perto = WeaponStats.Damage(15f * 8, 2f, 6f, 20f, 0.25f);
            float longe = WeaponStats.Damage(15f * 8, 20f, 6f, 20f, 0.25f);
            Assert.AreEqual(120f, perto, 1e-3f);
            Assert.AreEqual(30f, longe, 1e-3f);
        }

        [Test]
        public void Cadencia_ViraIntervalo()
        {
            var w = UnityEngine.ScriptableObject.CreateInstance<WeaponData>();
            w.roundsPerMinute = 60f;
            Assert.AreEqual(1f, w.FireInterval, 1e-4f);
            w.roundsPerMinute = 600f;
            Assert.AreEqual(0.1f, w.FireInterval, 1e-4f);
            UnityEngine.Object.DestroyImmediate(w);
        }
    }
}
