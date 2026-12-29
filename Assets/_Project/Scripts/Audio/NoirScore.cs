using System.Collections;
using System.Threading.Tasks;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Fx;
using UnityEngine;

namespace Ecos.Audio
{
    /// <summary>
    /// Toca a trilha em três camadas sincronizadas: colchão e piano quando o Gabo investiga; o pulso entra
    /// quando alguém parte para cima e o piano sai. As notas vêm do <see cref="NoirScoreSynth"/>.
    /// </summary>
    public class NoirScore : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float volume = 0.32f;
        [Tooltip("Segundos entre uma contagem de inimigos e outra.")]
        [SerializeField] private float scanSeconds = 0.4f;

        private AudioSource[] _layers;
        private Transform _player;
        private float _nextScan;
        private float _target;
        private float _fadeIn;

        /// <summary>0 = calma, 1 = chefe em cima.</summary>
        public float Tension { get; private set; }

        private IEnumerator Start()
        {
            var clips = new AudioClip[3];
            for (int i = 0; i < clips.Length; i++)
            {
                var layer = (ScoreLayer)i;
                float[] data;
#if UNITY_WEBGL && !UNITY_EDITOR
                data = NoirScoreSynth.Generate(layer); // navegador não tem thread: uma camada por quadro
                yield return null;
#else
                var work = Task.Run(() => NoirScoreSynth.Generate(layer));
                while (!work.IsCompleted) yield return null;
                if (work.IsFaulted) { Debug.LogException(work.Exception); yield break; }
                data = work.Result;
#endif
                clips[i] = AudioClip.Create($"Trilha noir {layer}", data.Length, 1, NoirScoreSynth.Rate, false);
                clips[i].SetData(data, 0);
            }

            var sources = new AudioSource[clips.Length];
            double at = AudioSettings.dspTime + 0.25;
            for (int i = 0; i < clips.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.clip = clips[i];
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 16;
                s.bypassReverbZones = true;
                s.PlayScheduled(at); // mesma largada: as camadas nunca desencontram
                sources[i] = s;
            }
            _layers = sources;
        }

        private void OnDestroy()
        {
            if (_layers == null) return;
            foreach (var s in _layers) if (s != null) Destroy(s.clip);
        }

        private void Update()
        {
            if (_layers == null) return;
            float dt = Time.unscaledDeltaTime;
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + scanSeconds;
                _target = Scan();
            }
            Tension = ScoreMath.Follow(Tension, _target, dt);
            _fadeIn = Mathf.MoveTowards(_fadeIn, 1f, dt / 4f);

            var (pad, piano, pulse) = ScoreMath.Layers(Tension);
            float master = volume * GameSettings.MusicVolume * _fadeIn;
            Set(0, pad * master);
            Set(1, piano * master);
            Set(2, pulse * master);
        }

        private void Set(int i, float v)
        {
            _layers[i].volume = v;
            _layers[i].pitch = SlowMotionAudio.Multiplier;
        }

        private float Scan()
        {
            if (_player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go == null) return 0f;
                _player = go.transform;
            }
            float sum = 0f;
            bool boss = false;
            foreach (var enemy in FindObjectsByType<EnemyBrain>())
            {
                if (!enemy.enabled || enemy.Current == EnemyBrain.State.Dead) continue;
                bool engaged = enemy.Current != EnemyBrain.State.Idle;
                sum += ScoreMath.Threat(Vector3.Distance(_player.position, enemy.transform.position), engaged);
                boss |= engaged && enemy is BossBrain;
            }
            return ScoreMath.Tension(sum, boss);
        }
    }
}
