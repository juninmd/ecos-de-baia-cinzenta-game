using UnityEngine;

namespace Ecos.Weapons
{
    /// <summary>
    /// Guarda, por arma, a skin escolhida, as baixas (que liberam skins) e os tiros (que gastam a pintura).
    /// Fica no PlayerPrefs, fora do save do capítulo: skin é do jogador, não da partida.
    /// </summary>
    public static class WeaponSkinStore
    {
        private const string Prefix = "ecos.arma.";

        private static string K(string weaponId, string what) => Prefix + Sanitize(weaponId) + "." + what;

        private static string Sanitize(string id) =>
            string.IsNullOrEmpty(id) ? "sem-nome" : id.Trim().ToLowerInvariant().Replace(' ', '-');

        public static string SkinId(string weaponId) => PlayerPrefs.GetString(K(weaponId, "skin"), "original");

        public static void SetSkin(string weaponId, string skinId)
        {
            PlayerPrefs.SetString(K(weaponId, "skin"), string.IsNullOrEmpty(skinId) ? "original" : skinId);
            PlayerPrefs.Save();
        }

        public static WeaponSkin Skin(string weaponId) => SkinCatalog.All[SkinCatalog.IndexOf(SkinId(weaponId))];

        public static int Kills(string weaponId) => PlayerPrefs.GetInt(K(weaponId, "baixas"), 0);

        /// <summary>Conta uma baixa. Devolve a skin liberada agora, se alguma.</summary>
        public static WeaponSkin? AddKill(string weaponId)
        {
            int before = Kills(weaponId);
            int after = before + 1;
            PlayerPrefs.SetInt(K(weaponId, "baixas"), after);
            foreach (var skin in SkinCatalog.All)
                if (skin.RequiredKills > before && skin.RequiredKills <= after) return skin;
            return null;
        }

        public static int Shots(string weaponId) => PlayerPrefs.GetInt(K(weaponId, "tiros"), 0);

        public static void AddShots(string weaponId, int shots) =>
            PlayerPrefs.SetInt(K(weaponId, "tiros"), Shots(weaponId) + Mathf.Max(0, shots));

        /// <summary>Próxima skin liberada para a arma, já gravada. Devolve a skin nova.</summary>
        public static WeaponSkin Cycle(string weaponId)
        {
            int current = SkinCatalog.IndexOf(SkinId(weaponId));
            int next = SkinMath.NextUnlocked(current, SkinCatalog.RequiredKills(), Kills(weaponId));
            var skin = SkinCatalog.All[next];
            SetSkin(weaponId, skin.Id);
            return skin;
        }

        /// <summary>Desgaste atual: o da skin mais o que os tiros gastaram (até 60%).</summary>
        public static float Wear(string weaponId, WeaponSkin skin) =>
            SkinMath.WearAfterShots(skin.Wear, Shots(weaponId), Mathf.Max(skin.Wear, 0.6f));
    }

    /// <summary>
    /// Pinta um modelo com a skin, por <see cref="MaterialPropertyBlock"/>: não cria materiais novos e
    /// a skin "original" só limpa os blocos. Escreve os nomes do URP Lit e do glTFast (Poly Haven).
    /// </summary>
    public static class SkinApplier
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int GltfBase = Shader.PropertyToID("baseColorFactor");
        private static readonly int GltfMetal = Shader.PropertyToID("metallicFactor");
        private static readonly int GltfRough = Shader.PropertyToID("roughnessFactor");
        private static readonly int GltfEmission = Shader.PropertyToID("emissiveFactor");

        private static readonly Color Grime = new(0.23f, 0.15f, 0.1f);

        public static void Apply(GameObject root, WeaponSkin skin, float wear)
        {
            if (root == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer) continue;
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    block.Clear();
                    if (!skin.IsDefault && mats[i] != null)
                    {
                        var role = SkinMath.Classify(OriginalColor(mats[i]).r, OriginalColor(mats[i]).g, OriginalColor(mats[i]).b);
                        Color c = skin.ColorFor(role);
                        float grime = SkinMath.GrimeAmount(wear);
                        c = new Color(SkinMath.Mix(c.r, Grime.r, grime), SkinMath.Mix(c.g, Grime.g, grime),
                            SkinMath.Mix(c.b, Grime.b, grime), 1f);
                        float metal = role == SkinRole.Grip ? 0.05f : skin.Metallic;
                        float smooth = SkinMath.WornSmoothness(role == SkinRole.Grip ? 0.35f : skin.Smoothness, wear);
                        Color glow = role == SkinRole.Accent ? skin.Emission * 2.5f : Color.black;

                        block.SetColor(BaseColor, c);
                        block.SetColor(ColorId, c);
                        block.SetFloat(Metallic, metal);
                        block.SetFloat(Smoothness, smooth);
                        block.SetColor(Emission, glow);
                        block.SetColor(GltfBase, c);
                        block.SetFloat(GltfMetal, metal);
                        block.SetFloat(GltfRough, 1f - smooth);
                        block.SetColor(GltfEmission, glow);
                    }
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        private static Color OriginalColor(Material m)
        {
            if (m.HasProperty(BaseColor)) return m.GetColor(BaseColor);
            if (m.HasProperty(GltfBase)) return m.GetColor(GltfBase);
            if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
            return Color.gray;
        }
    }
}
