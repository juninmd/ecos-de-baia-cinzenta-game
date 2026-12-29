using System;
using Ecos.Audio;
using NUnit.Framework;

namespace Ecos.Tests
{
    /// <summary>Trilha sintetizada: emenda sem estalo, camadas do mesmo tamanho e tensão que responde à luta.</summary>
    public class NoirScoreTests
    {
        [TestCase(ScoreLayer.Pad)]
        [TestCase(ScoreLayer.Piano)]
        [TestCase(ScoreLayer.Pulse)]
        public void Camada_TamanhoCerto_NoVolume_ESemEstaloNaEmenda(ScoreLayer layer)
        {
            var data = NoirScoreSynth.Generate(layer);
            Assert.AreEqual(NoirScoreSynth.Samples, data.Length);
            float peak = 0f, step = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(data[i]));
                peak = Math.Max(peak, Math.Abs(data[i]));
                if (i > 0) step = Math.Max(step, Math.Abs(data[i] - data[i - 1]));
            }
            Assert.AreEqual(0.8f, peak, 1e-3f);
            // A volta do laço não pode saltar mais do que a própria música salta por dentro.
            Assert.LessOrEqual(Math.Abs(data[0] - data[data.Length - 1]), step);
            Assert.Less(step, 0.35f, "estalo no meio da camada");
        }

        [Test]
        public void Notas_LaQuatroQuarenta()
        {
            Assert.AreEqual(440.0, NoirScoreSynth.Pitch(69), 1e-9);
            Assert.AreEqual(220.0, NoirScoreSynth.Pitch(57), 1e-9);
        }

        [Test]
        public void Tensao_CalmaPressentimentoLutaChefe()
        {
            float calm = ScoreMath.Tension(0f, false);
            float hunch = ScoreMath.Tension(ScoreMath.Threat(6f, false), false);
            float fight = ScoreMath.Tension(ScoreMath.Threat(6f, true), false);
            float gang = ScoreMath.Tension(3f * ScoreMath.Threat(6f, true), false);
            Assert.AreEqual(0f, calm);
            Assert.Greater(hunch, calm);
            Assert.Less(hunch, 0.25f, "capanga distraído não liga o pulso");
            Assert.Greater(fight, 0.5f);
            Assert.Greater(gang, fight);
            Assert.AreEqual(1f, ScoreMath.Tension(0f, true));
        }

        [Test]
        public void Camadas_PianoSaiQuandoOPulsoEntra()
        {
            var calm = ScoreMath.Layers(0f);
            var fight = ScoreMath.Layers(1f);
            Assert.Greater(calm.piano, 0.5f);
            Assert.AreEqual(0f, calm.pulse);
            Assert.AreEqual(0f, fight.piano);
            Assert.AreEqual(1f, fight.pulse);
        }

        [Test]
        public void Tensao_SobeRapidoDesceDevagar_SemPassarDoAlvo()
        {
            float up = ScoreMath.Follow(0f, 1f, 1f), down = 1f - ScoreMath.Follow(1f, 0f, 1f);
            Assert.Greater(up, down * 3f);
            Assert.AreEqual(0.5f, ScoreMath.Follow(0.49f, 0.5f, 1f));
        }
    }
}
