namespace Ecos.Core
{
    public enum GameState
    {
        Boot,
        Exploring,
        Investigating,
        Dialogue,
        Paused,
        Dead,
        /// <summary>Cena cinematográfica: jogador e inimigos parados, câmera da cutscene.</summary>
        Cutscene,
        /// <summary>Tela de fim de capítulo.</summary>
        ChapterEnd
    }
}
