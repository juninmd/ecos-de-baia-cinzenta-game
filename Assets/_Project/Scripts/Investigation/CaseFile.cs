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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Ids restaurados do save (as pistas voltam como ids até a cena carregar os assets).
        private readonly HashSet<string> _ids = new();
        public IReadOnlyCollection<string> ClueIds => _ids;

        public bool Has(ClueData clue) => clue != null && (_clues.Contains(clue) || _ids.Contains(clue.id));

        public bool HasId(string id) => !string.IsNullOrEmpty(id) && _ids.Contains(id);

        public void RestoreIds(IEnumerable<string> ids)
        {
            foreach (var id in ids) if (!string.IsNullOrEmpty(id)) _ids.Add(id);
        }

        /// <summary>Devolve ao dossiê uma pista que já estava no save, sem avisar ninguém.</summary>
        public void Restore(ClueData clue)
        {
            if (clue == null || _clues.Contains(clue)) return;
            _clues.Add(clue);
            if (!string.IsNullOrEmpty(clue.id)) _ids.Add(clue.id);
        }

        public void Add(ClueData clue)
        {
            if (clue == null || Has(clue)) return;
            _clues.Add(clue);
            if (!string.IsNullOrEmpty(clue.id)) _ids.Add(clue.id);
            ClueAdded?.Invoke(clue);
        }
    }
}
