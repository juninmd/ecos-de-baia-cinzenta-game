using System.Collections;
using Ecos.Audio;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Porta com dobradiça: abre girando com suavização. Pode estar trancada por chave (item),
    /// por fechadura (arrombar com grampo), por código ou por um quebra-cabeça (destrava por código).
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public enum LockKind { None, Key, Lockpick, Remote }

        [SerializeField] private string doorId = "porta";
        [SerializeField] private Transform hinge;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float seconds = 0.8f;
        [SerializeField] private Ease ease = Ease.OutBack;
        [SerializeField] private LockKind lockKind = LockKind.None;
        [SerializeField] private string keyId = "chave";
        [SerializeField, Range(0f, 180f)] private float lockSweetSpot = 120f;

        private float _t; // 0 fechada .. 1 aberta
        private bool _open;
        private bool _locked;
        private Quaternion _closedRot;

        public bool Locked => _locked;
        public bool IsOpen => _open;
        public LockKind Kind => lockKind;
        public string Id => doorId;

        public void Configure(string id, Transform hingeTransform, LockKind kind, string key = "chave", float sweetSpot = 120f)
        {
            doorId = id;
            hinge = hingeTransform;
            lockKind = kind;
            keyId = key;
            lockSweetSpot = sweetSpot;
        }

        private void Awake()
        {
            if (hinge == null) hinge = transform;
            _closedRot = hinge.localRotation;
            _locked = lockKind != LockKind.None;
        }

        public string Prompt
        {
            get
            {
                if (!_locked) return _open ? "Fechar" : "Abrir";
                return lockKind switch
                {
                    LockKind.Key => HasKey ? "Destrancar" : "Trancada (precisa de chave)",
                    LockKind.Lockpick => "Arrombar fechadura",
                    _ => "Trancada",
                };
            }
        }

        private bool HasKey => PlayerInventory.Instance != null && PlayerInventory.Instance.Items.Has(keyId);

        public bool CanInteract => true;

        public void Interact(GameObject interactor)
        {
            if (_locked)
            {
                if (lockKind == LockKind.Key && HasKey) { Unlock(); Toggle(); }
                else if (lockKind == LockKind.Lockpick) LockpickMinigame.Begin(this, lockSweetSpot);
                else SfxBank.Blocked();
                return;
            }
            Toggle();
        }

        /// <summary>Destranca por fora (alavancas, teclado, fechadura arrombada).</summary>
        public void Unlock()
        {
            if (!_locked) return;
            _locked = false;
            SfxBank.Reload(); // clique metálico
        }

        public void Toggle()
        {
            _open = !_open;
            StopAllCoroutines();
            StartCoroutine(Swing(_open ? 1f : 0f));
            if (_open) EventBus<DoorOpened>.Publish(new DoorOpened { Id = doorId });
            Ecos.AI.NoiseSystem.Emit(transform.position, 4f, Ecos.AI.NoiseKind.Impact, gameObject);
        }

        private IEnumerator Swing(float target)
        {
            float start = _t;
            float dur = Mathf.Max(0.05f, seconds);
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                _t = Mathf.Lerp(start, target, e / dur);
                Apply(target > start ? Easing.Evaluate(ease, _t) : Easing.Evaluate(Ease.OutCubic, _t));
                yield return null;
            }
            _t = target;
            Apply(target);
        }

        private void Apply(float k) => hinge.localRotation = _closedRot * Quaternion.Euler(0f, openAngle * k, 0f);
    }
}
