using Ecos.Effects;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    /// <summary>Geometria dos efeitos que usa Vector3 (só roda no editor).</summary>
    public class EffectsGeometryTests
    {
        [Test]
        public void Raspao_PontoMaisPertoDoSegmento()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(10f, 0f, 0f);
            Assert.AreEqual(new Vector3(4f, 0f, 0f), EnemyShotFx.ClosestPointOnSegment(a, b, new Vector3(4f, 3f, 0f)));
            Assert.AreEqual(a, EnemyShotFx.ClosestPointOnSegment(a, b, new Vector3(-5f, 1f, 0f)));
            Assert.AreEqual(b, EnemyShotFx.ClosestPointOnSegment(a, b, new Vector3(50f, 1f, 0f)));
            Assert.AreEqual(a, EnemyShotFx.ClosestPointOnSegment(a, a, new Vector3(1f, 1f, 1f)));
        }
    }
}
