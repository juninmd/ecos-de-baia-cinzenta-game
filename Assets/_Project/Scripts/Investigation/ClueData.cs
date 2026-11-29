using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Uma pista do caso (ex.: "Lentes no lugar dos olhos", "Pendrive na cabine telefônica").
    /// Crie via Assets ▸ Create ▸ Ecos ▸ Pista.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Pista", fileName = "Pista_")]
    public class ClueData : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea(3, 8)] public string description;
        [Tooltip("Capítulo do livro de onde a pista vem.")]
        public int sourceChapter = 1;
        public Sprite icon;
    }
}
