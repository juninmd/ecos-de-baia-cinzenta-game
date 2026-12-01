using Ecos.Fx;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class AudioPitchMathTests
    {
        [Test]
        public void Audio_NoBulletTimeDesceOTom()
        {
            Assert.AreEqual(1f, AudioPitchMath.PitchFor(1f), 1e-4f);
            Assert.AreEqual(AudioPitchMath.MinPitch, AudioPitchMath.PitchFor(0f), 1e-4f);
            Assert.AreEqual(0.685f, AudioPitchMath.PitchFor(0.3f), 1e-4f);
            Assert.Less(AudioPitchMath.PitchFor(0.3f), AudioPitchMath.PitchFor(0.7f));
        }

        [Test]
        public void Audio_NuncaGraveDemais()
        {
            Assert.AreEqual(AudioPitchMath.MinPitch, AudioPitchMath.PitchFor(-1f), 1e-4f);
            Assert.AreEqual(1f, AudioPitchMath.PitchFor(2f), 1e-4f, "acima de tempo normal o tom não sobe");
            Assert.AreEqual(0.8f, AudioPitchMath.PitchFor(0.2f, 0.75f), 1e-4f, "tom mínimo é configurável");
        }
    }
}
