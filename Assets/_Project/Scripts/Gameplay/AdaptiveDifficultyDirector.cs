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
    /// <summary>
    /// Liga a <see cref="AdaptiveDifficulty"/> ao jogo: morte do Gabo afrouxa, checkpoint com vida
    /// alta aperta. A escala multiplica o dano que ele recebe (encadeada no modificador da vida).
    /// </summary>
    public class AdaptiveDifficultyDirector : MonoBehaviour
    {
        public AdaptiveDifficulty Model { get; } = new AdaptiveDifficulty();
        private Health _health;

        private IEnumerator Start()
        {
            _health = PlayerRef.Get<Health>();
            if (_health == null) yield break;
            _health.Died += Model.OnPlayerDeath;
            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.Recorded += _ => Model.OnSectionCleared(_health.Pool.Normalized);
            yield return null;
            yield return null; // depois do MeleeCombat e da defesa perfeita
            var previous = _health.Modifier;
            _health.Modifier = info => (previous != null ? previous(info) : info.Amount) * Model.Scale;
        }
    }
}
