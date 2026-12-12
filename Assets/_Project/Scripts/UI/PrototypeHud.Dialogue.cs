using Ecos.Dialogue;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Caixa de conversa: retrato canônico do Gabo (ou inicial para outros NPCs), nome e fala letra a letra.</summary>
    public partial class PrototypeHud
    {
        [SerializeField] private Texture2D gaboPortrait;

        /// <summary>Define o retrato do Gabo usado nos diálogos e no dossiê.</summary>
        public void ConfigurePortrait(Texture2D portrait) => gaboPortrait = portrait;

        /// <summary>Desenha a conversa; devolve falso se não há fala na tela.</summary>
        private bool DrawDialogue()
        {
            var runner = DialogueRunner.Instance;
            var cursor = runner != null ? runner.Cursor : null;
            var line = cursor?.Current;
            if (line == null) return false;

            float w = Mathf.Min(1040f, W - 120f);
            var panel = new Rect((W - w) * 0.5f, H - 224f, w, 172f);
            HudTheme.Panel(panel, 0.9f);
            Color tone = SpeakerColor(line.speaker);
            HudTheme.AccentTick(panel, tone);

            var portrait = new Rect(panel.x + 20f, panel.y + 20f, 100f, 132f);
            string speaker = line.speaker ?? "";
            Texture2D photo = PortraitFor(speaker);
            if (photo != null)
            {
                HudTheme.Fill(portrait, HudTheme.Ink);
                GUI.DrawTexture(portrait, photo, ScaleMode.ScaleAndCrop);
                HudTheme.Border(portrait, new Color(tone.r, tone.g, tone.b, 0.7f), 1.5f);
            }
            else
            {
                HudTheme.Fill(portrait, new Color(tone.r, tone.g, tone.b, 0.16f));
                HudTheme.Border(portrait, new Color(tone.r, tone.g, tone.b, 0.6f));
                GUI.Label(portrait, speaker.Length > 0 ? speaker.Substring(0, 1).ToUpperInvariant() : "?",
                    HudTheme.Style(44, tone, FontStyle.Bold, TextAnchor.MiddleCenter));
            }

            float tx = portrait.xMax + 18f;
            float tw = panel.xMax - tx - 20f;
            GUI.Label(new Rect(tx, panel.y + 16f, tw, 18f), speaker.ToUpperInvariant(),
                HudTheme.Style(14, tone, FontStyle.Bold));

            string text = line.text ?? "";
            text = text.Substring(0, Mathf.Clamp(cursor.VisibleChars, 0, text.Length));
            GUI.Label(new Rect(tx, panel.y + 42f, tw, 96f), text,
                HudTheme.Style(20, HudTheme.Paper, FontStyle.Normal, TextAnchor.UpperLeft, true));

            GUI.Label(new Rect(tx, panel.yMax - 26f, 120f, 16f), $"{cursor.Index + 1} / {cursor.Count}", _tiny);
            if (!cursor.LineComplete) return true;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, pulse);
            GUI.Label(new Rect(panel.xMax - 220f, panel.yMax - 26f, 200f, 16f), "[E] CONTINUAR",
                HudTheme.Style(13, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleRight));
            GUI.color = old;
            return true;
        }

        private Texture2D PortraitFor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            if (speaker.StartsWith("Gabo") || speaker.Contains("Moretti")) return gaboPortrait;
            return null;
        }

        private static Color SpeakerColor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return HudTheme.Dim;
            if (speaker.StartsWith("Gabo") || speaker.Contains("Moretti")) return HudTheme.Accent;
            if (speaker.Contains("Silva")) return new Color(0.5f, 0.72f, 1f);
            return HudTheme.Paper;
        }
    }
}
