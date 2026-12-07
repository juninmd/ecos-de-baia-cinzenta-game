using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Alavanca de um quebra-cabeça: E inverte ela e as ligadas (ver <see cref="LeverPuzzle"/>).</summary>
    public class LeverSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private LeverPuzzle puzzle;
        [SerializeField] private int index;
        [SerializeField] private Transform handle;

        public void Configure(LeverPuzzle owner, int i, Transform handleTransform) { puzzle = owner; index = i; handle = handleTransform; }

        public string Prompt => "Puxar alavanca";
        public bool CanInteract => puzzle != null && !puzzle.Solved;
        public void Interact(GameObject interactor) => puzzle.Toggle(index);

        public void Show(bool on)
        {
            if (handle != null) handle.localRotation = Quaternion.Euler(on ? -35f : 35f, 0f, 0f);
            var lamp = GetComponentInChildren<Light>();
            if (lamp != null) lamp.color = on ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.3f, 0.2f);
        }
    }
}
