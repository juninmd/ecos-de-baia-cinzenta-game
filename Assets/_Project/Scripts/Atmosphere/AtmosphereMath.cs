using System.Collections.Generic;
using Ecos.Level;
using UnityEngine;

namespace Ecos.Atmosphere
{
    /// <summary>Contas da atmosfera por zona, sem MonoBehaviour (testável).</summary>
    public static class AtmosphereMath
    {
        /// <summary>1 dentro da caixa, 0 a <paramref name="falloff"/> metros dela, suave no meio.</summary>
        public static float Weight(Vector3 point, Vector3 center, Vector3 size, float falloff)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(point.x - center.x) - size.x * 0.5f);
            float dy = Mathf.Max(0f, Mathf.Abs(point.y - center.y) - size.y * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs(point.z - center.z) - size.z * 0.5f);
            float d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d <= 0f) return 1f;
            if (falloff <= 0f || d >= falloff) return 0f;
            float t = 1f - d / falloff;
            return t * t * (3f - 2f * t);
        }

        public static MoodSettings Lerp(MoodSettings a, MoodSettings b, float t) => new()
        {
            Fog = Color.Lerp(a.Fog, b.Fog, t),
            FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
            Ambient = Color.Lerp(a.Ambient, b.Ambient, t),
            Moon = Mathf.Lerp(a.Moon, b.Moon, t),
            Interior = Mathf.Lerp(a.Interior, b.Interior, t),
            Rain = Mathf.Lerp(a.Rain, b.Rain, t),
            RoofRain = Mathf.Lerp(a.RoofRain, b.RoofRain, t),
            Wind = Mathf.Lerp(a.Wind, b.Wind, t),
            City = Mathf.Lerp(a.City, b.City, t),
            RainCutoff = Mathf.Lerp(a.RainCutoff, b.RainCutoff, t),
        };

        /// <summary>
        /// Clima num ponto: parte do clima base e aplica cada zona pelo peso, abertas antes das cobertas
        /// (dentro de uma sala no beco, quem manda é a sala).
        /// </summary>
        public static MoodSettings Sample(Mood baseMood, IReadOnlyList<ZoneSpec> zones, Vector3 point)
        {
            var result = Moods.Get(baseMood);
            for (int pass = 0; pass < 2; pass++)
                foreach (var z in zones)
                    if (z.Roofed == (pass == 1))
                        result = Lerp(result, Moods.Get(z.Mood), Weight(point, z.Center, z.Size, z.Falloff));
            return result;
        }

        /// <summary>Fração a andar neste quadro para chegar suave ao alvo, igual em qualquer FPS.</summary>
        public static float Approach(float sharpness, float deltaTime) =>
            1f - Mathf.Exp(-Mathf.Max(0f, sharpness) * Mathf.Max(0f, deltaTime));
    }
}
