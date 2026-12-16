using System.Collections.Generic;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// Paleta, texturas e primitivas do HUD noir. Tudo gerado em tempo de execução:
    /// nenhum asset de UI extra para o build, e o mesmo visual no editor e no jogador.
    /// O HUD é desenhado numa tela virtual de 1080 de altura e escalado (ver <see cref="BeginScaled"/>):
    /// o mesmo tamanho aparente em 720p, 1080p, 1440p ou 4K.
    /// </summary>
    public static class HudTheme
    {
        /// <summary>Altura da tela virtual do HUD.</summary>
        public const float ReferenceHeight = 1080f;

        /// <summary>Pixels reais por pixel virtual neste quadro.</summary>
        public static float Scale { get; private set; } = 1f;

        /// <summary>Largura da tela virtual (depende da proporção do monitor).</summary>
        public static float W => Screen.width / Scale;

        /// <summary>Altura da tela virtual (sempre 1080).</summary>
        public static float H => Screen.height / Scale;

        /// <summary>Liga a escala do HUD para o resto do OnGUI deste quadro.</summary>
        public static void BeginScaled()
        {
            Scale = Mathf.Max(0.5f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Scale, Scale, 1f));
        }

        /// <summary>Converte um ponto de <c>Camera.WorldToScreenPoint</c> para a tela virtual (y para baixo).</summary>
        public static Vector2 FromScreen(Vector3 screenPoint) =>
            new(screenPoint.x / Scale, (Screen.height - screenPoint.y) / Scale);

        /// <summary>Texto com sombra suave: legível sobre chuva e neon sem precisar de caixa atrás.</summary>
        public static void Text(Rect r, string text, GUIStyle style, float shadow = 0.75f)
        {
            if (string.IsNullOrEmpty(text)) return;
            var c = style.normal.textColor;
            var old = GUI.color;
            style.normal.textColor = new Color(0f, 0f, 0f, c.a * shadow * old.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        /// <summary>Espaça as letras ("VIDA" → "V I D A") para rótulos em caixa alta.</summary>
        public static string Spaced(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                if (i > 0) sb.Append(text[i] == ' ' ? "  " : " ");
                if (text[i] != ' ') sb.Append(text[i]);
            }
            return sb.ToString();
        }

        /// <summary>Barra fina sem moldura: fundo translúcido, rastro do dano e preenchimento.</summary>
        public static void Line(Rect r, float value, Color fill, float ghost = -1f, Color? ghostColor = null)
        {
            Fill(r, new Color(1f, 1f, 1f, 0.10f));
            if (ghost > value)
                Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ghost), r.height), ghostColor ?? new Color(Danger.r, Danger.g, Danger.b, 0.55f));
            float w = r.width * Mathf.Clamp01(value);
            if (w > 0f) Fill(new Rect(r.x, r.y, w, r.height), fill);
        }

        /// <summary>Tecla em contorno ("E", "SHIFT"): o padrão de aviso de botão do HUD.</summary>
        public static float KeyChip(float x, float y, string key, Color color, float height = 26f)
        {
            var style = Style(13, color, FontStyle.Bold, TextAnchor.MiddleCenter);
            float w = Mathf.Max(height, style.CalcSize(new GUIContent(key)).x + 14f);
            var r = new Rect(x, y, w, height);
            Fill(r, new Color(Ink.r, Ink.g, Ink.b, 0.55f));
            Border(r, color, 1.5f);
            GUI.Label(r, key, style);
            return w;
        }
        public static readonly Color Ink = new(0.035f, 0.04f, 0.05f);
        public static readonly Color Paper = new(0.90f, 0.90f, 0.86f);
        public static readonly Color Dim = new(0.62f, 0.65f, 0.68f);
        public static readonly Color Accent = new(0.96f, 0.73f, 0.35f);
        public static readonly Color Danger = new(0.88f, 0.19f, 0.22f);
        public static readonly Color Focus = new(0.42f, 0.88f, 1f);
        public static readonly Color Boss = new(0.80f, 0.13f, 0.30f);
        public static readonly Color Good = new(0.55f, 0.88f, 0.66f);

        private static Texture2D _white, _vignette, _grain;
        private static Font _font;
        private static readonly Dictionary<int, GUIStyle> Styles = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Styles.Clear();
            _white = null;
            _vignette = null;
            _grain = null;
            _font = null;
            Scale = 1f;
        }

        public static Texture2D White => Ensure() ? _white : null;
        public static Texture2D Vignette => Ensure() ? _vignette : null;
        public static Texture2D Grain => Ensure() ? _grain : null;

        public static GUIStyle Style(int size, Color color, FontStyle fontStyle = FontStyle.Normal,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            Ensure();
            int key = size * 397 ^ (int)fontStyle * 31 ^ (int)anchor * 17 ^ (wrap ? 7 : 0) ^ color.GetHashCode();
            if (Styles.TryGetValue(key, out var cached)) return cached;

            var style = new GUIStyle(GUI.skin.label)
            {
                font = _font,
                fontSize = size,
                fontStyle = fontStyle,
                alignment = anchor,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                richText = true
            };
            style.normal.textColor = color;
            Styles[key] = style;
            return style;
        }

        private static bool Ensure()
        {
            if (_white != null) return true;
            _white = Texture2D.whiteTexture;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _vignette = BuildVignette(192);
            _grain = BuildGrain(128);
            return true;
        }

        private static Texture2D BuildVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HudVignette", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / 1.4142f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Pow(d, 2.1f) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildGrain(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HudGrain", wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave
            };
            var rng = new System.Random(4177);
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)rng.Next(90, 256);
                px[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static void Fill(Rect r, Color c)
        {
            Ensure();
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        public static void Panel(Rect r, float alpha = 0.72f)
        {
            Fill(r, new Color(Ink.r, Ink.g, Ink.b, alpha));
            Border(r, new Color(Paper.r, Paper.g, Paper.b, 0.10f));
        }

        public static void Border(Rect r, Color c, float t = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        public static void Bar(Rect r, float value, Color fill, int segments = 0, float backAlpha = 0.55f)
        {
            Fill(r, new Color(0f, 0f, 0f, backAlpha));
            float w = Mathf.Clamp01(value) * (r.width - 2f);
            if (w > 0f)
            {
                Fill(new Rect(r.x + 1f, r.y + 1f, w, r.height - 2f), fill);
                Fill(new Rect(r.x + 1f, r.y + 1f, w, Mathf.Max(1f, r.height * 0.28f)),
                    new Color(1f, 1f, 1f, 0.12f));
            }
            if (segments > 1)
            {
                var tick = new Color(0f, 0f, 0f, 0.45f);
                for (int i = 1; i < segments; i++)
                {
                    float x = r.x + r.width * i / segments;
                    Fill(new Rect(x, r.y + 1f, 1f, r.height - 2f), tick);
                }
            }
            Border(r, new Color(Paper.r, Paper.g, Paper.b, 0.14f));
        }

        public static void VignetteOverlay(float alpha)
        {
            if (alpha <= 0.001f) return;
            Ensure();
            var old = GUI.color;
            GUI.color = new Color(Danger.r, Danger.g, Danger.b, Mathf.Clamp01(alpha));
            GUI.DrawTexture(new Rect(0f, 0f, W, H), _vignette);
            GUI.color = old;
        }

        public static void GrainOverlay(float alpha)
        {
            if (alpha <= 0.001f) return;
            Ensure();
            float t = Time.unscaledTime;
            var uv = new Rect(t * 0.37f % 1f, t * 0.61f % 1f, Screen.width / 128f, Screen.height / 128f); // grão em pixels reais
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, W, H), _grain, uv);
            GUI.color = old;
        }

        public static void AccentTick(Rect r, Color color)
        {
            Fill(new Rect(r.x, r.y, 3f, r.height), color);
        }
    }
}
