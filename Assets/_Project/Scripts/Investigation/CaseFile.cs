using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>
    /// Dossiê do caso: pistas coletadas pelo Gabo nesta sessão.
    /// </summary>
    public class CaseFile : MonoBehaviour
    {
        public static CaseFile Instance { get; private set; }

        private readonly List<ClueData> _clues = new();
        public IReadOnlyList<ClueData> Clues => _clues;

        public event Action<ClueData> ClueAdded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        public bool Has(ClueData clue) => _clues.Contains(clue);

        public void Add(ClueData clue)
        {
            if (clue == null || Has(clue)) return;
            _clues.Add(clue);
            ClueAdded?.Invoke(clue);
        }
    }
}
