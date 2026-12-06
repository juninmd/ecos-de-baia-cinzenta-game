using System.Collections.Generic;
using Ecos.Fx;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Toca os sons sintetizados (<see cref="SfxSynth"/>): clipes gerados uma vez e guardados,
    /// num pool de fontes 3D que segue o tom do bullet time. Sem arquivo de áudio nenhum.
    /// </summary>
    public class SynthBank : MonoBehaviour
    {
        private const int Voices = 16;
        private const int Variants = 3;

        public static SynthBank Instance { get; private set; }

        private readonly Dictionary<(SynthSound, int), AudioClip> _clips = new();
        private AudioSource[] _voices;
        private AudioSource _ui;
        private int _next;

        private void Awake()
        {
            Instance = this;
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject($"Som sintetizado {i}");
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.minDistance = 2.5f;
                s.maxDistance = 40f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.dopplerLevel = 0f;
                _voices[i] = s;
            }
            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false;
            _ui.spatialBlend = 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var clip in _clips.Values) if (clip != null) Destroy(clip);
        }

        /// <summary>Clipe do som (gera na primeira vez). Variação aleatória entre 3.</summary>
        public AudioClip Clip(SynthSound sound, int variant = -1)
        {
            if (variant < 0) variant = Random.Range(0, Variants);
            var key = (sound, variant);
            if (_clips.TryGetValue(key, out var clip) && clip != null) return clip;
            var data = SfxSynth.Generate(sound, variant);
            clip = AudioClip.Create($"Sintetizado {sound} {variant}", data.Length, 1, SfxSynth.Rate, false);
            clip.SetData(data, 0);
            _clips[key] = clip;
            return clip;
        }

        /// <summary>Som posicional (impacto, cápsula, ricochete). Pitch acompanha o bullet time.</summary>
        public static void PlayAt(SynthSound sound, Vector3 position, float volume = 1f, float pitchJitter = 0.08f, float maxDistance = 40f)
        {
            if (Instance == null || volume <= 0f) return;
            var source = Instance._voices[Instance._next];
            Instance._next = EffectsMath.NextIndex(Instance._next, Voices);
            source.transform.position = position;
            source.clip = Instance.Clip(sound);
            source.maxDistance = maxDistance;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = Random.Range(1f - pitchJitter, 1f + pitchJitter) * SlowMotionAudio.Multiplier;
            source.Play();
        }

        /// <summary>Som "na cabeça" do jogador (batimento, zumbido, entrada no Foco).</summary>
        public static void Play2D(SynthSound sound, float volume = 1f, bool followSlowMotion = false)
        {
            if (Instance == null || volume <= 0f) return;
            Instance._ui.pitch = followSlowMotion ? SlowMotionAudio.Multiplier : 1f;
            Instance._ui.PlayOneShot(Instance.Clip(sound), Mathf.Clamp01(volume));
        }

        /// <summary>Pré-gera os clipes mais usados, para o primeiro tiro não engasgar.</summary>
        public void Warm(params SynthSound[] sounds)
        {
            foreach (var s in sounds)
                for (int v = 0; v < Variants; v++) Clip(s, v);
        }
    }
}
