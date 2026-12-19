using System.Collections;
using System.Collections.Generic;
using Ecos.AI;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using Ecos.Save;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Conquistas do jogo, salvas no PlayerPrefs (fora do save do capítulo).</summary>
    public class AchievementTracker : MonoBehaviour
    {
        private const string PrefsKey = "ecos.conquistas";
        public static AchievementTracker Instance { get; private set; }
        public AchievementBook Book { get; } = new AchievementBook();
        public AchievementBook.Def LastUnlocked { get; private set; }
        public float LastUnlockedAt { get; private set; } = -99f;

        private void Awake()
        {
            Instance = this;
            Book.Define("sombra", "Sombra do beco", "Abata 3 capangas sem ser visto.", 3)
                .Define("algemas", "Pelo livro", "Algeme um capanga rendido.")
                .Define("parry", "Tempo é tudo", "Faça 5 defesas perfeitas.", 5)
                .Define("leitor", "Rato de arquivo", "Leia 3 bilhetes.", 3)
                .Define("arrombador", "Mão leve", "Arrombe uma fechadura.")
                .Define("dedutivo", "Elementar", "Faça uma dedução no quadro.")
                .Define("confissao", "Sala escura", "Arranque uma confissão.")
                .Define("recortes", "Arquivo morto", "Ache todos os recortes de jornal.")
                .Define("barril", "Fogos de artifício", "Derrube 2 capangas com um barril.");
            Book.Restore(PlayerPrefs.GetString(PrefsKey, ""));
            Book.Unlocked += d =>
            {
                LastUnlocked = d;
                LastUnlockedAt = Time.unscaledTime;
                PlayerPrefs.SetString(PrefsKey, Book.Serialize());
                PlayerPrefs.Save();
            };
        }

        private void OnEnable()
        {
            EventBus<EnemyTakenDown>.Subscribe(OnTakedown);
            EventBus<ParryLanded>.Subscribe(OnParry);
            EventBus<NoteRead>.Subscribe(OnNote);
            EventBus<PuzzleSolved>.Subscribe(OnPuzzle);
            EventBus<ItemCollected>.Subscribe(OnItem);
            EnemyMorale.Neutralized += OnCuffed;
        }

        private void OnDisable()
        {
            EventBus<EnemyTakenDown>.Unsubscribe(OnTakedown);
            EventBus<ParryLanded>.Unsubscribe(OnParry);
            EventBus<NoteRead>.Unsubscribe(OnNote);
            EventBus<PuzzleSolved>.Unsubscribe(OnPuzzle);
            EventBus<ItemCollected>.Unsubscribe(OnItem);
            EnemyMorale.Neutralized -= OnCuffed;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnTakedown(EnemyTakenDown e)
        {
            if (!e.Silent) return;
            Book.Add("sombra");
            Journal.Instance?.Objectives.Complete("furtivo");
        }

        private void OnParry(ParryLanded _) => Book.Add("parry");
        private void OnNote(NoteRead _) => Book.Add("leitor");
        private void OnPuzzle(PuzzleSolved p) { if (p.Id.StartsWith("fechadura_")) Book.Add("arrombador"); }
        private void OnCuffed(EnemyMorale _) => Book.Add("algemas");

        private void OnItem(ItemCollected i)
        {
            if (!i.Id.StartsWith("recorte") || Collectible.Found < Collectible.All.Count) return;
            Book.Add("recortes");
            Journal.Instance?.Objectives.Complete("recortes");
        }

        private int _checkedJournalEntries = -1;

        private void Update()
        {
            var j = Journal.Instance;
            if (j == null) return;
            if (!Book.IsUnlocked("dedutivo") && FindDeductions() > 0) Book.Add("dedutivo");
            if (Book.IsUnlocked("confissao")) return;
            var entries = j.Log.Entries;
            if (entries.Count == _checkedJournalEntries) return;
            _checkedJournalEntries = entries.Count;
            for (int i = entries.Count - 1; i >= 0; i--)
                if (entries[i].Title.StartsWith("Confissão")) { Book.Add("confissao"); break; }
        }

        private DeductionBoardScreen _board;
        private int FindDeductions()
        {
            if (_board == null) _board = FindAnyObjectByType<DeductionBoardScreen>();
            return _board != null ? _board.Board.SolvedCount : 0;
        }

        /// <summary>Barril: chamado por quem detonar (conta quantos capangas caíram na explosão).</summary>
        public void ReportBarrelKills(int kills) { if (kills >= 2) Book.Add("barril"); }
    }
}
