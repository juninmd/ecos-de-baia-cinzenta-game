using Ecos.Effects;
using NUnit.Framework;

namespace Ecos.Tests
{
    /// <summary>Regras puras dos efeitos: superfície, batimento, quique, calor, síntese.</summary>
    public class EffectsRulesTests
    {
        [TestCase("Barrel_01", SurfaceKind.Metal)]
        [TestCase("wooden_crate_01", SurfaceKind.Wood)]
        [TestCase("plastic_crate_01", SurfaceKind.Plastic)]
        [TestCase("Poça", SurfaceKind.Water)]
        [TestCase("trashbag", SurfaceKind.Fabric)]
        [TestCase("cardboard_box_01", SurfaceKind.Fabric)]
        [TestCase("Vidro da vitrine", SurfaceKind.Glass)]
        [TestCase("old_tyre", SurfaceKind.Dirt)]
        [TestCase("Asphalt010_4x4_molhado", SurfaceKind.Concrete)]
        [TestCase("coisa sem nome", SurfaceKind.Concrete)]
        public void Superficie_PeloNome(string name, SurfaceKind expected)
        {
            Assert.AreEqual(expected, SurfaceMath.Classify(name));
        }

        [Test]
        public void Superficie_PrimeiraPistaQueBateVence_PorPrioridade()
        {
            // Material de metal num objeto "Poça" continua água (água tem prioridade).
            Assert.AreEqual(SurfaceKind.Water, SurfaceMath.Classify("Poça", "CorrugatedSteel005"));
            Assert.AreEqual(SurfaceKind.Metal, SurfaceMath.Classify(null, "", "CorrugatedSteel005"));
            Assert.AreEqual(SurfaceKind.Concrete, SurfaceMath.Classify(null));
        }

        [Test]
        public void Ricochete_SoEmAnguloRasoESuperficieDura()
        {
            Assert.AreEqual(0f, SurfaceMath.RicochetChance(SurfaceKind.Wood, 0f), 1e-5f);
            Assert.AreEqual(0f, SurfaceMath.RicochetChance(SurfaceKind.Metal, 1f), 1e-5f);
            Assert.Greater(SurfaceMath.RicochetChance(SurfaceKind.Metal, 0.1f), SurfaceMath.RicochetChance(SurfaceKind.Concrete, 0.1f));
        }

        [Test]
        public void Buraco_AguaECarneNaoGuardam()
        {
            Assert.IsFalse(SurfaceMath.LeavesHole(SurfaceKind.Water));
            Assert.IsFalse(SurfaceMath.LeavesHole(SurfaceKind.Flesh));
            Assert.IsTrue(SurfaceMath.LeavesHole(SurfaceKind.Concrete));
            Assert.GreaterOrEqual(SurfaceMath.DebrisCount(SurfaceKind.Metal, 0f), 1);
        }

        [Test]
        public void Coracao_SoBateAbaixoDoLimiarEAceleraPertoDaMorte()
        {
            Assert.AreEqual(0f, EffectsMath.HeartbeatInterval(0.5f));
            Assert.AreEqual(0f, EffectsMath.HeartbeatInterval(0f)); // morto não bate
            float leve = EffectsMath.HeartbeatInterval(0.3f);
            float grave = EffectsMath.HeartbeatInterval(0.05f);
            Assert.Greater(leve, grave);
            Assert.GreaterOrEqual(grave, 0.42f);
            Assert.Greater(EffectsMath.HeartbeatVolume(0.05f), EffectsMath.HeartbeatVolume(0.3f));
        }

        [Test]
        public void Capsula_QuicaPerdendoEnergiaEAssenta()
        {
            var (n, t) = EffectsMath.Bounce(-3f, 2f);
            Assert.Greater(n, 0f);
            Assert.Less(n, 3f);
            Assert.Less(t, 2f);
            var (n2, _) = EffectsMath.Bounce(-0.5f, 0f);
            Assert.AreEqual(0f, n2); // devagar: assenta
        }

        [Test]
        public void Cano_EsquentaComTiroEEsfria()
        {
            float h = 0f;
            for (int i = 0; i < 4; i++) h = EffectsMath.BarrelHeat(h, 0.35f, 0.6f, 0f, true);
            Assert.Greater(h, 1f);
            float cooled = EffectsMath.BarrelHeat(h, 0.35f, 0.6f, 10f, false);
            Assert.AreEqual(0f, cooled, 1e-5f);
            Assert.LessOrEqual(EffectsMath.BarrelHeat(2.9f, 1f, 0f, 0f, true), 3f);
        }

        [Test]
        public void Pool_Circular()
        {
            Assert.AreEqual(1, EffectsMath.NextIndex(0, 4));
            Assert.AreEqual(0, EffectsMath.NextIndex(3, 4));
            Assert.AreEqual(0, EffectsMath.NextIndex(5, 0));
        }

        [Test]
        public void Trovao_AtrasoPelaDistancia()
        {
            Assert.AreEqual(1f, EffectsMath.ThunderDelay(343f), 1e-4f);
            Assert.AreEqual(0f, EffectsMath.ThunderDelay(-5f));
        }

        [Test]
        public void BalaLenta_SoNoBulletTime()
        {
            Assert.AreEqual(0f, EffectsMath.SlowBulletSpeed(1f));
            Assert.Greater(EffectsMath.SlowBulletSpeed(0.3f), 0f);
            Assert.Less(EffectsMath.SlowBulletSpeed(0.1f), EffectsMath.SlowBulletSpeed(0.5f));
        }

        [Test]
        public void Abafado_AbreAteOFim()
        {
            Assert.AreEqual(650f, EffectsMath.MuffleCutoff(0f, 3f), 1e-3f);
            Assert.AreEqual(22000f, EffectsMath.MuffleCutoff(3f, 3f), 1e-3f);
            Assert.Less(EffectsMath.MuffleCutoff(1f, 3f), EffectsMath.MuffleCutoff(2f, 3f));
        }

        [Test]
        public void Sintese_TodosOsSonsSaemNoIntervaloENaoMudos()
        {
            foreach (SynthSound sound in System.Enum.GetValues(typeof(SynthSound)))
            {
                var data = SfxSynth.Generate(sound, 1);
                Assert.Greater(data.Length, 100, sound.ToString());
                float peak = 0f;
                foreach (var v in data)
                {
                    Assert.IsFalse(float.IsNaN(v), sound.ToString());
                    Assert.LessOrEqual(System.Math.Abs(v), 1f, sound.ToString());
                    peak = System.Math.Max(peak, System.Math.Abs(v));
                }
                Assert.Greater(peak, 0.1f, sound + " saiu mudo");
                Assert.AreEqual(0f, data[data.Length - 1], 0.05f, sound + " termina com estalo");
            }
        }

        [Test]
        public void Sintese_VariacaoMudaOSom()
        {
            var a = SfxSynth.Generate(SynthSound.ImpactMetal, 0);
            var b = SfxSynth.Generate(SynthSound.ImpactMetal, 2);
            bool differs = false;
            for (int i = 0; i < a.Length && !differs; i++) differs = System.Math.Abs(a[i] - b[i]) > 1e-3f;
            Assert.IsTrue(differs);
        }
    }
}
