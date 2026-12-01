using Ecos.UI;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class HintMathTests
    {
        [Test]
        public void Dica_SoDisparaUmaVez()
        {
            Assert.IsTrue(HintMath.ShouldFire(false, true));
            Assert.IsFalse(HintMath.ShouldFire(true, true), "já mostrada não repete");
            Assert.IsFalse(HintMath.ShouldFire(false, false), "condição falsa não mostra");
        }

        [Test]
        public void Dica_EntraESaiSuave()
        {
            Assert.AreEqual(0f, HintMath.Alpha(0f, 0f, 4f), 1e-4f);
            Assert.AreEqual(0.5f, HintMath.Alpha(0.1f, 0f, 4f), 1e-4f, "entra em 0,2 s");
            Assert.AreEqual(1f, HintMath.Alpha(2f, 0f, 4f), 1e-4f);
            Assert.AreEqual(0.5f, HintMath.Alpha(3.75f, 0f, 4f), 1e-4f, "sai nos últimos 0,5 s");
            Assert.AreEqual(0f, HintMath.Alpha(4.1f, 0f, 4f), 1e-4f);
        }
    }
}
