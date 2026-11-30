using Ecos.Dialogue;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class DialogueCursorTests
    {
        private static DialogueCursor Talk(params string[] texts)
        {
            var lines = new DialogueLine[texts.Length];
            for (int i = 0; i < texts.Length; i++) lines[i] = new DialogueLine("Gabo", texts[i]);
            return new DialogueCursor(lines);
        }

        [Test]
        public void Fala_ApareceLetraALetra()
        {
            var c = Talk("Chuva.");
            Assert.AreEqual(0, c.VisibleChars);
            c.Tick(2f / DialogueCursor.CharsPerSecond);
            Assert.AreEqual(2, c.VisibleChars);
            Assert.IsFalse(c.LineComplete);
            c.Tick(60f);
            Assert.AreEqual(6, c.VisibleChars, "Não mostra mais letras do que a fala tem");
            Assert.IsTrue(c.LineComplete);
        }

        [Test]
        public void PrimeiroToqueCompleta_SegundoPassaAdiante()
        {
            var c = Talk("Primeira fala.", "Segunda.");
            Assert.IsFalse(c.Advance(), "Toque no meio da fala só a completa: ninguém perde texto por pressa");
            Assert.AreEqual(0, c.Index);
            Assert.IsTrue(c.LineComplete);

            Assert.IsFalse(c.Advance());
            Assert.AreEqual(1, c.Index);
            Assert.AreEqual(0, c.VisibleChars, "A fala seguinte começa do zero");

            c.Tick(60f);
            Assert.IsTrue(c.Advance(), "Depois da última fala a conversa acaba");
            Assert.IsTrue(c.Finished);
            Assert.IsNull(c.Current);
        }

        [Test]
        public void ConversaVaziaOuNula_JaComecaTerminada()
        {
            Assert.IsTrue(new DialogueCursor(null).Finished);
            Assert.IsTrue(new DialogueCursor(new DialogueLine[0]).Advance());
            Assert.AreEqual(0, new DialogueCursor(null).VisibleChars);
        }

        [Test]
        public void FalaSemTexto_NaoTrava()
        {
            var c = new DialogueCursor(new[] { new DialogueLine("Silva", null), new DialogueLine("Gabo", "") });
            Assert.IsTrue(c.LineComplete, "Fala vazia já está completa");
            Assert.IsFalse(c.Advance());
            Assert.IsTrue(c.Advance());
        }

        [Test]
        public void TempoParadoOuNegativo_NaoMostraLetras()
        {
            var c = Talk("Chuva.");
            c.Tick(0f);
            c.Tick(-1f);
            Assert.AreEqual(0, c.VisibleChars);
        }
    }
}
