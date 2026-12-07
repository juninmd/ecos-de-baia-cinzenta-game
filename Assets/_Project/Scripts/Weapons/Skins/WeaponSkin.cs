using System;
using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Uma skin de arma: cores por papel (metal, cabo, detalhe), brilho, desgaste e o que libera.
    /// Fica em código, não em asset: as cores são poucas e o catálogo não precisa de gerador.
    /// </summary>
    [Serializable]
    public struct WeaponSkin
    {
        public string Id;
        public string DisplayName;
        public Color Metal;
        public Color Grip;
        public Color Accent;
        [Range(0f, 1f)] public float Metallic;
        [Range(0f, 1f)] public float Smoothness;
        [Range(0f, 1f)] public float Wear;
        /// <summary>Brilho nos detalhes (preto = nenhum).</summary>
        public Color Emission;
        /// <summary>Baixas com a arma para liberar (0 = desde o começo).</summary>
        public int RequiredKills;
        public string Flavor;

        public bool IsDefault => string.IsNullOrEmpty(Id) || Id == "original";

        public Color ColorFor(SkinRole role) => role switch
        {
            SkinRole.Grip => Grip,
            SkinRole.Accent => Accent,
            _ => Metal
        };
    }

    /// <summary>Catálogo das skins. A primeira é "original": não mexe nos materiais do modelo.</summary>
    public static class SkinCatalog
    {
        private static WeaponSkin[] _all;

        public static WeaponSkin[] All => _all ??= Build();

        public static int IndexOf(string id)
        {
            var all = All;
            for (int i = 0; i < all.Length; i++) if (all[i].Id == id) return i;
            return 0;
        }

        public static int[] RequiredKills()
        {
            var all = All;
            var req = new int[all.Length];
            for (int i = 0; i < all.Length; i++) req[i] = all[i].RequiredKills;
            return req;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static WeaponSkin S(string id, string name, string metal, string grip, string accent,
            float metallic, float smooth, float wear, int kills, string flavor, string emission = "#000000") => new()
        {
            Id = id, DisplayName = name, Metal = Hex(metal), Grip = Hex(grip), Accent = Hex(accent),
            Metallic = metallic, Smoothness = smooth, Wear = wear, RequiredKills = kills, Flavor = flavor,
            Emission = Hex(emission)
        };

        private static WeaponSkin[] Build() => new[]
        {
            S("original", "Original", "#808080", "#6b4a2f", "#9a9a9a", 0.8f, 0.5f, 0f, 0, "Como saiu da caixa."),
            S("oxidado", "Aço oxidado", "#2e3236", "#3b2a1e", "#4a4f55", 0.85f, 0.35f, 0.25f, 0, "Azulado pelo tempo, cheiro de óleo."),
            S("niquel", "Níquel polido", "#c9ccce", "#2a1d14", "#e2e4e6", 0.95f, 0.85f, 0.02f, 0, "Brilha até na chuva."),
            S("fosco", "Preto fosco", "#18191b", "#1f1f21", "#2a2b2e", 0.6f, 0.2f, 0.05f, 0, "Some no beco."),
            S("nogueira", "Nogueira e aço", "#3a3d42", "#5a3418", "#7d5a35", 0.85f, 0.45f, 0.1f, 3, "Cabo de madeira encerada."),
            S("marfim", "Cabo de marfim", "#9fa4a8", "#e8dfc8", "#c0a060", 0.9f, 0.7f, 0.04f, 5, "Presente de um juiz que sumiu."),
            S("ferrugem", "Ferrugem do porto", "#5a3a26", "#3a2a20", "#7a4a2a", 0.4f, 0.15f, 0.6f, 8, "Ficou um inverno no cais."),
            S("cromo", "Cromo da família", "#d8dadc", "#101010", "#b0b4b8", 1f, 0.95f, 0f, 12, "Assinatura da máfia da Baía."),
            S("cassino", "Ouro do cassino", "#c8a040", "#2a1a10", "#e8c860", 1f, 0.8f, 0.02f, 20, "Ganha num jogo de cartas que acabou mal."),
            S("gravura", "Gravura prateada", "#b8bcc0", "#3a2418", "#d8dce0", 0.95f, 0.75f, 0.08f, 25, "Arabescos feitos à mão."),
            S("militar", "Verde de guerra", "#3d4434", "#4a3a26", "#5c6650", 0.5f, 0.3f, 0.3f, 15, "Sobra de 1945."),
            S("sangue", "Vermelho sangue", "#2a2a2c", "#5a0e10", "#8a1418", 0.7f, 0.55f, 0.1f, 30, "Não pergunte de quem."),
            S("detetive", "Azul de distintivo", "#2a3442", "#1e2430", "#4a6a90", 0.85f, 0.6f, 0.06f, 10, "Para quem ainda acredita no distintivo."),
            S("neon", "Neon da Rua 9", "#141418", "#141418", "#ff3a7a", 0.6f, 0.6f, 0.02f, 40, "Pinta a arma com a placa do bar.", "#ff2a6a"),
            S("chuva", "Prata da chuva", "#9aa4ae", "#2c3036", "#c8d4e0", 0.9f, 0.9f, 0.12f, 50, "Molhada para sempre."),
            S("cinza", "Cinza da baía", "#5a5e62", "#3e4044", "#8a9096", 0.7f, 0.4f, 0.18f, 60, "A cor da cidade."),
        };
    }
}
