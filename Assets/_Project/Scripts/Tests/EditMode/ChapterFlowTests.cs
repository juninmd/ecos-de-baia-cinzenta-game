using System;
using System.Collections.Generic;
using Ecos.Chapter;
using NUnit.Framework;

namespace Ecos.Tests
{
    /// <summary>Ordem dos checkpoints da história e o nome deles no save.</summary>
    public class ChapterFlowTests
    {
        [Test]
        public void TodoPonto_VaiEVoltaPeloNome_SemRepetir()
        {
            var seen = new HashSet<string>();
            foreach (StoryPoint point in Enum.GetValues(typeof(StoryPoint)))
            {
                string id = ChapterFlow.Id(point);
                Assert.IsTrue(seen.Add(id), id);
                Assert.IsTrue(ChapterFlow.TryParse(id, out var back));
                Assert.AreEqual(point, back);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("arena")] // save de versão anterior
        [TestCase("cap02_inicio")]
        public void NomeDesconhecido_ComecaDoZero(string id) => Assert.IsFalse(ChapterFlow.TryParse(id, out _));

        [Test]
        public void Barreira_SoFechadaNaInvestigacao()
        {
            foreach (StoryPoint point in Enum.GetValues(typeof(StoryPoint)))
                Assert.AreEqual(point != StoryPoint.Investigation, ChapterFlow.BarrierDown(point), point.ToString());
        }
    }
}
