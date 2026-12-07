using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Bilhete, jornal, ficha policial: E abre o texto na tela; Q ou E fecha. Vira entrada no diário.</summary>
    public class Readable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string noteId = "bilhete";
        [SerializeField] private string title = "Bilhete";
        [SerializeField, TextArea(4, 12)] private string body = "";
        private bool _open;
        private float _openedAt;
        public bool Read { get; private set; }

        public void Configure(string id, string heading, string text) { noteId = id; title = heading; body = text; }

        public string Prompt => $"Ler {title}";
        public bool CanInteract => true;

        public void Interact(GameObject interactor)
        {
            if (!ModalPanel.TryOpen(this)) return;
            _open = true;
            _openedAt = Time.unscaledTime;
            SfxBank.Ui();
            if (!Read) EventBus<NoteRead>.Publish(new NoteRead { Id = noteId, Title = title });
            Read = true;
            Ecos.Investigation.Journal.Instance?.Add(title, body);
        }

        private void Update()
        {
            if (!_open || Time.unscaledTime - _openedAt < 0.2f) return;
            if (GameplayInput.CancelPressed() || GameplayInput.ConfirmPressed()) { _open = false; ModalPanel.Close(this); }
        }

        private void OnGUI()
        {
            if (!_open || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            float w = 720f, h = 560f;
            var r = new Rect((HudTheme.W - w) / 2f, (HudTheme.H - h) / 2f, w, h);
            HudTheme.Fill(r, new Color(0.88f, 0.86f, 0.78f, 0.97f)); // papel
            HudTheme.Border(r, HudTheme.Ink, 2f);
            GUI.Label(new Rect(r.x + 40, r.y + 30, w - 80, 40), title, HudTheme.Style(26, HudTheme.Ink, FontStyle.Bold));
            GUI.Label(new Rect(r.x + 40, r.y + 84, w - 80, h - 150), body, HudTheme.Style(19, HudTheme.Ink, FontStyle.Normal, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(r.x + 40, r.yMax - 46, w - 80, 30), "E ou Q fecha", HudTheme.Style(14, new Color(0.3f, 0.3f, 0.3f)));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
