using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Examinar objeto na mão (isqueiro, carteira, lente): E abre, segurar clique/RT e mover gira o
    /// objeto. Virar o lado com o detalhe escondido para a câmera revela a pista. Q fecha.
    /// </summary>
    public class InspectableObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClueData clue;
        [SerializeField] private Vector3 detailNormal = Vector3.back; // lado do detalhe, no espaço do objeto
        [SerializeField] private string title = "Objeto";

        private GameObject _copy;
        private bool _open;
        private float _revealAt = -1f;

        public void Configure(ClueData data, string heading, Vector3 detailSide) { clue = data; title = heading; detailNormal = detailSide; }

        public string Prompt => $"Examinar {title}";
        public bool CanInteract => !_open && clue != null && (CaseFile.Instance == null || !CaseFile.Instance.Has(clue));

        public void Interact(GameObject interactor)
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null || !ModalPanel.TryOpen(this)) return;
            _open = true;
            _revealAt = -1f;
            _copy = Instantiate(gameObject);
            Destroy(_copy.GetComponent<InspectableObject>());
            foreach (var c in _copy.GetComponentsInChildren<Collider>()) Destroy(c);
            _copy.transform.SetParent(cam.transform, false);
            _copy.transform.localPosition = new Vector3(0f, 0f, 0.8f);
            _copy.transform.localRotation = Quaternion.Euler(10f, 160f, 0f);
            float size = 0f;
            foreach (var r in _copy.GetComponentsInChildren<Renderer>()) size = Mathf.Max(size, r.bounds.size.magnitude);
            float s = size > 0.01f ? 0.35f / size : 1f;
            _copy.transform.localScale = transform.lossyScale * s;
        }

        private void Update()
        {
            if (!_open) return;
            var cam = UnityEngine.Camera.main;
            if (GameplayInput.CancelPressed() || cam == null) { Close(); return; }
            if (GameplayInput.TurnHeld())
            {
                _copy.transform.Rotate(cam.transform.up, -GameplayInput.MouseX() * 2f, Space.World);
                _copy.transform.Rotate(cam.transform.right, GameplayInput.MouseY() * 2f, Space.World);
            }
            Vector3 n = _copy.transform.TransformDirection(detailNormal.normalized);
            float dot = Vector3.Dot(n, -cam.transform.forward);
            if (_revealAt < 0f && DetectiveMath.DetailFacing(dot))
            {
                _revealAt = Time.unscaledTime;
                CaseFile.Instance?.Add(clue);
                SfxBank.Ui();
            }
            if (_revealAt > 0f && Time.unscaledTime - _revealAt > 2.5f) Close();
        }

        private void Close()
        {
            _open = false;
            if (_copy != null) Destroy(_copy);
            ModalPanel.Close(this);
        }

        private void OnGUI()
        {
            if (!_open || Event.current.type != EventType.Repaint) return;
            HudTheme.BeginScaled();
            HudTheme.Text(new Rect(0, HudTheme.H * 0.12f, HudTheme.W, 34), title.ToUpperInvariant(), HudTheme.Style(22, HudTheme.Accent, FontStyle.Bold, TextAnchor.MiddleCenter));
            string tip = _revealAt > 0f && clue != null ? $"Encontrado: {clue.title}" : "Segure clique e mova o mouse para girar · Q fecha";
            HudTheme.Text(new Rect(0, HudTheme.H * 0.82f, HudTheme.W, 30), tip, HudTheme.Style(16, _revealAt > 0f ? HudTheme.Good : HudTheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter));
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
