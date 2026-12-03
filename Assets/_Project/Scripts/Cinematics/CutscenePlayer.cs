using System;
using System.Collections;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Ecos.Cinematics
{
    /// <summary>
    /// Toca cutscenes com uma câmera Cinemachine própria (prioridade alta enquanto toca),
    /// faixas pretas de cinema, legendas e fade. O jogo entra em <see cref="GameState.Cutscene"/>:
    /// o Gabo não anda e os inimigos ficam parados. Enter / Espaço / Start pula.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public static CutscenePlayer Instance { get; private set; }

        [SerializeField] private CinemachineCamera cutsceneCamera;
        [SerializeField] private int livePriority = 100;
        [SerializeField] private float letterboxHeight = 0.12f;

        public bool Playing { get; private set; }
        public Cutscene Current { get; private set; }
        public int ShotIndex { get; private set; } = -1;
        public CutsceneShot CurrentShot => Current != null && ShotIndex >= 0 && ShotIndex < Current.shots.Length ? Current.shots[ShotIndex] : null;

        public event Action<Cutscene> Finished;

        private float _letterbox; // 0..1
        private float _fade;      // 0 = imagem, 1 = preto
        private bool _skip;
        private GUIStyle _speaker, _line, _hint;
        private float _lineAlpha;

        public void Configure(CinemachineCamera cam) => cutsceneCamera = cam;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (cutsceneCamera != null) cutsceneCamera.Priority = -1;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(Cutscene cutscene, Action onDone = null)
        {
            if (cutscene == null || cutscene.shots.Length == 0) { onDone?.Invoke(); return; }
            StartCoroutine(Run(cutscene, onDone));
        }

        /// <summary>Pula a cutscene atual (o mesmo que apertar Enter).</summary>
        public void Skip() { if (Playing) _skip = true; }

        private IEnumerator Run(Cutscene c, Action onDone)
        {
            while (Playing) yield return null; // uma por vez
            yield return null; // deixa os Start() rodarem antes da primeira cena

            var gm = GameManager.Instance;
            TimeController.Instance?.SetFocus(1f);
            gm?.SetState(GameState.Cutscene);

            Playing = true;
            Current = c;
            _skip = false;
            _fade = c.fadeInFromBlack ? 1f : 0f;
            if (cutsceneCamera != null) cutsceneCamera.Priority = livePriority;

            bool aborted = false;
            for (int i = 0; i < c.shots.Length && !_skip; i++)
            {
                ShotIndex = i;
                var shot = c.shots[i];
                var anim = shot.actor != null ? new AnimatorBridge(shot.actor.GetComponentInChildren<Animator>()) : null;
                if (anim != null && !string.IsNullOrEmpty(shot.actorTrigger)) anim.Trigger(shot.actorTrigger);
                _lineAlpha = 0f;

                float t = 0f;
                while (t < shot.duration && !_skip)
                {
                    // Alguém tomou o estado no meio da cena (morrer com granada no ar): sai sem
                    // rodar o desfecho, senão o respawn continua sob a câmera do cinema.
                    if (gm != null && gm.State != GameState.Cutscene) { aborted = true; break; }
                    float dt = Time.unscaledDeltaTime;
                    t += dt;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, shot.duration)));
                    ApplyCamera(shot, k);
                    if (shot.moveActor && shot.actor != null)
                    {
                        Vector3 prev = shot.actor.position;
                        Vector3 pos = Vector3.Lerp(shot.actorFrom, shot.actorTo, k);
                        Vector3 dir = Vector3.ProjectOnPlane(shot.actorTo - shot.actorFrom, Vector3.up);
                        PlaceActor(shot.actor, pos, dir);
                        anim?.Float("Speed", dt > 0f ? Vector3.Distance(prev, pos) / dt : 0f);
                    }
                    _letterbox = Mathf.MoveTowards(_letterbox, 1f, dt * 2f);
                    _lineAlpha = Mathf.MoveTowards(_lineAlpha, 1f, dt * 3f);
                    if (c.fadeInFromBlack && i == 0) _fade = Mathf.MoveTowards(_fade, 0f, dt * 0.6f);
                    yield return null;
                }
                if (shot.moveActor && shot.actor != null) anim?.Float("Speed", 0f);
                if (aborted) break;
            }

            if (aborted)
            {
                if (cutsceneCamera != null) cutsceneCamera.Priority = -1;
                Playing = false;
                ShotIndex = -1;
                Current = null;
                StartCoroutine(HideBars());
                yield break; // sem onDone: a cena não terminou, então nada de abrir portão nem mudar estágio
            }

            // Pulou: coloca os atores onde a cena terminaria.
            if (_skip)
            {
                foreach (var s in c.shots)
                    if (s.moveActor && s.actor != null)
                        PlaceActor(s.actor, s.actorTo, Vector3.ProjectOnPlane(s.actorTo - s.actorFrom, Vector3.up));
                _fade = 0f;
            }

            if (c.fadeOutToBlack)
            {
                while (_fade < 1f) { _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime); yield return null; }
            }

            if (cutsceneCamera != null) cutsceneCamera.Priority = -1;
            Playing = false;
            ShotIndex = -1;
            Current = null;
            if (!c.fadeOutToBlack) StartCoroutine(HideBars());

            if (gm != null && gm.State == GameState.Cutscene) gm.SetState(GameState.Exploring);
            onDone?.Invoke();
            Finished?.Invoke(c);
        }

        private IEnumerator HideBars()
        {
            while (_letterbox > 0f && !Playing)
            {
                _letterbox = Mathf.MoveTowards(_letterbox, 0f, Time.unscaledDeltaTime * 2f);
                yield return null;
            }
        }

        /// <summary>Tira o preto da tela (depois de uma cutscene que terminou em fade).</summary>
        public void ClearFade() { _fade = 0f; _letterbox = 0f; }

        private void ApplyCamera(CutsceneShot shot, float k)
        {
            if (cutsceneCamera == null) return;
            Vector3 pos = Vector3.Lerp(shot.camFrom, shot.camTo, k);
            Vector3 look = Vector3.Lerp(shot.lookFrom, shot.lookTo, k);
            Vector3 dir = look - pos;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            cutsceneCamera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            cutsceneCamera.Lens.FieldOfView = shot.fov;
        }

        private static void PlaceActor(Transform actor, Vector3 pos, Vector3 facing)
        {
            Quaternion rot = facing.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(facing) : actor.rotation;
            if (actor.TryGetComponent(out PlayerController pc)) pc.Teleport(pos, rot);
            else actor.SetPositionAndRotation(pos, rot);
        }

        private void Update()
        {
            if (Playing && Current != null && Current.skippable && GameInput.SkipPressed()) _skip = true;
        }

        private void OnGUI()
        {
            if (_letterbox <= 0f && _fade <= 0f) return;
            EnsureStyles();
            GUI.depth = -100;
            float bar = Screen.height * letterboxHeight * _letterbox;
            Fill(new Rect(0, 0, Screen.width, bar), Color.black);
            Fill(new Rect(0, Screen.height - bar, Screen.width, bar), Color.black);

            var shot = Playing ? CurrentShot : null;
            if (shot != null && !string.IsNullOrEmpty(shot.line))
            {
                float w = Mathf.Min(1100f, Screen.width - 80f);
                float x = (Screen.width - w) / 2f;
                float y = Screen.height - bar - 96f;
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, _lineAlpha);
                Fill(new Rect(x - 16, y - 8, w + 32, 92), new Color(0f, 0f, 0f, 0.45f * _lineAlpha));
                if (!string.IsNullOrEmpty(shot.speaker)) GUI.Label(new Rect(x, y, w, 24), shot.speaker.ToUpperInvariant(), _speaker);
                GUI.Label(new Rect(x, y + 24, w, 60), shot.line, _line);
                GUI.color = old;
            }

            if (Playing && Current != null && Current.skippable)
                GUI.Label(new Rect(Screen.width - 240, Screen.height - bar + 8, 220, 24), "[Enter] pular", _hint);

            if (_fade > 0f) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, _fade));
        }

        private void EnsureStyles()
        {
            if (_line != null) return;
            _speaker = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(0.95f, 0.75f, 0.35f) } };
            _line = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(0.93f, 0.93f, 0.9f) } };
            _hint = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.7f, 0.7f, 0.7f) } };
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
