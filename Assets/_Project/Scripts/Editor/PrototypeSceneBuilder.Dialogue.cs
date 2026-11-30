using Ecos.Dialogue;

namespace Ecos.Editor
{
    /// <summary>Falas do exame de cada pista do capítulo 1, adaptadas do livro.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static DialogueLine[] BodyLines => Lines(
            "Gabo", "Não há olhos. As órbitas foram preenchidas por duas lentes de câmera antigas, analógicas.",
            "Gabo", "Cortes curtos, bordas sobrepostas. Parece lâmina, não laser. Quem montou isso precisou vedar a pele.",
            "Oficial Silva", "O que isso significa, senhor?",
            "Gabo", "Selante biológico. Pode vir de clínica, de estoque roubado, de revenda. Sem o lote, ainda não temos fornecedor.");

        private static DialogueLine[] TransmitterLines => Lines(
            "Gabo", "Um fio fino sai da nuca até um módulo sob a gola. A luz pulsa quando a lente ajusta o foco.",
            "Gabo", "Elas ainda estão ativas. Pode estar gravando. Pode ter alguém do outro lado.",
            "Gabo", "Corto a alimentação e isolo as pontas. Quem assistia agora sabe a hora exata em que a polícia apagou a tela.");

        private static DialogueLine[] PhotoLines => Lines(
            "Oficial Silva", "Tem mais uma coisa, inspetor. Estava no bolso da jaqueta dele. Eu usei luvas, juro.",
            "Gabo", "Papel fotográfico de verdade. Um parque ensolarado, coisa que não existe em Baía Cinzenta há décadas.",
            "Gabo", "O menino com o sorvete sou eu. E o homem atrás dele, desfocado... é o meu pai.",
            "Oficial Silva", "O senhor também?",
            "Gabo", "Eu e meu pai. Escreva os dois nomes. E chame a detetive Cruz para examinar o transmissor.");

        /// <summary>Monta as falas a partir de pares "quem fala", "o que diz".</summary>
        private static DialogueLine[] Lines(params string[] speakerThenText)
        {
            var lines = new DialogueLine[speakerThenText.Length / 2];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = new DialogueLine(speakerThenText[i * 2], speakerThenText[i * 2 + 1]);
            return lines;
        }
    }
}
