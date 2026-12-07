using System;

namespace Ecos.Effects
{
    /// <summary>Do que é feito o que a bala (ou o pé) acertou. Decide partícula, som e marca.</summary>
    public enum SurfaceKind
    {
        Concrete = 0,
        Metal = 1,
        Wood = 2,
        Flesh = 3,
        Glass = 4,
        Water = 5,
        Dirt = 6,
        Fabric = 7,
        Plastic = 8
    }

    /// <summary>
    /// Regras puras de superfície (sem MonoBehaviour, testáveis): descobre o material pelo nome do
    /// objeto/material e devolve o "perfil" do impacto. Os props do Poly Haven têm nomes em inglês
    /// (Barrel_01, wooden_crate_01) e os blocos do gerador em português (Poça, Parede de concreto).
    /// </summary>
    public static class SurfaceMath
    {
        // Ordem importa: "plastic_crate" tem de cair em plástico antes de "crate" virar madeira.
        private static readonly (SurfaceKind kind, string[] keys)[] Table =
        {
            (SurfaceKind.Water, new[] { "poça", "poca", "puddle", "water_surface", "agua", "água" }),
            (SurfaceKind.Glass, new[] { "glass", "vidro", "janela", "window_pane", "lente", "lens", "vitrine" }),
            (SurfaceKind.Plastic, new[] { "plastic", "plástico", "plastico", "monobloc" }),
            (SurfaceKind.Fabric, new[] { "trashbag", "saco", "cardboard", "papelão", "papelao", "tecido", "fabric", "cloth", "sofa", "colchão" }),
            (SurfaceKind.Wood, new[] { "wood", "madeira", "crate", "caixote", "pallet", "palete", "plank", "tábua", "tabua", "door_wood" }),
            (SurfaceKind.Metal, new[] { "metal", "steel", "aço", "aco", "iron", "ferro", "barrel", "barril", "tonel", "pipe", "cano",
                "tank", "tanque", "propane", "car", "carro", "viatura", "fence", "grade", "shutter", "corrugated", "container",
                "contêiner", "conteiner", "lamp", "poste", "power_box", "utility_box", "aircon", "gutter", "fire_escape",
                "walkway", "passarela", "trash_can", "lixeira", "desk", "shelves", "cabinet", "payphone", "cabine", "rust", "tyre_rim" }),
            (SurfaceKind.Dirt, new[] { "dirt", "terra", "lama", "mud", "grass", "grama", "tyre", "pneu" }),
            (SurfaceKind.Concrete, new[] { "concrete", "concreto", "asphalt", "asfalto", "rua", "calçada", "calcada", "brick", "tijolo",
                "facade", "fachada", "parede", "wall", "barrier", "chão", "chao", "floor" }),
        };

        /// <summary>
        /// Descobre a superfície por palavras-chave em qualquer um dos nomes (objeto, pais, material).
        /// Sem pista nenhuma, é concreto: é o que mais existe numa cidade.
        /// </summary>
        public static SurfaceKind Classify(params string[] names)
        {
            if (names == null) return SurfaceKind.Concrete;
            foreach (var (kind, keys) in Table)
                foreach (var raw in names)
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    string name = raw.ToLowerInvariant();
                    foreach (var key in keys)
                        if (name.Contains(key)) return kind;
                }
            return SurfaceKind.Concrete;
        }

        /// <summary>Quantas partículas de detrito/respingo um impacto solta (o tiro de escopeta usa menos por bago).</summary>
        public static int DebrisCount(SurfaceKind kind, float power)
        {
            int baseCount = kind switch
            {
                SurfaceKind.Concrete => 9,
                SurfaceKind.Metal => 4,
                SurfaceKind.Wood => 8,
                SurfaceKind.Flesh => 10,
                SurfaceKind.Glass => 14,
                SurfaceKind.Water => 12,
                SurfaceKind.Dirt => 10,
                SurfaceKind.Fabric => 6,
                SurfaceKind.Plastic => 5,
                _ => 6
            };
            double scaled = baseCount * Math.Max(0.2, Math.Min(2.5, power));
            return Math.Max(1, (int)Math.Round(scaled));
        }

        /// <summary>Superfície que solta faísca de verdade (metal, e um pouco no concreto).</summary>
        public static float SparkChance(SurfaceKind kind) => kind switch
        {
            SurfaceKind.Metal => 1f,
            SurfaceKind.Concrete => 0.25f,
            _ => 0f
        };

        /// <summary>Chance de a bala ricochetear (traçante secundário + zunido). Só em ângulo raso.</summary>
        public static float RicochetChance(SurfaceKind kind, float grazingDot)
        {
            // grazingDot = |dot(direção, normal)|: 1 = de frente, 0 = raspando.
            float hard = kind switch
            {
                SurfaceKind.Metal => 0.65f,
                SurfaceKind.Concrete => 0.3f,
                _ => 0f
            };
            float grazing = 1f - Math.Max(0f, Math.Min(1f, grazingDot));
            return hard * grazing * grazing;
        }

        /// <summary>Deixa buraco de bala? Água e carne não; vidro deixa uma estrela trincada.</summary>
        public static bool LeavesHole(SurfaceKind kind) => kind != SurfaceKind.Water && kind != SurfaceKind.Flesh;

        /// <summary>Tamanho do buraco, em metros.</summary>
        public static float HoleSize(SurfaceKind kind) => kind switch
        {
            SurfaceKind.Glass => 0.22f,
            SurfaceKind.Wood => 0.07f,
            SurfaceKind.Metal => 0.05f,
            SurfaceKind.Fabric => 0.06f,
            _ => 0.09f
        };

        /// <summary>Volume do som de impacto (0..1): metal ecoa, tecido abafa.</summary>
        public static float ImpactVolume(SurfaceKind kind) => kind switch
        {
            SurfaceKind.Metal => 0.75f,
            SurfaceKind.Glass => 0.8f,
            SurfaceKind.Wood => 0.6f,
            SurfaceKind.Flesh => 0.65f,
            SurfaceKind.Water => 0.5f,
            SurfaceKind.Fabric => 0.3f,
            SurfaceKind.Plastic => 0.45f,
            _ => 0.55f
        };
    }
}
