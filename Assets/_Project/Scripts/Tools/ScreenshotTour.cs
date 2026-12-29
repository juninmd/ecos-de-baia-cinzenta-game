using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ecos.Chapter;
using Ecos.Cinematics;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Dialogue;
using Ecos.Investigation;
using Ecos.Player;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Tools
{
    /// <summary>
    /// Tour automático para tirar prints do capítulo inteiro sem ninguém jogar.
    /// Só liga quando o jogo abre com <c>-ecosTour &lt;pasta&gt;</c>, ex.:
    /// <c>EcosDeBaiaCinzenta.exe -ecosTour prints -screen-width 1600 -screen-height 900 -screen-fullscreen 0</c>.
    /// Ele passa pelas cutscenes, examina as pistas, luta, usa o Foco, vence o chefe e fecha o jogo.
    /// </summary>
    public partial class ScreenshotTour : MonoBehaviour
    {
        private string _dir;
        private int _count;
        private PlayerController _player;
        private Health _playerHealth;
        private static bool _allowQuit;
        private bool _recording;
        private int _videoFrame;

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-ecosTour");
            if (i < 0) { enabled = false; return; }
            _dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "prints";
            _dir = Path.GetFullPath(_dir);
            Directory.CreateDirectory(_dir);
            Ecos.Save.SaveSystem.Delete();
            Application.runInBackground = true;
            Application.wantsToQuit += () =>
            {
                if (_allowQuit) return true;
                Debug.LogWarning("[Tour] pedido de saída bloqueado; o tour continua.");
                return false;
            };
            Application.quitting += () => Debug.LogWarning("[Tour] quitting");
            // -ecosVideo: grava um quadro a cada 0,34 s (o ambiente de build não tem desktop para
            // capturar a janela; o próprio jogo salva os quadros e o ffmpeg monta o vídeo).
            if (Array.IndexOf(args, "-ecosVideo") >= 0)
            {
                _recording = true;
                StartCoroutine(VideoLoop());
            }
            StartCoroutine(Tour());
            StartCoroutine(Failsafe());
        }

        /// <summary>O jogo abriu para o tour: ele sempre começa do início, nunca de um save.</summary>
        public static bool Requested => Array.IndexOf(Environment.GetCommandLineArgs(), "-ecosTour") >= 0;

        private IEnumerator VideoLoop()
        {
            string dir = Path.Combine(_dir, "video");
            Directory.CreateDirectory(dir);
            Debug.Log($"[Tour] vídeo em {dir}");
            while (_recording)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"f{_videoFrame:00000}.png"));
                _videoFrame++;
                yield return new WaitForSecondsRealtime(0.34f);
            }
            Debug.Log($"[Tour] {_videoFrame} quadros de vídeo em {dir}");
        }

        /// <summary>
        /// Mede tempo-para-matar de cada arma num alvo de treino a 8 m: mira forçada, dispara até cair e
        /// registra o tempo. É medida no build, com a cadência, a invencibilidade curta e a recarga reais.
        /// </summary>
        private IEnumerator WeaponLab()
        {
            var arsenal = _player.GetComponent<Arsenal>();
            if (arsenal == null) yield break;

            _player.Teleport(new Vector3(0f, 1f, 2.5f), Quaternion.identity);
            yield return Wait(0.4f);

            for (int slot = 0; slot < arsenal.Loadout.Count; slot++)
            {
                arsenal.SelectSlot(slot);
                yield return Wait(0.3f);

                Vector3 at = _player.transform.position + _player.transform.forward * 8f;
                if (Camera.main != null) at = Camera.main.transform.position + Camera.main.transform.forward * 8f;
                at.y = 1f;
                var target = TrainingTarget.Spawn(at, 60f);
                arsenal.ForceAim = true;
                yield return Wait(0.2f);

                float start = Time.time;
                int guard = 0;
                while (target != null && target.Health != null && !target.Health.IsDead && guard++ < 900)
                {
                    arsenal.ForceFireRequested = true;
                    yield return null;
                }

                string name = arsenal.Current != null ? arsenal.Current.displayName.Replace(" ", "_") : $"slot{slot}";
                TourMetrics.Add($"ttk_s_{name}", Time.time - start);
                arsenal.ForceAim = false;
                yield return Wait(0.25f);
                if (target != null) Destroy(target.gameObject);
                yield return Wait(0.15f);
            }
            arsenal.SelectSlot(0);
        }

        private IEnumerator Failsafe()
        {
            yield return new WaitForSecondsRealtime(240f);
            Debug.LogError("[Tour] Tempo esgotado, saindo.");
            // O que já foi medido não se perde num tour cortado: TTK e duração vão para o disco.
            TourMetrics.Dump(_dir);
            Quit(2);
        }

        private IEnumerator Tour()
        {
            float chapterStart = Time.realtimeSinceStartup;
            var go = GameObject.FindWithTag("Player");
            _player = go != null ? go.GetComponentInParent<PlayerController>() : null;
            _playerHealth = _player != null ? _player.GetComponent<Health>() : null;
            var cp = CutscenePlayer.Instance;
            // Sem jogador ou sem a cinemática o tour não tem o que dirigir: falha alto em vez de
            // estourar no meio e deixar meia pasta de prints com o CI verde.
            if (_player == null || cp == null)
            {
                Debug.LogError($"[Tour] cena sem {(_player == null ? "Player" : "CutscenePlayer")}; abortando.");
                Quit(2);
                yield break;
            }
            if (_playerHealth != null) _playerHealth.Modifier = _ => 0f; // o tour não morre
            var hud = FindAnyObjectByType<PrototypeHud>();
            var director = Cap01Director.Instance;
            var talk = DialogueRunner.Instance;
            if (talk != null) talk.Instant = true; // o tour não aperta botões: as conversas passam direto

            // 1. Cutscene de abertura
            yield return Until(() => cp != null && cp.Playing && cp.ShotIndex == 0, 10f);
            yield return Wait(2.6f);
            yield return Shot("cutscene_chegada");
            yield return Until(() => cp.ShotIndex >= 2, 15f);
            yield return Wait(1.2f);
            yield return Shot("cutscene_silva");
            yield return Until(() => cp.ShotIndex >= 4, 20f);
            yield return Wait(1.2f);
            yield return Shot("cutscene_dantas");
            cp.Skip();
            yield return Until(() => !cp.Playing, 10f);
            yield return Wait(1.5f);
            yield return Shot("exploracao");

            // 1a. Laboratório de armas: mede tempo-para-matar de cada arma no build real.
            yield return WeaponLab();

            // 1b. Mecânicas: pulo, esquiva, mira, tiro e bullet time.
            yield return ShotMechanics();

            // 2. Investigação
            var clues = FindObjectsByType<ClueObject>(FindObjectsInactive.Exclude);
            ClueObject Find(string id) => clues.FirstOrDefault(c => c.Clue != null && c.Clue.id == id);
            var body = Find("corpo_lentes");
            if (body != null)
            {
                Face(body.transform.position, 2.2f);
                yield return Wait(0.8f);
                yield return Shot("pista_prompt");
                body.Interact(_player.gameObject);
                yield return Wait(0.6f);
                yield return Shot("pista_nova");
            }
            foreach (var id in director != null ? director.RequiredClueIds.Skip(1).Take(1) : Enumerable.Empty<string>())
                Find(id)?.Interact(_player.gameObject);
            if (hud != null)
            {
                hud.ShowCaseFile = true;
                yield return Wait(0.4f);
                yield return Shot("dossie");
                hud.ShowCaseFile = false;
            }
            var photo = Find("foto_parque");
            if (talk != null && photo != null && photo.CanInteract)
            {
                talk.Instant = false;
                Face(photo.transform.position, 2f);
                photo.Interact(_player.gameObject);
                yield return Wait(1.6f);
                yield return Shot("dialogo");
                talk.SkipAll();
                talk.Instant = true;
            }
            foreach (var id in director != null ? director.RequiredClueIds : Array.Empty<string>())
            {
                var c = Find(id);
                if (c == null || !c.CanInteract) continue;
                Face(c.transform.position, 2f);
                yield return Wait(0.3f);
                c.Interact(_player.gameObject);
            }

            // 3. Emboscada (cutscene) e luta
            yield return Until(() => cp.Playing, 6f);
            yield return Wait(2.2f);
            yield return Shot("cutscene_emboscada");
            yield return Until(() => cp.ShotIndex >= 1, 10f);
            yield return Wait(1.2f);
            yield return Shot("cutscene_capangas");
            cp.Skip();
            yield return Until(() => !cp.Playing, 10f);
            _player.Teleport(new Vector3(0f, 1f, 14f), Quaternion.identity);
            yield return Until(() => Combatant.All.Count(c => c.Alive && !c.IsBoss && Vector3.Distance(c.transform.position, _player.transform.position) < 3.5f) >= 2, 8f);
            yield return Wait(0.6f);
            yield return Shot("luta");
            var pistol = _player.GetComponent<Arsenal>();
            if (pistol != null)
            {
                pistol.ForceAim = true;
                yield return Wait(0.45f);
                yield return Shot("mira");
                pistol.ForceFireRequested = true;
                yield return Wait(0.12f);
                yield return Shot("tiro");
                pistol.ForceAim = false;
            }
            _player.GetComponent<MeleeCombat>()?.ForceDodge();
            yield return Wait(0.16f);
            yield return Shot("esquiva");
            var focus = _player.GetComponent<FocusAbility>();
            if (focus != null)
            {
                focus.Meter.Add(10f);
                focus.ForceHeld = true;
                yield return Wait(0.5f);
                yield return Shot("foco");
                focus.ForceHeld = false;
            }
            // Escopeta: troca de arma e o disparo de 8 bagos.
            var arsenal = _player.GetComponent<Arsenal>();
            if (arsenal != null && arsenal.Loadout.Count > 1)
            {
                arsenal.SelectSlot(1);
                yield return Wait(0.35f);
                yield return Shot("escopeta");
                arsenal.SelectSlot(0);
                yield return Wait(0.25f);
            }

            // Último recurso: leva um tiro fatal de um capanga e responde a tempo.
            var attacker = Combatant.All.FirstOrDefault(c => c.Alive && !c.IsBoss);
            if (attacker != null && _playerHealth != null)
            {
                _playerHealth.Modifier = null;
                _playerHealth.Pool.Set(6f);
                _playerHealth.TakeDamage(new DamageInfo(40f, AttackKind.Ranged, attacker.gameObject, attacker.transform.forward));
                yield return Wait(0.7f);
                yield return Shot("ultimo_recurso");
                attacker.Health.TakeDamage(new DamageInfo(999f, AttackKind.Heavy, _player.gameObject, _player.transform.forward));
                yield return Wait(1.1f);
                yield return Shot("ultimo_recurso_salvo");
                _playerHealth.Modifier = _ => 0f;
            }

            // Granada na mão do Gabo: arremesso balístico e estouro de pressão.
            var thrower = _player.GetComponent<GrenadeThrower>();
            var targetEnemy = Combatant.All.FirstOrDefault(c => c.Alive && !c.IsBoss);
            if (thrower != null && targetEnemy != null)
            {
                thrower.ThrowAt(targetEnemy.transform.position);
                yield return Wait(0.55f);
                yield return Shot("granada_jogador");
                yield return Wait(1.85f);
                yield return Shot("granada_jogador_estouro");
            }

            foreach (var c in Combatant.All.ToArray())
                if (c.Alive && !c.IsBoss) c.Health.TakeDamage(new DamageInfo(999f, AttackKind.Heavy, _player.gameObject, _player.transform.forward));
            yield return Wait(1.5f);

            // 4. Galpão: tiroteio de cobertura e, quando a onda cai, o chefe.
            _player.Teleport(new Vector3(0f, 1f, 30.5f), Quaternion.identity);
            yield return Until(() => Combatant.All.Any(c => c.Alive && !c.IsBoss), 8f);
            yield return Wait(1.4f);
            yield return Shot("galpao_tiroteio");
            var focusAtWarehouse = _player.GetComponent<FocusAbility>();
            if (focusAtWarehouse != null)
            {
                focusAtWarehouse.Meter.Add(10f);
                focusAtWarehouse.ForceHeld = true;
                yield return Wait(0.6f);
                yield return Shot("galpao_tempo");
                focusAtWarehouse.ForceHeld = false;
            }
            foreach (var c in Combatant.All.ToArray())
                if (c.Alive && !c.IsBoss) c.Health.TakeDamage(new DamageInfo(999f, AttackKind.Heavy, _player.gameObject, _player.transform.forward));
            yield return Wait(1.2f);

            // 4b. Chefe
            yield return Until(() => cp.Playing, 8f);
            yield return Wait(2.4f);
            yield return Shot("cutscene_chefe");
            yield return Until(() => cp.ShotIndex >= 2, 12f);
            yield return Wait(1f);
            yield return Shot("cutscene_chefe_fala");
            cp.Skip();
            yield return Until(() => !cp.Playing, 10f);
            var boss = Combatant.All.FirstOrDefault(c => c.IsBoss);
            yield return Until(() => boss == null || Vector3.Distance(boss.transform.position, _player.transform.position) < 3f, 8f);
            yield return Wait(0.5f);
            yield return Shot("chefe_luta");
            if (boss != null)
            {
                // Fase 2: deixa o chefe decidir sozinho (o log prova a rajada) e depois força uma
                // para a foto — o disparo tem 0,05 s de faísca, não dá para esperar a sorte.
                boss.Health.TakeDamage(new DamageInfo(130f, AttackKind.Heavy, _player.gameObject, _player.transform.forward));
                yield return Wait(2.4f);
                yield return Shot("chefe_tiro");
                if (boss.TryGetComponent(out BossBrain brain))
                {
                    int before = brain.ShotsFired;
                    brain.ForceGunBurst();
                    yield return Until(() => brain.ShotsFired > before, 2f);
                    yield return Shot("chefe_tiro2"); // no mesmo quadro do disparo: o traçante aparece
                }
                yield return Wait(0.4f);
                boss.Health.TakeDamage(new DamageInfo(9999f, AttackKind.Heavy, _player.gameObject, _player.transform.forward));
            }
            yield return Wait(2.5f);

            // 5. Cabine telefônica e final
            var pendrive = FindObjectsByType<ClueObject>(FindObjectsInactive.Exclude)
                .FirstOrDefault(c => c.Clue != null && c.Clue.id == "pendrive_cabine");
            if (pendrive != null)
            {
                Face(pendrive.transform.position, 2f);
                yield return Wait(0.8f);
                yield return Shot("cabine");
                pendrive.Interact(_player.gameObject);
            }
            yield return Until(() => cp.Playing, 6f);
            yield return Wait(2.5f);
            yield return Shot("cutscene_final");
            yield return Until(() => cp.ShotIndex >= 2, 15f);
            yield return Wait(1.5f);
            yield return Shot("cutscene_final_aria");
            cp.Skip();
            yield return Until(() => GameManager.Instance != null && GameManager.Instance.State == GameState.ChapterEnd, 12f);
            yield return Wait(1f);
            yield return Shot("fim");

            Debug.Log($"[Tour] {_count} prints em {_dir}");
            TourMetrics.Add("duracao_capitulo_s", Time.realtimeSinceStartup - chapterStart);
            Debug.Log($"[Tour] {TourMetrics.Dump(_dir)} métricas em {Path.Combine(_dir, "metrics.txt")}");
            _recording = false;
            yield return null;
            Quit(0);
        }

        /// <summary>Põe o Gabo a uma distância do ponto, olhando para ele.</summary>
        private void Face(Vector3 point, float distance)
        {
            Vector3 flat = Vector3.ProjectOnPlane(point - _player.transform.position, Vector3.up);
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
            Vector3 pos = point - flat.normalized * distance;
            pos.y = 1f;
            _player.Teleport(pos, Quaternion.LookRotation(flat));
        }

        private IEnumerator Shot(string name)
        {
            _count++;
            string path = Path.Combine(_dir, $"{_count:00}_{name}.png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            Debug.Log($"[Tour] Print: {path}");
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private static IEnumerator Until(Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
            if (!condition()) Debug.LogWarning("[Tour] Condição não atingida a tempo; seguindo.");
        }

        private static void Quit(int code)
        {
            _allowQuit = true;
            Debug.Log($"[Tour] Quit({code}) chamado.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(code);
#endif
        }
    }
}
