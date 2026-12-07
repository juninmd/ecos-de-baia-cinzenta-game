using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Effects
{
    /// <summary>
    /// Texturas e materiais dos efeitos, gerados em código (sem PNG de terceiros). Os materiais
    /// partem dos que o gerador de cena salva como asset (shader e variante transparente/aditiva
    /// garantidos no build) e ganham aqui a textura procedural certa.
    /// </summary>
    public static class FxAssets
    {
        private static Material _alphaBase, _additiveBase, _litBase;
        private static Texture2D _soft, _smoke, _streak, _shard, _splat, _crack, _ring, _flashStar, _hole;
        private static Material _smokeMat, _dustMat, _sparkMat, _shardMat, _bloodMat, _splashMat, _ringMat, _flashMat, _glowMat, _crackMat;

        /// <summary>Chamado pelo <see cref="EffectsDirector"/> com os materiais do gerador.</summary>
        public static void Configure(Material alpha, Material additive)
        {
            _alphaBase = alpha;
            _additiveBase = additive;
            _smokeMat = _dustMat = _sparkMat = _shardMat = _bloodMat = _splashMat = _ringMat = _flashMat = _glowMat = _crackMat = null;
        }

        public static Texture2D SoftDot => _soft != null ? _soft : _soft = Radial("FxSoftDot", 64, 2.2f, 0f);
        public static Texture2D Smoke => _smoke != null ? _smoke : _smoke = Noisy("FxSmoke", 128, 1.4f, 0.55f, 7);
        public static Texture2D Streak => _streak != null ? _streak : _streak = BuildStreak(64);
        public static Texture2D Shard => _shard != null ? _shard : _shard = BuildShard(32);
        public static Texture2D Splat => _splat != null ? _splat : _splat = Noisy("FxSplat", 128, 3.2f, 0.9f, 23);
        public static Texture2D Crack => _crack != null ? _crack : _crack = BuildCrack(128);
        public static Texture2D Ring => _ring != null ? _ring : _ring = BuildRing(64);
        public static Texture2D FlashStar => _flashStar != null ? _flashStar : _flashStar = BuildStar(64);
        public static Texture2D Hole => _hole != null ? _hole : _hole = BuildHole(64);

        public static Material SmokeMat => _smokeMat != null ? _smokeMat : _smokeMat = Alpha("Fx Fumaça", Smoke, new Color(0.55f, 0.56f, 0.6f, 0.5f));
        public static Material DustMat => _dustMat != null ? _dustMat : _dustMat = Alpha("Fx Poeira", Smoke, new Color(0.62f, 0.58f, 0.52f, 0.6f));
        public static Material ShardMat => _shardMat != null ? _shardMat : _shardMat = Alpha("Fx Estilhaço", Shard, Color.white);
        public static Material BloodMat => _bloodMat != null ? _bloodMat : _bloodMat = Alpha("Fx Sangue", Splat, Color.white);
        public static Material SplashMat => _splashMat != null ? _splashMat : _splashMat = Alpha("Fx Respingo", SoftDot, new Color(0.75f, 0.82f, 0.9f, 0.55f));
        public static Material RingMat => _ringMat != null ? _ringMat : _ringMat = Alpha("Fx Onda", Ring, new Color(0.8f, 0.86f, 0.95f, 0.45f));
        public static Material CrackMat => _crackMat != null ? _crackMat : _crackMat = Alpha("Fx Trinca", Crack, new Color(0.9f, 0.95f, 1f, 0.85f));
        public static Material SparkMat => _sparkMat != null ? _sparkMat : _sparkMat = Additive("Fx Faísca", Streak, new Color(1f, 0.75f, 0.35f));
        public static Material FlashMat => _flashMat != null ? _flashMat : _flashMat = Additive("Fx Clarão", FlashStar, new Color(1f, 0.78f, 0.45f));
        public static Material GlowMat => _glowMat != null ? _glowMat : _glowMat = Additive("Fx Brilho", SoftDot, new Color(1f, 0.85f, 0.6f));

        /// <summary>Material Lit (cápsulas, cacos): o gerador garante o shader na cena.</summary>
        public static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return null;
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static Material Alpha(string name, Texture2D tex, Color tint) => FromBase(_alphaBase, name, tex, tint, false);
        private static Material Additive(string name, Texture2D tex, Color tint) => FromBase(_additiveBase, name, tex, tint, true);

        private static Material FromBase(Material source, string name, Texture2D tex, Color tint, bool additive)
        {
            Material m;
            if (source != null) m = new Material(source);
            else
            {
                // Sem material do gerador (cena antiga): cria na hora. Pode perder a variante no build.
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (shader == null) return null;
                m = new Material(shader);
                MakeTransparent(m, additive);
            }
            m.name = name;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            return m;
        }

        /// <summary>Mesmo ajuste que o gerador faz no editor (transparente alfa ou aditivo).</summary>
        public static void MakeTransparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        // ------------------------------------------------------------ texturas procedurais

        private static Texture2D New(string name, int size) => new(size, size, TextureFormat.RGBA32, true)
        {
            name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
        };

        /// <summary>Ponto macio: branco no centro, alfa cai com a distância.</summary>
        private static Texture2D Radial(string name, int size, float falloff, float hole)
        {
            var tex = New(name, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Dist(x, y, size);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), falloff);
                    if (hole > 0f && d < hole) a *= d / hole;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Nuvem com ruído (fumaça, poeira, mancha de sangue com bordas irregulares).</summary>
        private static Texture2D Noisy(string name, int size, float falloff, float noiseAmount, int seed)
        {
            var tex = New(name, size);
            var px = new Color32[size * size];
            float ox = seed * 13.1f, oy = seed * 7.7f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Dist(x, y, size);
                    float u = x / (float)size, v = y / (float)size;
                    float n = Mathf.PerlinNoise(ox + u * 4f, oy + v * 4f) * 0.6f + Mathf.PerlinNoise(ox + u * 11f, oy + v * 11f) * 0.4f;
                    float edge = d + (n - 0.5f) * noiseAmount;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - edge), falloff);
                    byte shade = (byte)(200 + 55 * n);
                    px[y * size + x] = new Color32(shade, shade, shade, (byte)(Mathf.Clamp01(a) * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Risco luminoso (faísca esticada).</summary>
        private static Texture2D BuildStreak(int size)
        {
            var tex = New("FxStreak", size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs(x / (size - 1f) * 2f - 1f);
                    float v = Mathf.Abs(y / (size - 1f) * 2f - 1f);
                    float a = Mathf.Clamp01(1f - u * u) * Mathf.Pow(Mathf.Clamp01(1f - v), 3f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Caco/lasca: triângulo irregular de borda dura.</summary>
        private static Texture2D BuildShard(int size)
        {
            var tex = New("FxShard", size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f), v = y / (size - 1f);
                    bool inside = v > 0.08f && u > 0.5f * (1f - v) * 0.9f && u < 1f - 0.45f * (1f - v);
                    float shine = inside ? 0.55f + 0.45f * u : 0f;
                    px[y * size + x] = new Color32((byte)(255 * shine), (byte)(255 * shine), (byte)(255 * shine), (byte)(inside ? 230 : 0));
                }
            return Apply(tex, px);
        }

        /// <summary>Anel fino (ondulação na poça, onda de choque).</summary>
        private static Texture2D BuildRing(int size)
        {
            var tex = New("FxRing", size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Dist(x, y, size);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.12f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Estrela de clarão de cano: miolo quente com 4–6 pontas.</summary>
        private static Texture2D BuildStar(int size)
        {
            var tex = New("FxFlashStar", size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (size - 1f) * 2f - 1f, dy = y / (size - 1f) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 18f) * 0.75f + Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f + 0.4f)), 30f) * 0.5f;
                    float core = Mathf.Pow(Mathf.Clamp01(1f - d * 2.2f), 1.5f);
                    float a = Mathf.Clamp01(core + spikes * Mathf.Clamp01(1f - d));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Estrela trincada para o vidro: raios a partir do centro e um anel.</summary>
        private static Texture2D BuildCrack(int size)
        {
            var tex = New("FxCrack", size);
            var px = new Color32[size * size];
            var rng = new System.Random(77);
            var angles = new float[9];
            for (int i = 0; i < angles.Length; i++) angles[i] = (float)(i * Mathf.PI * 2f / angles.Length + rng.NextDouble() * 0.4);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (size - 1f) * 2f - 1f, dy = y / (size - 1f) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float a = 0f;
                    foreach (var k in angles)
                    {
                        float diff = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, k * Mathf.Rad2Deg));
                        a = Mathf.Max(a, Mathf.Clamp01(1f - diff / (1.6f + 2f * (1f - d))));
                    }
                    a *= Mathf.Clamp01(1f - d);
                    a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(d - 0.35f) / 0.025f) * 0.7f);
                    a = Mathf.Max(a, Mathf.Clamp01(1f - d / 0.08f));
                    px[y * size + x] = new Color32(235, 240, 245, (byte)(a * 255));
                }
            return Apply(tex, px);
        }

        /// <summary>Buraco de bala: miolo preto com borda queimada que some.</summary>
        private static Texture2D BuildHole(int size)
        {
            var tex = New("FxHole", size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Dist(x, y, size);
                    float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    float a = d < 0.22f ? 1f : Mathf.Clamp01(1f - (d - 0.22f) / (0.55f + n * 0.3f)) * 0.75f;
                    byte shade = (byte)(d < 0.22f ? 5 : 40);
                    px[y * size + x] = new Color32(shade, shade, shade, (byte)(a * 255));
                }
            return Apply(tex, px);
        }

        private static float Dist(int x, int y, int size)
        {
            float dx = x / (size - 1f) * 2f - 1f, dy = y / (size - 1f) * 2f - 1f;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Texture2D Apply(Texture2D tex, Color32[] px)
        {
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }
    }
}
