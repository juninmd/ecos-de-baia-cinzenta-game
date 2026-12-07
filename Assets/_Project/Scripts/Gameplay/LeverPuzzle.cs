using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Quebra-cabeça de alavancas ligadas em cadeia: todas ligadas destrava a porta.</summary>
    public class LeverPuzzle : MonoBehaviour
    {
        [SerializeField] private string puzzleId = "alavancas";
        [SerializeField] private LeverSwitch[] levers = new LeverSwitch[0];
        [SerializeField] private bool[] initial = { true, false, true, false };
        [SerializeField] private Door door;
        private SwitchPuzzle _puzzle;

        public bool Solved => P.Solved;
        private SwitchPuzzle P => _puzzle ??= new SwitchPuzzle(initial, SwitchPuzzle.ChainLinks(initial.Length));

        public void Configure(string id, LeverSwitch[] switches, bool[] start, Door target)
        {
            puzzleId = id; levers = switches; initial = start; door = target; _puzzle = null;
        }

        private void Start() => Refresh();

        public void Toggle(int i)
        {
            P.Toggle(i);
            SfxBank.Reload();
            Refresh();
            if (!P.Solved) return;
            door?.Unlock();
            EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = puzzleId });
            TutorialHints.Instance?.Once("puzzle_" + puzzleId, "Um estalo atrás da parede. Algo destravou.");
        }

        private void Refresh()
        {
            for (int i = 0; i < levers.Length && i < P.Count; i++) if (levers[i] != null) levers[i].Show(P.IsOn(i));
        }
    }
}
