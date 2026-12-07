using System;
using System.Collections.Generic;

namespace Ecos.Investigation
{
    /// <summary>
    /// Quadro de dedução: o jogador liga duas pistas; se o par for uma das conexões certas, nasce
    /// uma conclusão. Ligações erradas contam (pesam na nota). Sem MonoBehaviour (testável).
    /// </summary>
    public class DeductionBoard
    {
        public class Deduction
        {
            public string Id, ClueA, ClueB, Conclusion;
        }

        private readonly List<Deduction> _deductions = new();
        private readonly HashSet<string> _solved = new();
        public int WrongLinks { get; private set; }
        public IReadOnlyList<Deduction> All => _deductions;
        public event Action<Deduction> Solved;

        public DeductionBoard Add(string id, string clueA, string clueB, string conclusion)
        {
            _deductions.Add(new Deduction { Id = id, ClueA = clueA, ClueB = clueB, Conclusion = conclusion });
            return this;
        }

        public bool IsSolved(string id) => _solved.Contains(id);
        public int SolvedCount => _solved.Count;

        /// <summary>Tenta ligar duas pistas (ordem não importa). Devolve a dedução, ou null se errou.</summary>
        public Deduction Link(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) return null;
            foreach (var d in _deductions)
            {
                bool match = (d.ClueA == a && d.ClueB == b) || (d.ClueA == b && d.ClueB == a);
                if (!match) continue;
                if (_solved.Add(d.Id)) Solved?.Invoke(d);
                return d;
            }
            WrongLinks++;
            return null;
        }

