using System;

namespace Ecos.Weapons
{
    /// <summary>Parte da arma que a skin pinta.</summary>
    public enum SkinRole { Metal, Grip, Accent }

    /// <summary>
    /// Contas das skins, sem MonoBehaviour e sem cor da Unity (só floats), para testar fora do editor.
    /// Os modelos low-poly da Quaternius têm um material por parte (metal cinza, cabo marrom, detalhe);
    /// a cor original diz qual papel cada material faz.
    /// </summary>
    public static class SkinMath
    {
        /// <summary>Papel do material pela cor original (RGB 0..1).</summary>
        public static SkinRole Classify(float r, float g, float b)
        {
            float max = Math.Max(r, Math.Max(g, b));
            float min = Math.Min(r, Math.Min(g, b));
            float sat = max <= 0.0001f ? 0f : (max - min) / max;
            if (sat < 0.22f) return SkinRole.Metal;          // cinza, preto, branco: aço
            float hue = Hue(r, g, b, max, min);
            if (hue >= 8f && hue <= 50f) return SkinRole.Grip; // marrons e laranjas: madeira, couro
            return SkinRole.Accent;
        }

        private static float Hue(float r, float g, float b, float max, float min)
        {
            float d = max - min;
            if (d <= 0.0001f) return 0f;
            float h;
            if (max == r) h = 60f * (((g - b) / d) % 6f);
            else if (max == g) h = 60f * ((b - r) / d + 2f);
            else h = 60f * ((r - g) / d + 4f);
            return h < 0f ? h + 360f : h;
        }

        /// <summary>Nome do estado de conservação (desgaste 0 = nova, 1 = destruída).</summary>
        public static string WearTier(float wear)
        {
            float w = Clamp01(wear);
            if (w < 0.07f) return "Nova de fábrica";
            if (w < 0.15f) return "Pouco usada";
            if (w < 0.38f) return "Testada na rua";
            if (w < 0.45f) return "Bem gasta";
            return "Veterana do porto";
        }

        /// <summary>Quanto a cor escurece e puxa para a ferrugem com o desgaste (0..0.55).</summary>
        public static float GrimeAmount(float wear) => Clamp01(wear) * 0.55f;

        /// <summary>Brilho do metal gasto: a arma usada perde o polimento.</summary>
        public static float WornSmoothness(float smoothness, float wear) =>
            Clamp01(smoothness) * (1f - 0.7f * Clamp01(wear));

        /// <summary>Mistura linear de um canal de cor.</summary>
        public static float Mix(float a, float b, float t) => a + (b - a) * Clamp01(t);

        /// <summary>Desgaste da arma depois de N tiros: sobe devagar e para no teto da skin.</summary>
        public static float WearAfterShots(float startWear, int shots, float maxWear) =>
            Math.Min(Clamp01(maxWear), Clamp01(startWear) + Math.Max(0, shots) * 0.00025f);

        /// <summary>Skin liberada pelas baixas feitas com a arma.</summary>
        public static bool Unlocked(int kills, int requiredKills) => requiredKills <= 0 || kills >= requiredKills;

        /// <summary>Índice da próxima skin liberada depois de <paramref name="current"/>; volta ao começo.</summary>
        public static int NextUnlocked(int current, int[] requiredKills, int kills)
        {
            if (requiredKills == null || requiredKills.Length == 0) return 0;
            for (int i = 1; i <= requiredKills.Length; i++)
            {
                int idx = (current + i) % requiredKills.Length;
                if (Unlocked(kills, requiredKills[idx])) return idx;
            }
            return Math.Max(0, Math.Min(current, requiredKills.Length - 1));
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
