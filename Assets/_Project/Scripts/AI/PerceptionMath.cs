using System;

namespace Ecos.AI
{
    /// <summary>
    /// Contas de visão e audição dos inimigos, sem MonoBehaviour (testáveis).
    /// O cone de visão segue o FieldOfView de Sebastian Lague (MIT): ângulo até o alvo menor que
    /// metade do campo e distância dentro do raio (a linha de visão é conferida pelo componente).
    /// O resto é do Ecos: visão periférica mais lenta, escuro e agachado escondem.
    /// </summary>
    public static class PerceptionMath
    {
        /// <summary>
        /// Quanto o inimigo enxerga o alvo neste quadro, de 0 (nada) a 1 (de frente, perto, no claro).
        /// </summary>
        /// <param name="angleDeg">Ângulo entre a frente do inimigo e a direção ao alvo.</param>
        /// <param name="distance">Distância até o alvo.</param>
        /// <param name="fovDeg">Campo de visão total (ex.: 110°).</param>
        /// <param name="range">Alcance da visão.</param>
        /// <param name="light">Luz no alvo, 0 (breu) a 1 (sob o poste).</param>
        /// <param name="crouched">Alvo agachado: some mais longe.</param>
        public static float Visibility(float angleDeg, float distance, float fovDeg, float range, float light, bool crouched)
        {
            if (range <= 0f || distance > range || angleDeg > fovDeg * 0.5f) return 0f;
            float distFactor = 1f - distance / range;               // perto pesa mais
            float half = Math.Max(1f, fovDeg * 0.5f);
            float angleFactor = 1f - 0.6f * (angleDeg / half);        // canto do olho: 40%
            float lightFactor = 0.25f + 0.75f * Clamp01(light);       // breu ainda deixa ver de perto
            float pose = crouched ? 0.55f : 1f;
            return Clamp01(distFactor * 1.4f) * angleFactor * lightFactor * pose;
        }

        /// <summary>Volume percebido de um barulho a uma distância (cai com a distância e com paredes).</summary>
        public static float HeardLoudness(float loudness, float distance, int wallsBetween = 0)
        {
            if (loudness <= 0f) return 0f;
            float radius = loudness; // "loudness" já é em metros de alcance
            if (distance >= radius) return 0f;
            float v = 1f - distance / radius;
            return Clamp01(v * MathF.Pow(0.45f, Math.Max(0, wallsBetween)));
        }

        /// <summary>Alcance do barulho dos passos do Gabo (metros) conforme a velocidade e a postura.</summary>
        public static float FootstepNoise(float speed, bool crouched, bool sprinting)
        {
            if (speed < 0.3f) return 0f;
            float r = 2f + speed * 1.2f;
            if (sprinting) r *= 1.6f;
            if (crouched) r *= 0.35f;
            return r;
        }

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>Estado de alerta de um inimigo, do jeito dos jogos furtivos.</summary>
    public enum Awareness { Unaware, Suspicious, Searching, Alerted }

    /// <summary>
    /// Medidor de suspeita (0..1): enche ao ver/ouvir o Gabo, esvazia devagar. Passa de
    /// "desconfiado" (meio) a "alerta" (cheio); perdido o alvo, vira "procurando" por um tempo.
    /// </summary>
    public class AwarenessMeter
    {
        public float Value { get; private set; }
        public Awareness State { get; private set; } = Awareness.Unaware;
        public float SuspiciousAt = 0.35f;
        public float FillRate = 1.6f;      // por segundo com visibilidade 1
        public float DecayRate = 0.12f;    // por segundo sem estímulo
        public float SearchSeconds = 8f;
        private float _searchLeft;

        public event Action<Awareness> Changed;

        public void Tick(float visibility, float heard, float dt)
        {
            float stimulus = Math.Max(visibility, heard * 0.7f);
            if (State == Awareness.Alerted)
            {
                if (stimulus > 0.05f) { Value = 1f; return; }
                Set(Awareness.Searching);
                _searchLeft = SearchSeconds;
                return;
            }

            if (stimulus > 0f) Value = PerceptionMath.Clamp01(Value + stimulus * FillRate * dt);
            else Value = PerceptionMath.Clamp01(Value - DecayRate * dt);

            if (Value >= 1f) { Set(Awareness.Alerted); return; }
            if (State == Awareness.Searching)
            {
                _searchLeft -= dt;
                if (_searchLeft <= 0f) { Value = Math.Min(Value, SuspiciousAt * 0.5f); Set(Awareness.Unaware); }
                return;
            }
            Set(Value >= SuspiciousAt ? Awareness.Suspicious : Awareness.Unaware);
        }

        /// <summary>Alerta na hora (tiro perto, aliado gritou, levou golpe).</summary>
        public void ForceAlert()
        {
            Value = 1f;
            Set(Awareness.Alerted);
        }

