using System;

namespace Ecos.Audio
{
    /// <summary>Quanto de perigo há em volta e o que a música faz com isso. Contas puras.</summary>
    public static class ScoreMath
    {
        /// <summary>
        /// Peso de um inimigo vivo: em luta pesa muito e cai com a distância; parado e distraído, só um
        /// pressentimento quando está perto.
        /// </summary>
        public static float Threat(float distance, bool engaged, float reach = 22f)
        {
            float near = Clamp01(1f - distance / Math.Max(0.01f, reach));
            return engaged ? 0.35f + 0.4f * near : 0.18f * near;
        }

        /// <summary>Junta as ameaças (cada uma pesa menos que a anterior). Chefe em luta é sempre o máximo.</summary>
        public static float Tension(float threatSum, bool bossEngaged) =>
            bossEngaged ? 1f : Clamp01(1f - (float)Math.Exp(-1.6f * Math.Max(0f, threatSum)));

        /// <summary>Sobe rápido (a luta começou) e desce devagar (o susto demora a passar).</summary>
        public static float Follow(float current, float target, float deltaTime, float risePerSecond = 0.6f, float fallPerSecond = 0.1f)
        {
            float step = (target > current ? risePerSecond : fallPerSecond) * Math.Max(0f, deltaTime);
            return Math.Abs(target - current) <= step ? target : current + Math.Sign(target - current) * step;
        }

        /// <summary>Volume de cada camada: colchão sempre, piano na calma, pulso só com perigo.</summary>
        public static (float pad, float piano, float pulse) Layers(float tension)
        {
            float t = Clamp01(tension);
            return (0.55f + 0.25f * t, 0.75f * Clamp01(1f - t * 1.6f), Clamp01((t - 0.25f) / 0.55f));
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
