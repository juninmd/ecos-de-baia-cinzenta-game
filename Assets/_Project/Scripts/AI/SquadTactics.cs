using System.Collections.Generic;

namespace Ecos.AI
{
    public enum SquadRole { Assault, Flanker, Suppressor, Holder }

    /// <summary>
    /// Esquadrão de capangas: memória comum (onde o Gabo foi visto por último) e papéis
    /// distribuídos para que não ataquem todos de frente. Sem MonoBehaviour (testável).
    /// </summary>
    public class SquadTactics
    {
        private readonly List<object> _members = new();
        public Blackboard Board { get; } = new Blackboard();
        public IReadOnlyList<object> Members => _members;

        public void Join(object member) { if (!_members.Contains(member)) _members.Add(member); }
        public void Leave(object member) => _members.Remove(member);

        /// <summary>
        /// Papel por posição na lista: 1º ataca, 2º flanqueia, 3º dá cobertura (supressão),
        /// os demais seguram posição e revezam. Com um só, ele ataca.
        /// </summary>
        public SquadRole RoleOf(object member)
        {
            int i = _members.IndexOf(member);
            if (i < 0) return SquadRole.Holder;
            return (i % 4) switch
            {
                0 => SquadRole.Assault,
                1 => SquadRole.Flanker,
                2 => SquadRole.Suppressor,
                _ => SquadRole.Holder,
            };
        }

        /// <summary>Um membro viu o Gabo: todos sabem onde.</summary>
        public void ReportSighting(float x, float y, float z, float time)
        {
            Board.Set("lastSeenX", x);
            Board.Set("lastSeenY", y);
            Board.Set("lastSeenZ", z);
            Board.Set("lastSeenTime", time);
            Board.Set("alerted", true);
        }

        public bool Alerted => Board.Get("alerted", false);

        public bool TryLastSeen(out float x, out float y, out float z)
        {
            x = Board.Get("lastSeenX", 0f);
            y = Board.Get("lastSeenY", 0f);
            z = Board.Get("lastSeenZ", 0f);
            return Board.Has("lastSeenTime");
        }
    }
}
