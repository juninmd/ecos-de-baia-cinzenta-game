using System.Collections.Generic;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// O bullet time também pesa no ouvido: quando o mundo desacelera, o áudio desce de tom, como no
    /// Max Payne 3. Multiplica o tom das fontes em laço (chuva, neon) e publica
    /// <see cref="Multiplier"/> para os efeitos de tiro/impacto. Pausa não muda o tom.
    /// </summary>
    public class SlowMotionAudio : MonoBehaviour
    {
        /// <summary>Multiplicador de tom do quadro (1 = normal). O SfxBank aplica nos efeitos.</summary>
        public static float Multiplier { get; private set; } = 1f;

        [SerializeField] private float minPitch = AudioPitchMath.MinPitch;
        [Tooltip("Quão rápido o tom acompanha o tempo (unidades de tom por segundo real).")]
        [SerializeField] private float sharpness = 7f;

        private AudioSource[] _sources = System.Array.Empty<AudioSource>();
        private float[] _basePitch = System.Array.Empty<float>();
        private float _pitch = 1f;

        private void Start() => Collect();

        /// <summary>Recolhe as fontes em laço e guarda o tom original de cada uma.</summary>
        public void Collect()
        {
            var loops = new List<AudioSource>();
            var bases = new List<float>();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source == null || !source.loop) continue;
                loops.Add(source);
                bases.Add(source.pitch);
            }
            _sources = loops.ToArray();
            _basePitch = bases.ToArray();
        }

        private void Update()
        {
            var time = TimeController.Instance;
            bool paused = time != null && time.Paused;
            float scale = paused ? 1f : Mathf.Clamp(Time.timeScale, 0.05f, 1f);
            float target = AudioPitchMath.PitchFor(scale, minPitch);
            _pitch = Mathf.MoveTowards(_pitch, target, Time.unscaledDeltaTime * sharpness);
            Multiplier = _pitch;

            for (int i = 0; i < _sources.Length; i++)
                if (_sources[i] != null) _sources[i].pitch = _basePitch[i] * _pitch;
        }

        private void OnDisable() => ResetPitch();

        private void OnDestroy() => ResetPitch();

        private void ResetPitch()
        {
            Multiplier = 1f;
            for (int i = 0; i < _sources.Length; i++)
                if (_sources[i] != null) _sources[i].pitch = _basePitch[i];
        }
    }
}
