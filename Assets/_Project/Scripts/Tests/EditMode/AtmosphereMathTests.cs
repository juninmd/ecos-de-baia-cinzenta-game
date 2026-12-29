using System.Collections.Generic;
using Ecos.Atmosphere;
using Ecos.Level;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    /// <summary>Mistura de clima por zona.</summary>
    public class AtmosphereMathTests
    {
        private static readonly Vector3 Size = new(10f, 4f, 10f);
        private static readonly Vector3 Origin = new(0f, 0f, 0f);

        [Test]
        public void Peso_UmDentro_ZeroForaDaTransicao_SuaveNoMeio()
        {
            Assert.AreEqual(1f, AtmosphereMath.Weight(new Vector3(4.9f, 0f, 0f), Origin, Size, 2f));
            Assert.AreEqual(0.5f, AtmosphereMath.Weight(new Vector3(6f, 0f, 0f), Origin, Size, 2f), 1e-4f);
            Assert.AreEqual(0f, AtmosphereMath.Weight(new Vector3(7.1f, 0f, 0f), Origin, Size, 2f));
            Assert.AreEqual(0f, AtmosphereMath.Weight(new Vector3(5.01f, 0f, 0f), Origin, Size, 0f));
        }

        [Test]
        public void SalaNoBeco_MandaASala_EmQualquerOrdem()
        {
            var alley = new ZoneSpec { Mood = Mood.Alley, Center = Origin, Size = new Vector3(40f, 10f, 40f), Falloff = 2f };
            var room = new ZoneSpec { Mood = Mood.Warehouse, Center = Origin, Size = Size, Falloff = 1f, Roofed = true };
            var expected = Moods.Get(Mood.Warehouse);
            foreach (var zones in new[] { new List<ZoneSpec> { alley, room }, new List<ZoneSpec> { room, alley } })
            {
                var got = AtmosphereMath.Sample(Mood.Street, zones, Origin);
                Assert.AreEqual(expected.RoofRain, got.RoofRain, 1e-5f);
                Assert.AreEqual(1f, got.Interior, 1e-5f);
            }
        }

        [Test]
        public void LongeDeTudo_ValeOClimaBase()
        {
            var zones = new List<ZoneSpec> { new() { Mood = Mood.Warehouse, Center = Origin, Size = Size, Falloff = 1f, Roofed = true } };
            var got = AtmosphereMath.Sample(Mood.Street, zones, new Vector3(100f, 0f, 0f));
            Assert.AreEqual(Moods.Get(Mood.Street).FogDensity, got.FogDensity);
        }

        [Test]
        public void ChuvaSoNaRua_TelhadoSoCoberto()
        {
            foreach (Mood mood in System.Enum.GetValues(typeof(Mood)))
            {
                var m = Moods.Get(mood);
                if (m.Interior > 0.5f)
                {
                    Assert.Greater(m.RoofRain, m.Rain, mood.ToString());
                    Assert.Less(m.RainCutoff, 3000f, mood.ToString());
                }
                else Assert.Greater(m.Rain, m.RoofRain, mood.ToString());
                Assert.Greater(m.FogDensity, 0f, mood.ToString());
            }
        }

        [Test]
        public void Aproximacao_IndependeDoFps()
        {
            float one = AtmosphereMath.Approach(2f, 0.1f), left = 1f;
            for (int i = 0; i < 10; i++) left *= 1f - AtmosphereMath.Approach(2f, 0.01f);
            Assert.AreEqual(one, 1f - left, 1e-4f);
            Assert.AreEqual(0f, AtmosphereMath.Approach(2f, 0f));
        }
    }
}
