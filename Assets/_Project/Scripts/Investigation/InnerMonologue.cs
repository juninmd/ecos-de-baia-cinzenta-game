using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>Voz interna do Gabo: legenda curta embaixo, fila com prioridade (ver <see cref="MonologueQueue"/>).</summary>
    public class InnerMonologue : MonoBehaviour
    {
        public static InnerMonologue Instance { get; private set; }
        public MonologueQueue Queue { get; } = new MonologueQueue();

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            var gm = Ecos.Core.GameManager.Instance;
            if (gm != null && gm.State is Ecos.Core.GameState.Cutscene or Ecos.Core.GameState.Dialogue or Ecos.Core.GameState.Paused) return;
            Queue.Tick(Time.deltaTime);
        }

        private void OnGUI()
        {
            if (!Queue.Current.HasValue || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            var r = new Rect(HudTheme.W * 0.2f, HudTheme.H * 0.86f, HudTheme.W * 0.6f, 60);
            HudTheme.Text(r, Queue.Current.Value.Text, HudTheme.Style(20, HudTheme.Paper, FontStyle.Italic, TextAnchor.MiddleCenter, true));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