        /// <summary>Deduções que já dá para fazer com as pistas que o jogador tem (dica do quadro).</summary>
        public int Available(ICollection<string> clues)
        {
            int n = 0;
            foreach (var d in _deductions)
                if (!_solved.Contains(d.Id) && clues.Contains(d.ClueA) && clues.Contains(d.ClueB)) n++;
            return n;
        }
    }

    /// <summary>Tom da pergunta no interrogatório.</summary>
    public enum Approach { Empathy, Pressure, Evidence }

    /// <summary>
    /// Interrogatório noir: o suspeito tem estresse (0..1) e confiança (0..1). Empatia sobe a
    /// confiança; pressão sobe o estresse; mostrar a prova certa na mentira certa quebra a mentira.
    /// Estresse alto demais: ele se fecha ("quero meu advogado"). Confissão com todas as mentiras
    /// quebradas ou confiança alta.
    /// </summary>
    public class Interrogation
    {
        public class Statement
        {
            public string Text;
            public bool IsLie;
            public string DisprovedBy; // id da pista que desmente
            public bool Broken;
        }

        public float Stress { get; private set; }
        public float Trust { get; private set; } = 0.3f;
        public bool ClosedUp { get; private set; }
        public bool Confessed { get; private set; }
        public int Mistakes { get; private set; }
        public readonly List<Statement> Statements = new();

        public Interrogation Say(string text, bool lie = false, string disprovedBy = null)
        {
            Statements.Add(new Statement { Text = text, IsLie = lie, DisprovedBy = disprovedBy });
            return this;
        }

        /// <summary>Reage a uma abordagem sobre uma fala. Devolve verdadeiro se avançou (mentira quebrada ou confiança).</summary>
        public bool Respond(int statementIndex, Approach approach, string evidenceId = null)
        {
            if (ClosedUp || Confessed || statementIndex < 0 || statementIndex >= Statements.Count) return false;
            var s = Statements[statementIndex];
            bool progress = false;
            switch (approach)
            {
                case Approach.Empathy:
                    Trust = Clamp01(Trust + (s.IsLie ? 0.05f : 0.15f));
                    Stress = Clamp01(Stress - 0.1f);
                    progress = !s.IsLie;
                    break;
                case Approach.Pressure:
                    Stress = Clamp01(Stress + (s.IsLie ? 0.2f : 0.3f));
                    Trust = Clamp01(Trust - 0.1f);
                    if (!s.IsLie) Mistakes++;
                    break;
                case Approach.Evidence:
                    if (s.IsLie && !s.Broken && evidenceId == s.DisprovedBy)
                    {
                        s.Broken = true;
                        Stress = Clamp01(Stress + 0.15f);
                        progress = true;
                    }
                    else
                    {
                        Mistakes++;
                        Trust = Clamp01(Trust - 0.2f);
                        Stress = Clamp01(Stress + 0.1f);
                    }
                    break;
            }
            if (Stress >= 1f) ClosedUp = true;
            else if (AllLiesBroken || Trust >= 0.95f) Confessed = true;
            return progress;
        }

        public bool AllLiesBroken
        {
            get
            {
                bool any = false;
                foreach (var s in Statements) { if (!s.IsLie) continue; any = true; if (!s.Broken) return false; }
                return any;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>Pista que só aparece/conta depois de outras (ex.: o pendrive depois da foto).</summary>
    public static class ClueGate
    {
        public static bool IsOpen(IEnumerable<string> required, ICollection<string> have)
        {
            if (required == null) return true;
            foreach (var r in required) if (!string.IsNullOrEmpty(r) && !have.Contains(r)) return false;
            return true;
        }
    }

    /// <summary>
    /// Análise demorada (segurar E na mancha de sangue, ler o bilhete queimado): o progresso
    /// sobe segurando e cai devagar soltando, para não perder tudo num tropeço.
    /// </summary>
    public class AnalysisProgress
    {
        public float Seconds { get; }
        public float Value { get; private set; }
        public bool Done => Value >= 1f;
        public float DecayPerSecond = 0.25f;
        public AnalysisProgress(float seconds) => Seconds = Math.Max(0.1f, seconds);

        public bool Tick(bool holding, float dt)
        {
            if (Done) return true;
            Value = holding ? Math.Min(1f, Value + dt / Seconds) : Math.Max(0f, Value - DecayPerSecond * dt);
            return Done;
        }
    }

    /// <summary>
    /// Reconstrução da cena: o jogador põe os eventos em ordem. Nota = fração de pares na ordem certa
    /// (meio certo vale meio ponto, como numa prova de detetive bem corrigida).
    /// </summary>
    public static class TimelineReconstruction
    {
        public static float Score(IList<string> answer, IList<string> truth)
        {
            if (truth == null || truth.Count < 2 || answer == null) return answer != null && truth != null && Same(answer, truth) ? 1f : 0f;
            var pos = new Dictionary<string, int>();
            for (int i = 0; i < answer.Count; i++) pos[answer[i]] = i;
            int ok = 0, total = 0;
            for (int i = 0; i < truth.Count; i++)
                for (int j = i + 1; j < truth.Count; j++)
                {
                    total++;
                    if (pos.TryGetValue(truth[i], out var a) && pos.TryGetValue(truth[j], out var b) && a < b) ok++;
                }
            return total == 0 ? 0f : (float)ok / total;
        }

        public static bool IsExact(IList<string> answer, IList<string> truth) => Same(answer, truth);

        private static bool Same(IList<string> a, IList<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }

    /// <summary>
    /// Acusação final: suspeito, motivo e meio. Cada acerto vale; acertar o suspeito sem provas
    /// (pistas de apoio) vale menos — no noir, intuição sem prova não fecha caso.
    /// </summary>
    public static class Accusation
    {
        public static float Score(string suspect, string motive, string means,
            string trueSuspect, string trueMotive, string trueMeans, int supportingClues, int neededClues)
        {
            float s = 0f;
            if (suspect == trueSuspect) s += 0.5f;
            if (motive == trueMotive) s += 0.25f;
            if (means == trueMeans) s += 0.25f;
            float proof = neededClues <= 0 ? 1f : Math.Min(1f, (float)supportingClues / neededClues);
            return s * (0.5f + 0.5f * proof);
        }

        public static string Verdict(float score) =>
            score >= 0.9f ? "Caso fechado" : score >= 0.6f ? "Convincente, mas com furos" :
            score >= 0.3f ? "O promotor não compra" : "Acusação errada";
    }
}
