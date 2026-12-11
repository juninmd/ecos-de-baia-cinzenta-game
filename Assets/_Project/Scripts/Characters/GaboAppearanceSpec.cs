using System;

namespace Ecos.Characters
{
    /// <summary>
    /// Especificação canônica da aparência de Gabriel "Gabo" Moretti, fiel ao livro
    /// (<c>juninmd/ecos-de-baia-cinzenta/docs/personagens/gabriel-gabo-moretti.md</c> e retratos oficiais):
    /// 35 anos, 1,75 m, sem chapéu, cabelo escuro desgrenhado e oleoso, barba cheia com fios grisalhos
    /// precoces, olheiras severas, cicatriz fina na sobrancelha esquerda, sobretudo bege manchado de
    /// fuligem aberto sobre camisa social branca amarrotada, distintivo DPBC em corrente no peito,
    /// calça jeans azul-índigo gasta, botas escuras voltadas para frente, mãos sem luva e coldre à direita.
    ///
    /// Classe pura (sem MonoBehaviour), testável fora da Unity.
    /// </summary>
    public static class GaboAppearanceSpec
    {
        /// <summary>Altura canônica do Gabo em metros (ficha oficial: 1,75 m).</summary>
        public const float CanonicalHeightMeters = 1.75f;

        /// <summary>Altura real da malha base Quaternius UAL1_Standard.fbx medida nos vértices (1,829 m).</summary>
        public const float BaseRigHeightMeters = 1.829f;

        /// <summary>Fator de escala uniforme do prefab visual para atingir 1,75 m.</summary>
        public static float VisualHeightScale => CanonicalHeightMeters / BaseRigHeightMeters;

        /// <summary>Gabo nunca usa fedora nem chapéu: cabelo escuro desgrenhado fica sempre visível.</summary>
        public const bool WearsFedora = false;

        /// <summary>Mãos nuas no visual padrão (só calça luvas de látex ao examinar cadáver).</summary>
        public const bool WearsGlovesByDefault = false;

        /// <summary>Coldre da Glock de serviço no quadril direito (mão direita em -X no bind pose).</summary>
        public const bool HolsterOnRightHip = true;

        /// <summary>
        /// Direção da frente do corpo no espaço local Z-up do <c>SkinnedMeshRenderer</c> (Mannequin):
        /// dedos dos pés (<c>ball_l/r</c>) e rosto apontam para -Y local (e -Z no espaço do prefab em bind pose).
        /// </summary>
        public const float BindPoseFrontSignY = -1f;

        /// <summary>
        /// Deslocamento correto da bota no eixo Z do prefab em bind pose: os dedos ficam em -Z (-0,113 m)
        /// e o tornozelo em +0,036 m, então o centro da bota vai para frente (-0,055 m), nunca para trás.
        /// </summary>
        public const float BootForwardOffsetWorldZ = -0.055f;

        /// <summary>Fração da meia-abertura frontal do sobretudo (radianos) no peito e na barra.</summary>
        public const float ChestOpenHalfAngleRad = 0.36f; // ~20.6° de cada lado -> mostra camisa e distintivo
        public const float HemOpenHalfAngleRad = 0.48f;   // ~27.5° de cada lado -> abre ao andar, mostra jeans

        public readonly struct Rgb
        {
            public readonly float R, G, B;
            public Rgb(float r, float g, float b) { R = r; G = g; B = b; }
            public float Luminance => 0.2126f * R + 0.7152f * G + 0.0722f * B;
        }

        // Paleta canônica (sRGB 0..1) calibrada a partir de gabo.jpg, gabo-cansado.jpeg e gabo-compra-cafe.jpeg.
        public static readonly Rgb CoatBeige = new(0.64f, 0.56f, 0.44f);
        public static readonly Rgb CoatLapel = new(0.60f, 0.52f, 0.40f);
        public static readonly Rgb CoatLining = new(0.16f, 0.15f, 0.14f);
        public static readonly Rgb CoatButton = new(0.18f, 0.13f, 0.09f);
        public static readonly Rgb ShirtWhite = new(0.88f, 0.86f, 0.82f);
        public static readonly Rgb JeansIndigo = new(0.14f, 0.19f, 0.28f);
        public static readonly Rgb HairBeardDark = new(0.12f, 0.12f, 0.13f);
        public static readonly Rgb SkinWeathered = new(0.76f, 0.63f, 0.55f);
        public static readonly Rgb UnderEyeCircle = new(0.32f, 0.22f, 0.24f);
        public static readonly Rgb EyeDarkBrown = new(0.08f, 0.05f, 0.04f);
        public static readonly Rgb BrowScar = new(0.52f, 0.30f, 0.26f);
        public static readonly Rgb BadgeGold = new(0.85f, 0.69f, 0.30f);
        public static readonly Rgb ChainSilver = new(0.74f, 0.76f, 0.80f);
        public static readonly Rgb LeatherBrown = new(0.26f, 0.16f, 0.10f);
        public static readonly Rgb BootDark = new(0.09f, 0.08f, 0.07f);

