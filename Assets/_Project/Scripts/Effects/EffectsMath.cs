using System;

namespace Ecos.Effects
{
    /// <summary>
    /// Contas puras dos efeitos (sem UnityEngine): batimento, quique da cápsula, calor do cano,
    /// pool circular e envelopes. Testadas em <c>Tests/EditMode/EffectsMathTests</c>.
    /// </summary>
    public static class EffectsMath
    {
        /// <summary>Próximo índice de um pool circular (recicla o mais antigo).</summary>
        public static int NextIndex(int current, int size) => size <= 0 ? 0 : (current + 1) % size;

        /// <summary>
        /// Intervalo entre batidas do coração, em segundos, pela fração de vida (0..1).
        /// Acima do limiar não bate (devolve 0). Perto da morte acelera até ~0.42 s (≈140 bpm).
        /// </summary>
        public static float HeartbeatInterval(float healthFraction, float threshold = 0.35f)
        {
            if (threshold <= 0f || healthFraction >= threshold || healthFraction <= 0f) return 0f;
            float danger = 1f - healthFraction / threshold; // 0 no limiar, 1 quase morto
            return Lerp(1.05f, 0.42f, danger);
        }

        /// <summary>Volume do batimento: mais alto quanto menos vida.</summary>
        public static float HeartbeatVolume(float healthFraction, float threshold = 0.35f)
        {
            if (threshold <= 0f || healthFraction >= threshold || healthFraction <= 0f) return 0f;
            return Lerp(0.25f, 0.85f, 1f - healthFraction / threshold);
        }

        /// <summary>
        /// Quique de uma cápsula no chão: a velocidade normal inverte e perde energia, a tangencial
        /// sofre atrito. Devolve (vNormal, vTangente) depois do quique. Abaixo de 0.35 m/s ela assenta.
        /// </summary>
        public static (float normal, float tangent) Bounce(float normalSpeed, float tangentSpeed,
            float restitution = 0.38f, float friction = 0.55f)
        {
            float n = -normalSpeed * Clamp01(restitution);
            float t = tangentSpeed * (1f - Clamp01(friction));
            if (Math.Abs(n) < 0.35f) n = 0f;
            return (n, t);
        }

        /// <summary>Calor do cano: sobe por tiro e esfria com o tempo. Acima de 1 sai fumaça.</summary>
        public static float BarrelHeat(float heat, float perShot, float coolPerSecond, float dt, bool fired)
        {
            heat = Math.Max(0f, heat - coolPerSecond * Math.Max(0f, dt));
            if (fired) heat += perShot;
            return Math.Min(heat, 3f);
        }

        /// <summary>Envelope de ataque/queda (0..1) usado nos sons e clarões sintetizados.</summary>
        public static float Envelope(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            if (attack > 0f && t < attack) return t / attack;
            return (float)Math.Exp(-(t - attack) * Math.Max(0.0001f, decay));
        }

        /// <summary>Atraso do trovão: o som anda ~343 m/s; o relâmpago, instantâneo.</summary>
        public static float ThunderDelay(float distanceMeters) => Math.Max(0f, distanceMeters) / 343f;

        /// <summary>
        /// Velocidade da bala visível no bullet time: lenta o bastante para ver, rápida o bastante
        /// para não atrasar o impacto (que já aconteceu). Em tempo normal, nem desenha (0).
        /// </summary>
        public static float SlowBulletSpeed(float timeScale, float normalSpeed = 340f)
        {
            if (timeScale >= 0.95f) return 0f;
            // Em 0.3 de tempo, ~35 m/s de mundo: cruza a rua em meio segundo real.
            return Math.Max(18f, normalSpeed * 0.1f * Math.Max(0.05f, timeScale) / 0.3f);
        }

        /// <summary>Corte do passa-baixa do zumbido pós-explosão: começa abafado e abre em <paramref name="seconds"/>.</summary>
        public static float MuffleCutoff(float elapsed, float seconds, float minHz = 650f, float maxHz = 22000f)
        {
            if (seconds <= 0f || elapsed >= seconds) return maxHz;
            float t = Clamp01(elapsed / seconds);
            // Abre devagar no começo e rápido no fim (o ouvido "volta").
            return minHz + (maxHz - minHz) * t * t * t;
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
