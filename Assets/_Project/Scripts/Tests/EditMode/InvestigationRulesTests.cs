using System.Collections.Generic;
using Ecos.Investigation;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class InvestigationRulesTests
    {
        [Test]
        public void Deducao_ParCertoEmQualquerOrdem_ErroConta()
        {
            var b = new DeductionBoard().Add("d1", "lentes", "transmissor", "transmitem").Add("d2", "sangue", "pegadas", "trazido");
            string solved = null;
            b.Solved += d => solved = d.Id;
            Assert.IsNull(b.Link("lentes", "pegadas"));
            Assert.AreEqual(1, b.WrongLinks);
            Assert.AreEqual("d1", b.Link("transmissor", "lentes").Id);
            Assert.AreEqual("d1", solved);
            Assert.IsNull(b.Link("lentes", "lentes"));
            Assert.AreEqual(1, b.Available(new HashSet<string> { "sangue", "pegadas", "lentes", "transmissor" }), "d1 já foi");
        }

        [Test]
        public void Interrogatorio_ProvaCertaQuebraMentiraEConfessa()
        {
            var i = new Interrogation().Say("verdade").Say("mentira 1", true, "pegadas").Say("mentira 2", true, "isqueiro");
            Assert.IsFalse(i.Respond(1, Approach.Evidence, "isqueiro"), "prova errada");
            Assert.AreEqual(1, i.Mistakes);
            Assert.IsTrue(i.Respond(1, Approach.Evidence, "pegadas"));
            Assert.IsFalse(i.Confessed);
            Assert.IsTrue(i.Respond(2, Approach.Evidence, "isqueiro"));
            Assert.IsTrue(i.Confessed);
            Assert.IsFalse(i.Respond(0, Approach.Empathy), "acabou");
        }

        [Test]
        public void Interrogatorio_PressaoDemaisFecha_EmpatiaAcalma()
        {
            var i = new Interrogation().Say("verdade");
            i.Respond(0, Approach.Empathy);
            Assert.Greater(i.Trust, 0.3f);
            for (int k = 0; k < 4; k++) i.Respond(0, Approach.Pressure);
            Assert.IsTrue(i.ClosedUp);
            Assert.AreEqual(4, i.Mistakes, "pressionar quem fala a verdade é erro");
        }

        [Test]
        public void PortaoDePista_AnaliseELinhaDoTempo()
        {
            Assert.IsTrue(ClueGate.IsOpen(new[] { "a", "b" }, new HashSet<string> { "a", "b", "c" }));
            Assert.IsFalse(ClueGate.IsOpen(new[] { "a", "z" }, new HashSet<string> { "a" }));
            Assert.IsTrue(ClueGate.IsOpen(null, new HashSet<string>()));

            var a = new AnalysisProgress(2f) { DecayPerSecond = 0.5f };
            a.Tick(true, 1f);
            Assert.AreEqual(0.5f, a.Value, 1e-4f);
            a.Tick(false, 0.5f);
            Assert.AreEqual(0.25f, a.Value, 1e-4f, "soltar esvazia devagar");
            Assert.IsTrue(a.Tick(true, 2f));

            var truth = new[] { "chegou", "discutiu", "morreu", "arrastado" };
            Assert.AreEqual(1f, TimelineReconstruction.Score(truth, truth));
            Assert.IsTrue(TimelineReconstruction.IsExact(truth, truth));
            Assert.AreEqual(0f, TimelineReconstruction.Score(new[] { "arrastado", "morreu", "discutiu", "chegou" }, truth));
            float meio = TimelineReconstruction.Score(new[] { "discutiu", "chegou", "morreu", "arrastado" }, truth);
            Assert.AreEqual(5f / 6f, meio, 1e-4f);
        }

        [Test]
        public void Acusacao_IntuicaoSemProvaValeMenos()
        {
            float comProva = Accusation.Score("vigia", "vinganca", "lentes", "vigia", "vinganca", "lentes", 3, 3);
            float semProva = Accusation.Score("vigia", "vinganca", "lentes", "vigia", "vinganca", "lentes", 0, 3);
            Assert.AreEqual(1f, comProva, 1e-4f);
            Assert.AreEqual(0.5f, semProva, 1e-4f);
            Assert.AreEqual("Caso fechado", Accusation.Verdict(comProva));
            Assert.AreEqual("Acusação errada", Accusation.Verdict(0f));
        }

        [Test]
        public void Objetivos_ForaDeOrdemFicaMarcado_OpcionalAParte()
        {
            var t = new ObjectiveTracker().Add("a", "A").Add("b", "B").Add("c", "C").Add("x", "X", optional: true);
            Assert.AreEqual("a", t.Current.Id);
            Assert.IsTrue(t.Complete("b"));
            Assert.AreEqual("a", t.Current.Id, "b fica guardado");
            Assert.IsTrue(t.Complete("a"));
            Assert.AreEqual("c", t.Current.Id, "pula o b já feito");
            Assert.IsFalse(t.Complete("b"), "não conclui duas vezes");
            Assert.IsTrue(t.Complete("x"));
            Assert.IsTrue(t.Optional[0].Done);
            t.Complete("c");
            Assert.IsTrue(t.AllDone);
            Assert.AreEqual(1f, t.Progress);
        }

        [Test]
        public void Diario_SemRepetir()
        {
            var j = new JournalLog();
            Assert.IsTrue(j.Add("Corpo", "lentes", 1f));
            Assert.IsFalse(j.Add("Corpo", "outra", 2f));
            Assert.IsFalse(j.Add("", "x", 2f));
            Assert.AreEqual(1, j.Entries.Count);
        }

        [Test]
        public void Monologo_PrioridadeRespiroESemRepetir()
        {
            var q = new MonologueQueue { Gap = 1f };
            q.Enqueue("baixa", "b", 0, 2f);
            q.Enqueue("alta", "a", 5, 2f);
            Assert.IsFalse(q.Enqueue("alta", "a", 5));
            q.Tick(0.1f);
            Assert.AreEqual("alta", q.Current.Value.Id);
            q.Tick(2f);
            Assert.IsFalse(q.Current.HasValue);
            q.Tick(0.5f);
            Assert.IsFalse(q.Current.HasValue, "respiro");
            q.Tick(0.6f);
            q.Tick(0.01f);
            Assert.AreEqual("baixa", q.Current.Value.Id);
            Assert.IsFalse(q.Enqueue("alta", "a"), "já dita");
        }

        [Test]
        public void ModoDetetive_OndaRealceEPegadas()
        {
            Assert.AreEqual(0f, DetectiveMath.PulseRadius(0f, 18f, 1f));
            Assert.AreEqual(18f, DetectiveMath.PulseRadius(2f, 18f, 1f));
            Assert.Greater(DetectiveMath.PulseRadius(0.5f, 18f, 1f), 9f, "desacelera no fim");
            Assert.AreEqual(0f, DetectiveMath.Highlight(10f, 5f, 1f));
            Assert.AreEqual(1f, DetectiveMath.Highlight(3f, 5f, 1f));
            Assert.AreEqual(0.5f, DetectiveMath.Highlight(3f, 5f, 5.5f, 6f), 1e-4f);
            Assert.AreEqual(3, DetectiveMath.NextVisibleFootprint(2, 9, 4f));
            Assert.AreEqual(-1, DetectiveMath.NextVisibleFootprint(2, 9, 10f));
            Assert.AreEqual(-1, DetectiveMath.NextVisibleFootprint(8, 9, 1f));
            Assert.IsTrue(DetectiveMath.DetailFacing(0.9f));
            Assert.IsFalse(DetectiveMath.DetailFacing(0.5f));
        }
    }
}
