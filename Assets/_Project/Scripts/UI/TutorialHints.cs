using System.Collections.Generic;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// Dicas de uma vez só: a primeira vez que o jogo precisa ensinar algo, ele mostra uma linha e
    /// some. Não é tutorial de menu nem parede de texto: aparece no canto e nunca repete.
    /// </summary>
    public class TutorialHints : MonoBehaviour
    {
        public static TutorialHints Instance { get; private set; }

        private readonly HashSet<string> _shown = new();
        private string _text;
        private float _startedAt;
        private float _duration;
        private float _until;

        public string Current => _text;
        public bool Showing => _text != null && Time.unscaledTime < _until;
        public float Alpha => HintMath.Alpha(Time.unscaledTime, _startedAt, _duration);

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Mostra a dica só na primeira vez que este id aparecer.</summary>
        public void Once(string id, string text, float seconds = 5.5f)
        {
            if (Showing) return; // duas condições no mesmo quadro: a segunda apagava a primeira
            if (!HintMath.ShouldFire(_shown.Contains(id), !string.IsNullOrEmpty(text))) return;
            _shown.Add(id);
            _text = text;
            _startedAt = Time.unscaledTime;
            _duration = Mathf.Max(1f, seconds);
            _until = _startedAt + _duration;
        }

        /// <summary>Reinicia as dicas (recomeço do capítulo).</summary>
        public void Reset() => _shown.Clear();
    }

    /// <summary>Contas das dicas, sem MonoBehaviour (testáveis).</summary>
    public static class HintMath
    {
        public static bool ShouldFire(bool alreadyShown, bool condition) => condition && !alreadyShown;

        /// <summary>Entra rápido (0,2 s), fica e sai suave (0,5 s). 0..1.</summary>
        public static float Alpha(float now, float startedAt, float duration, float fadeIn = 0.2f, float fadeOut = 0.5f)
        {
            if (duration <= 0f) return 0f;
            float t = now - startedAt;
            if (t < 0f || t > duration) return 0f;
            if (t < fadeIn) return Mathf.Clamp01(t / Mathf.Max(0.001f, fadeIn));
            float left = duration - t;
            if (left < fadeOut) return Mathf.Clamp01(left / Mathf.Max(0.001f, fadeOut));
            return 1f;
        }
    }
}
