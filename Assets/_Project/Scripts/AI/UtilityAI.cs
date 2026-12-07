using System;
using System.Collections.Generic;

namespace Ecos.AI
{
    /// <summary>Formato da curva de resposta de uma consideração (entrada 0..1 → nota 0..1).</summary>
    public enum CurveShape { Linear, Quadratic, InverseQuadratic, Logistic, Step }

    /// <summary>
    /// Uma consideração da IA de utilidade: lê um número do contexto, normaliza e passa por uma curva.
    /// Ideia adaptada do Unity-Utility-AI (adammyhre, domínio público/Unlicense) e da técnica
    /// "Infinite Axis Utility" (Dave Mark), reescrita sem ScriptableObject/AnimationCurve.
    /// </summary>
    public class Consideration
    {
        public string Name;
        public Func<float> Input;
        public CurveShape Shape = CurveShape.Linear;
        public bool Invert;
        public float Steepness = 10f, Midpoint = 0.5f;

        public float Score()
        {
            float x = Clamp01(Input != null ? Input() : 0f);
            if (Invert) x = 1f - x;
            return Clamp01(Evaluate(Shape, x, Steepness, Midpoint));
        }

        public static float Evaluate(CurveShape shape, float x, float steep = 10f, float mid = 0.5f) => shape switch
        {
            CurveShape.Quadratic => x * x,
            CurveShape.InverseQuadratic => 1f - (1f - x) * (1f - x),
            CurveShape.Logistic => 1f / (1f + MathF.Exp(-steep * (x - mid))),
            CurveShape.Step => x >= mid ? 1f : 0f,
            _ => x,
        };

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>Uma escolha (atacar, flanquear, recarregar, fugir) com suas considerações.</summary>
    public class UtilityOption
    {
        public string Name;
        public float Weight = 1f;
        public readonly List<Consideration> Considerations = new();
        public Action Execute;

        public UtilityOption(string name, float weight = 1f) { Name = name; Weight = weight; }
        public UtilityOption With(Consideration c) { Considerations.Add(c); return this; }

        /// <summary>
        /// Multiplica as notas e corrige o "castigo" de ter muitas considerações
        /// (fator de compensação do Dave Mark): 0,9 · 0,9 · 0,9 não deve perder para 0,8 sozinho.
        /// </summary>
        public float Score()
        {
            if (Considerations.Count == 0) return Weight;
            float score = 1f;
            foreach (var c in Considerations)
            {
                score *= c.Score();
                if (score <= 0f) return 0f;
            }
            float mod = 1f - 1f / Considerations.Count;
            float makeUp = (1f - score) * mod;
            score += makeUp * score;
            return score * Weight;
        }
    }

    public class UtilitySelector
    {
        public readonly List<UtilityOption> Options = new();
        /// <summary>Bônus para a escolha atual: evita trocar de ideia a cada quadro por 1%.</summary>
        public float Inertia = 0.1f;
        public UtilityOption Current { get; private set; }

        public UtilitySelector Add(UtilityOption o) { Options.Add(o); return this; }

        public UtilityOption Pick()
        {
            UtilityOption best = null;
            float bestScore = float.MinValue;
            foreach (var o in Options)
            {
                float s = o.Score();
                if (o == Current) s += Inertia;
                if (s > bestScore) { bestScore = s; best = o; }
            }
            Current = best;
            return best;
        }
    }
}