        /// <summary>
        /// Perfil anatômico do sobretudo aberto de Gabo no espaço Z-up da malha base (Mannequin),
        /// calibrado pelos cortes de vértices do UAL1_Standard.fbx (ombros em t=1 até abaixo do joelho em t=0).
        /// </summary>
        public static void CoatRingProfile(float t01, out float radiusX, out float radiusY, out float centerY, out float frontGapHalfAngleRad)
        {
            float t = Clamp01(t01);
            // 5 estações anatômicas (barra -> coxa -> quadril -> cintura -> peito/ombro):
            // t=0.00 barra (Z≈0.46), t=0.28 coxa (Z≈0.74), t=0.47 quadril (Z≈0.93),
            // t=0.64 cintura (Z≈1.10), t=0.84 peito (Z≈1.30), t=1.00 ombro (Z≈1.46)
            float[] ts = { 0.00f, 0.28f, 0.47f, 0.64f, 0.84f, 1.00f };
            float[] rx = { 0.275f, 0.238f, 0.215f, 0.192f, 0.215f, 0.242f };
            float[] ry = { 0.225f, 0.185f, 0.162f, 0.155f, 0.175f, 0.165f };
            float[] cy = { 0.015f, 0.010f, 0.005f, 0.000f, 0.015f, 0.025f };

            radiusX = SamplePiecewise(ts, rx, t);
            radiusY = SamplePiecewise(ts, ry, t);
            centerY = SamplePiecewise(ts, cy, t);
            frontGapHalfAngleRad = Lerp(HemOpenHalfAngleRad, ChestOpenHalfAngleRad, t);
        }

        /// <summary>
        /// Ângulo polar (no plano XY do rig Z-up) de cada coluna do arco aberto do sobretudo.
        /// A frente do personagem fica em -Y (ângulo -π/2). O arco começa na borda frontal direita
        /// (-π/2 + gap), contorna o lado direito (0), as costas (+π/2), o lado esquerdo (π) e termina
        /// na borda frontal esquerda (3π/2 - gap), deixando o peito aberto para camisa e distintivo.
        /// </summary>
        public static float OpenArcAngle(int columnIndex, int arcSteps, float frontGapHalfAngleRad)
        {
            if (arcSteps < 1) return 0f;
            float u = Clamp01(columnIndex / (float)arcSteps);
            float start = -MathF.PI * 0.5f + frontGapHalfAngleRad;
            float span = 2f * MathF.PI - 2f * frontGapHalfAngleRad;
            return start + u * span;
        }

        /// <summary>
        /// Calcula a posição (x, y) de um vértice no anel do sobretudo aberto, aplicando leve caimento
        /// de tecido (pregas verticais) mais pronunciado perto da barra (t próximo de 0).
        /// </summary>
        public static void CoatRingPoint(float angle, float radiusX, float radiusY, float centerY, float t01,
            out float x, out float y, out float nx, out float ny)
        {
            float hemFactor = 1f - Clamp01(t01);
            float drape = 1f + 0.032f * hemFactor * hemFactor * MathF.Sin(angle * 7f + 0.4f);
            float ca = MathF.Cos(angle);
            float sa = MathF.Sin(angle);
            x = ca * radiusX * drape;
            y = centerY + sa * radiusY * drape;

            // Normal aproximada da elipse (cx/rx, cy/ry) normalizada
            float rawNx = ca / MathF.Max(0.001f, radiusX);
            float rawNy = sa / MathF.Max(0.001f, radiusY);
            float len = MathF.Sqrt(rawNx * rawNx + rawNy * rawNy);
            nx = len > 0.0001f ? rawNx / len : ca;
            ny = len > 0.0001f ? rawNy / len : sa;
        }

        private static float SamplePiecewise(float[] keys, float[] values, float t)
        {
            if (t <= keys[0]) return values[0];
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (t <= keys[i + 1])
                {
                    float localT = (t - keys[i]) / MathF.Max(0.0001f, keys[i + 1] - keys[i]);
                    return Lerp(values[i], values[i + 1], SmoothStep(localT));
                }
            }
            return values[values.Length - 1];
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float SmoothStep(float t) => t * t * (3f - 2f * t);
    }
}