        /// <summary>Viu algo estranho (corpo de aliado): vasculha sem ainda ter visto o Gabo.</summary>
        public void StartSearch()
        {
            if (State == Awareness.Alerted) return;
            Value = Math.Max(Value, SuspiciousAt);
            _searchLeft = SearchSeconds;
            Set(Awareness.Searching);
        }

        public void Reset()
        {
            Value = 0f;
            _searchLeft = 0f;
            Set(Awareness.Unaware);
        }

        private void Set(Awareness s)
        {
            if (s == State) return;
            State = s;
            Changed?.Invoke(s);
        }
    }

    public enum PatrolMode { Loop, PingPong, Once }

    /// <summary>Rota de patrulha por índices de pontos, com espera em cada ponto.</summary>
    public class PatrolRoute
    {
        public int Count { get; }
        public PatrolMode Mode { get; }
        public int Index { get; private set; }
        public bool Finished { get; private set; }
        private int _dir = 1;

        public PatrolRoute(int count, PatrolMode mode = PatrolMode.Loop, int start = 0)
        {
            Count = Math.Max(0, count);
            Mode = mode;
            Index = Count == 0 ? 0 : Math.Clamp(start, 0, Count - 1);
        }

        /// <summary>Vai para o próximo ponto e devolve o índice novo.</summary>
        public int Advance()
        {
            if (Count <= 1 || Finished) return Index;
            int next = Index + _dir;
            switch (Mode)
            {
                case PatrolMode.Loop:
                    Index = (next % Count + Count) % Count;
                    break;
                case PatrolMode.PingPong:
                    if (next >= Count || next < 0) { _dir = -_dir; next = Index + _dir; }
                    Index = next;
                    break;
                default:
                    if (next >= Count) { Finished = true; return Index; }
                    Index = next;
                    break;
            }
            return Index;
        }
    }

    /// <summary>Geometria de busca e flanco no plano (x, z), sem Vector3 (testável).</summary>
    public static class TacticsMath
    {
        /// <summary>
        /// Pontos para vasculhar em volta do último lugar onde o Gabo foi visto: espiral que
        /// abre a cada volta, começando pelo lado para onde ele ia.
        /// </summary>
        public static (float x, float z)[] SearchPoints(float cx, float cz, float headingDeg, int count, float radius)
        {
            var pts = new (float, float)[Math.Max(0, count)];
            for (int i = 0; i < pts.Length; i++)
            {
                float t = (i + 1f) / Math.Max(1, pts.Length);
                float ang = (headingDeg + i * 137.5f) * MathF.PI / 180f; // ângulo de ouro: espalha
                float r = radius * (0.35f + 0.65f * t);
                pts[i] = (cx + MathF.Sin(ang) * r, cz + MathF.Cos(ang) * r);
            }
            return pts;
        }

        /// <summary>
        /// Ponto de flanco: ao lado do alvo, perpendicular à linha inimigo→alvo, no lado indicado
        /// (+1 direita, -1 esquerda), a <paramref name="distance"/> do alvo.
        /// </summary>
        public static (float x, float z) FlankPoint(float ex, float ez, float tx, float tz, int side, float distance)
        {
            float dx = tx - ex, dz = tz - ez;
            float len = MathF.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f) return (tx + distance * Math.Sign(side == 0 ? 1 : side), tz);
            dx /= len; dz /= len;
            // perpendicular no plano: (dz, -dx) é a direita de quem olha para (dx, dz)
            float s = side >= 0 ? 1f : -1f;
            return (tx + dz * distance * s, tz - dx * distance * s);
        }

        /// <summary>Escolhe o lado do flanco que tem menos aliados (para não flanquear em fila).</summary>
        public static int PickFlankSide(int alliesRight, int alliesLeft) => alliesRight <= alliesLeft ? 1 : -1;
    }

    /// <summary>
    /// Moral do capanga: cai com a vida baixa, aliados mortos e o Gabo em bullet time; sobe com
    /// aliados por perto. Abaixo de um limite ele foge; mais baixo ainda e sob a mira, se rende.
    /// </summary>
    public static class MoraleMath
    {
        public static float Morale(float health01, int alliesAlive, int alliesDead, bool playerInFocus)
        {
            float m = 0.4f + 0.6f * PerceptionMath.Clamp01(health01);
            m += 0.08f * Math.Min(alliesAlive, 4);
            m -= 0.15f * Math.Min(alliesDead, 4);
            if (playerInFocus) m -= 0.1f;
            return PerceptionMath.Clamp01(m);
        }

        public static bool ShouldFlee(float morale, bool isBoss) => !isBoss && morale < 0.25f;

        public static bool ShouldSurrender(float morale, bool aimedAt, float distance, bool isBoss) =>
            !isBoss && aimedAt && distance < 9f && morale < 0.35f;
    }
}
