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
    /// <summary>Conta o capítulo (tempo, abates, precisão, pistas, colecionáveis) para a nota final.</summary>
    public class ChapterStatsTracker : MonoBehaviour
    {
        public static ChapterStatsTracker Instance { get; private set; }
        public ChapterStats Stats { get; } = new ChapterStats();
        private readonly HashSet<Combatant> _dead = new();
        private float _nextPoll;
        private PerfectParry _parry;

        private void Awake() => Instance = this;
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            TakedownTarget.Performed -= OnTakedown;
            EnemyMorale.Neutralized -= OnNeutralized;
        }

        private void Start()
        {
            var health = PlayerRef.Get<Health>();
            if (health != null) health.Died += () => Stats.Deaths++;
            var arsenal = PlayerRef.Get<Arsenal>();
            if (arsenal != null) arsenal.Shot += (_, hit) => { Stats.ShotsFired++; if (hit) Stats.ShotsHit++; };
            _parry = PlayerRef.Get<PerfectParry>();
            TakedownTarget.Performed += OnTakedown;
            EnemyMorale.Neutralized += OnNeutralized;
            Stats.CluesTotal = FindObjectsByType<ClueObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length
                               + FindObjectsByType<AnalyzeSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length
                               + FindObjectsByType<InspectableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        private void OnTakedown(TakedownTarget t, bool silent) => Stats.Takedowns++;
        private void OnNeutralized(EnemyMorale m) => Stats.Neutralized++;

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State is GameState.Exploring or GameState.Dialogue or GameState.Investigating) Stats.Seconds += Time.unscaledDeltaTime;
            if (Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.5f;
            foreach (var c in Combatant.All)
                if (c != null && !c.Alive) _dead.Add(c);
            Stats.Kills = Mathf.Max(0, _dead.Count - Stats.Neutralized); // algemado sai da luta, mas não morreu
            Stats.CluesFound = CaseFile.Instance != null ? CaseFile.Instance.Clues.Count : 0;
            Stats.Collectibles = Collectible.Found;
            Stats.CollectiblesTotal = Collectible.All.Count;
            Stats.Parries = _parry != null ? _parry.Count : 0;
        }
    }
}
