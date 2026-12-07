using System;
using System.Collections.Generic;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Dificuldade adaptativa escondida (como no primeiro Max Payne): morrer muito no mesmo trecho
    /// deixa os inimigos um pouco mais fracos; passar limpo os deixa mais duros. Escala do dano
    /// que o Gabo recebe, entre <see cref="Min"/> e <see cref="Max"/>.
    /// </summary>
    public class AdaptiveDifficulty
    {
        public float Scale { get; private set; } = 1f;
        public float Min = 0.6f, Max = 1.25f;
        public int DeathsInRow { get; private set; }

        public void OnPlayerDeath()
        {
            DeathsInRow++;
            Scale = Math.Max(Min, Scale - 0.08f * Math.Min(DeathsInRow, 3));
        }

        /// <summary>Passou um trecho (checkpoint). <paramref name="health01"/> = vida com que chegou.</summary>
        public void OnSectionCleared(float health01)
        {
            DeathsInRow = 0;
            if (health01 > 0.7f) Scale = Math.Min(Max, Scale + 0.05f);
            else if (health01 < 0.25f) Scale = Math.Max(Min, Scale - 0.03f);
        }
    }

    /// <summary>Estatísticas do capítulo e a nota final (S, A, B, C, D).</summary>
    public class ChapterStats
    {
        public float Seconds;
        public int Kills, Neutralized, Takedowns, Deaths, ShotsFired, ShotsHit, CluesFound, CluesTotal, Collectibles, CollectiblesTotal, Parries;

        public float Accuracy => ShotsFired <= 0 ? 1f : (float)ShotsHit / ShotsFired;

        /// <summary>
        /// Nota de 0 a 100: investigação pesa mais que tiro (é o foco do jogo), morrer custa,
        /// render/abater sem matar dá bônus. Tempo só conta como desempate leve.
        /// </summary>
        public float Score()
        {
            float clues = CluesTotal <= 0 ? 1f : (float)CluesFound / CluesTotal;
            float coll = CollectiblesTotal <= 0 ? 0f : (float)Collectibles / CollectiblesTotal;
            float s = 45f * clues + 15f * Accuracy + 10f * coll;
            s += Math.Min(15f, (Neutralized + Takedowns) * 3f) + Math.Min(5f, Parries);
            s += Seconds > 0f && Seconds < 900f ? 10f * (1f - Seconds / 900f) : 0f;
            s -= Math.Min(30f, Deaths * 6f);
            return Math.Clamp(s, 0f, 100f);
        }

        public static string Grade(float score) =>
            score >= 90f ? "S" : score >= 75f ? "A" : score >= 60f ? "B" : score >= 40f ? "C" : "D";
    }

    /// <summary>Conquistas locais: desbloqueiam uma vez; o progresso é contado por id.</summary>
    public class AchievementBook
    {
        public class Def { public string Id, Title, Description; public int Goal = 1; }

        private readonly Dictionary<string, Def> _defs = new();
        private readonly Dictionary<string, int> _progress = new();
        private readonly HashSet<string> _unlocked = new();
        public event Action<Def> Unlocked;

        public IEnumerable<Def> All => _defs.Values;
        public bool IsUnlocked(string id) => _unlocked.Contains(id);
        public int Progress(string id) => _progress.TryGetValue(id, out var v) ? v : 0;

        public AchievementBook Define(string id, string title, string description, int goal = 1)
        {
            _defs[id] = new Def { Id = id, Title = title, Description = description, Goal = Math.Max(1, goal) };
            return this;
        }

        public void Add(string id, int amount = 1)
        {
            if (!_defs.TryGetValue(id, out var def) || _unlocked.Contains(id)) return;
            int v = Progress(id) + amount;
            _progress[id] = v;
            if (v >= def.Goal) { _unlocked.Add(id); Unlocked?.Invoke(def); }
        }

        public string Serialize() => string.Join(",", _unlocked);

        public void Restore(string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            foreach (var id in data.Split(',')) if (_defs.ContainsKey(id)) _unlocked.Add(id);
        }
    }

    /// <summary>Bateria da lanterna: gasta ligada, recarrega devagar desligada, pisca quando fraca.</summary>
    public class Battery
    {
        public float Charge { get; private set; } = 1f;
        public float DrainPerSecond = 1f / 90f;
        public float RechargePerSecond = 1f / 40f;
        public bool Empty => Charge <= 0f;
        public bool Low => Charge < 0.2f;

        public void Tick(bool on, float dt)
        {
            Charge = on ? Math.Max(0f, Charge - DrainPerSecond * dt) : Math.Min(1f, Charge + RechargePerSecond * dt);
        }

        public void Add(float amount) => Charge = Math.Min(1f, Charge + Math.Max(0f, amount));

        /// <summary>Intensidade da luz: cheia acima de 20%, depois cai e falha (pisca) de vez em quando.</summary>
        public float Intensity(float time)
        {
            if (Empty) return 0f;
            if (!Low) return 1f;
            float flicker = MathF.Sin(time * 37f) * MathF.Sin(time * 11f) > 0.6f ? 0.2f : 1f;
            return (0.4f + 0.6f * Charge / 0.2f) * flicker;
        }
    }

    /// <summary>
    /// Regeneração em segmentos: a vida volta sozinha só até o topo do segmento atual
    /// (ex.: blocos de 20%) depois de um tempo sem apanhar. Analgésico continua sendo o que cura de verdade.
    /// </summary>
    public static class SegmentRegen
    {
        public static float Target(float current01, int segments)
        {
            if (segments <= 0) return current01;
            if (current01 <= 0f) return 0f;
            float size = 1f / segments;
            float top = MathF.Ceiling(current01 / size - 1e-4f) * size;
            return Math.Min(1f, top);
        }

        public static float Step(float current01, int segments, float sinceHit, float delay, float perSecond, float dt)
        {
            if (sinceHit < delay) return current01;
            float target = Target(current01, segments);
            return Math.Min(target, current01 + perSecond * dt);
        }
    }
}
