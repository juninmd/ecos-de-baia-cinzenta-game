using Ecos.Level;
using UnityEngine;

namespace Ecos.Atmosphere
{
    /// <summary>Tudo o que muda no ar quando o Gabo troca de lugar. Cores em sRGB, como no seletor da Unity.</summary>
    public struct MoodSettings
    {
        public Color Fog;
        public float FogDensity;
        public Color Ambient;
        /// <summary>Luz da lua (direcional).</summary>
        public float Moon;
        /// <summary>Peso do volume de pós "interior" (0 = rua, 1 = galpão).</summary>
        public float Interior;
        /// <summary>Volumes 0..1 das camadas de som ambiente.</summary>
        public float Rain, RoofRain, Wind, City;
        /// <summary>Corte do passa-baixa da chuva lá fora, em Hz.</summary>
        public float RainCutoff;
    }

    /// <summary>Receitas de clima. Mexa aqui para mudar a cara de um tipo de lugar no jogo inteiro.</summary>
    public static class Moods
    {
        public static MoodSettings Get(Mood mood) => mood switch
        {
            // Beco: mais fechado, mais escuro e com névoa mais densa que a rua.
            Mood.Alley => new MoodSettings
            {
                Fog = new Color(0.085f, 0.115f, 0.165f), FogDensity = 0.034f, Ambient = new Color(0.26f, 0.3f, 0.38f),
                Moon = 0.4f, Interior = 0f, Rain = 0.5f, RoofRain = 0.08f, Wind = 0.14f, City = 0.75f, RainCutoff = 9000f
            },
            // Galpão: preto quente, chuva só no telhado, cidade longe.
            Mood.Warehouse => new MoodSettings
            {
                Fog = new Color(0.07f, 0.075f, 0.09f), FogDensity = 0.018f, Ambient = new Color(0.27f, 0.275f, 0.31f),
                Moon = 0.15f, Interior = 1f, Rain = 0.2f, RoofRain = 0.6f, Wind = 0.1f, City = 0.35f, RainCutoff = 1100f
            },
            Mood.Office => new MoodSettings
            {
                Fog = new Color(0.085f, 0.08f, 0.08f), FogDensity = 0.012f, Ambient = new Color(0.32f, 0.3f, 0.285f),
                Moon = 0.1f, Interior = 1f, Rain = 0.16f, RoofRain = 0.42f, Wind = 0.05f, City = 0.25f, RainCutoff = 800f
            },
            Mood.Rooftop => new MoodSettings
            {
                Fog = new Color(0.13f, 0.165f, 0.23f), FogDensity = 0.018f, Ambient = new Color(0.33f, 0.38f, 0.46f),
                Moon = 0.8f, Interior = 0f, Rain = 0.6f, RoofRain = 0f, Wind = 0.5f, City = 1f, RainCutoff = 20000f
            },
            _ => new MoodSettings
            {
                Fog = new Color(0.105f, 0.14f, 0.2f), FogDensity = 0.024f, Ambient = new Color(0.29f, 0.335f, 0.42f),
                Moon = 0.55f, Interior = 0f, Rain = 0.55f, RoofRain = 0f, Wind = 0.22f, City = 1f, RainCutoff = 20000f
            }
        };
    }
}
