using System;
using UnityEngine;

namespace Ecos.Dialogue
{
    /// <summary>Uma fala: quem diz e o que diz.</summary>
    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        [TextArea(2, 4)] public string text;

        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }
}
