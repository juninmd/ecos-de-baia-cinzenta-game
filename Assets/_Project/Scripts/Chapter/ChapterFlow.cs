namespace Ecos.Chapter
{
    /// <summary>Pontos de retorno do Capítulo 1, na ordem da história.</summary>
    public enum StoryPoint { Investigation, Alley, Warehouse, Boss, Booth }

    /// <summary>
    /// A história é linear: um caminho só, com checkpoint no começo de cada etapa. Aqui mora a ordem deles e
    /// o nome gravado no save. Regras puras.
    /// </summary>
    public static class ChapterFlow
    {
        // O nome vai para o arquivo de save: não renomeie (o save antigo deixaria de abrir), só acrescente.
        private static readonly string[] Ids =
            { "cap01_investigacao", "cap01_beco", "cap01_galpao", "cap01_vigia", "cap01_cabine" };

        public static string Id(StoryPoint point) => Ids[(int)point];

        /// <summary>Lê o nome do save. Falso se for vazio, de outro capítulo ou de uma versão antiga.</summary>
        public static bool TryParse(string id, out StoryPoint point)
        {
            int i = System.Array.IndexOf(Ids, id);
            point = i < 0 ? StoryPoint.Investigation : (StoryPoint)i;
            return i >= 0;
        }

        /// <summary>A partir da luta no beco, a barreira da polícia já caiu.</summary>
        public static bool BarrierDown(StoryPoint point) => point >= StoryPoint.Alley;
    }
}
