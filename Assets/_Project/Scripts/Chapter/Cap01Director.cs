using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ecos.Cinematics;
using Ecos.Combat;
using Ecos.Core;
using Ecos.Investigation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ecos.Chapter
{
    /// <summary>
    /// Roteiro do Capítulo 1 · Olhos de Vidro (POC):
    /// cutscene de chegada → investigar a cena (3 pistas) → emboscada (cutscene) → luta com capangas
    /// → seguir o sinal até o galpão → cutscene do chefe → luta → pendrive na cabine → cutscene final.
    /// Caminho único: cada etapa grava um checkpoint (<see cref="ChapterFlow"/>) e reabrir o jogo volta a ele.
    /// </summary>
    public class Cap01Director : MonoBehaviour
    {
        public enum Stage { Intro, Investigate, Ambush, Fight, ToArena, WarehouseFight, Boss, FinalClue, Ending, Done }

        public static Cap01Director Instance { get; private set; }

        [Header("Cutscenes")]
        [SerializeField] private Cutscene intro;
        [SerializeField] private Cutscene ambush;
        [SerializeField] private Cutscene bossIntro;
        [SerializeField] private Cutscene ending;

        [Header("Investigação")]
        [SerializeField] private string[] requiredClueIds = { "corpo_lentes", "transmissor_nuca", "foto_parque" };
        [SerializeField] private GameObject finalClue;
        [SerializeField] private string finalClueId = "pendrive_cabine";

        [Header("Ação")]
        [SerializeField] private GameObject[] gang = new GameObject[0];
        [Tooltip("Segunda onda, armada, dentro do galpão. O chefe só aparece quando ela cai.")]
        [SerializeField] private GameObject[] warehouseGang = new GameObject[0];
        [SerializeField] private GameObject boss;
        [SerializeField] private GameObject barrier;
        [SerializeField] private TriggerZone arenaTrigger;
        [Tooltip("Portão do galpão: abre quando o beco cai e fecha atrás do Gabo.")]
        [SerializeField] private ChapterGate gate;

        private readonly Dictionary<string, ClueObject> _clueObjects = new();
        private Health _bossHealth;

        public Stage Current { get; private set; } = Stage.Intro;
        public IReadOnlyList<string> RequiredClueIds => requiredClueIds;

        public void Configure(Cutscene introCut, Cutscene ambushCut, Cutscene bossCut, Cutscene endingCut,
            GameObject finalClueObject, GameObject[] gangMembers, GameObject bossObject, GameObject barrierObject,
            TriggerZone arena, GameObject[] warehouseMembers = null, ChapterGate warehouseGate = null)
        {
            intro = introCut; ambush = ambushCut; bossIntro = bossCut; ending = endingCut;
            finalClue = finalClueObject; gang = gangMembers; boss = bossObject; barrier = barrierObject;
            arenaTrigger = arena;
            gate = warehouseGate;
            if (warehouseMembers != null) warehouseGang = warehouseMembers;
        }

        private void Awake()
        {
            Instance = this;
            foreach (var g in gang) if (g != null) g.SetActive(false);
            foreach (var g in warehouseGang) if (g != null) g.SetActive(false);
            if (boss != null) boss.SetActive(false);
            if (finalClue != null) finalClue.SetActive(false);
        }

        private void OnDestroy()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded -= OnClueAdded;
            if (arenaTrigger != null) arenaTrigger.Entered -= OnArenaEntered;
            if (_bossHealth != null) _bossHealth.Died -= OnBossDied;
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (CaseFile.Instance != null) CaseFile.Instance.ClueAdded += OnClueAdded;
            if (arenaTrigger != null) arenaTrigger.Entered += OnArenaEntered;
            foreach (var c in FindObjectsByType<ClueObject>(FindObjectsInactive.Include))
                if (c.Clue != null && !string.IsNullOrEmpty(c.Clue.id)) _clueObjects[c.Clue.id] = c;
            if (!ResumeFromSave()) Play(intro, BeginInvestigation);
        }

        private void BeginInvestigation()
        {
            Current = Stage.Investigate;
            Save(StoryPoint.Investigation, announce: false);
        }

        private static void Save(StoryPoint point, bool announce = true) =>
            Ecos.Save.CheckpointManager.Instance?.Record(ChapterFlow.Id(point), announce: announce);

        /// <summary>Volta ao começo da etapa gravada. Falso = não há save deste capítulo, começa pela chegada.</summary>
        private bool ResumeFromSave()
        {
            if (Ecos.Tools.ScreenshotTour.Requested || Ecos.Save.CheckpointManager.Instance == null) return false;
            var point = StoryPoint.Investigation;
            if (!Ecos.Save.CheckpointManager.Instance.TryContinue(id => ChapterFlow.TryParse(id, out point))) return false;

            if (CaseFile.Instance != null)
                foreach (var c in _clueObjects.Values)
                    if (CaseFile.Instance.HasId(c.Clue.id)) CaseFile.Instance.Restore(c.Clue);
            if (barrier != null && ChapterFlow.BarrierDown(point)) barrier.SetActive(false);

            switch (point)
            {
                case StoryPoint.Investigation: Current = Stage.Investigate; break;
                case StoryPoint.Alley: SetActive(gang); Current = Stage.Fight; break;
                case StoryPoint.Warehouse: SetActive(warehouseGang); Current = Stage.WarehouseFight; break;
                case StoryPoint.Boss: BeginBoss(); break;
                case StoryPoint.Booth: Current = Stage.FinalClue; if (finalClue != null) finalClue.SetActive(true); break;
            }
            return true;
        }

        private static void SetActive(GameObject[] people)
        {
            foreach (var p in people) if (p != null) p.SetActive(true);
        }

        /// <summary>Pistas essenciais da cena, na ordem do roteiro, e se já estão no dossiê.</summary>
        public IEnumerable<(string title, bool found)> Checklist => requiredClueIds.Select(id => (
            _clueObjects.TryGetValue(id, out var c) && c != null ? c.Clue.title : id,
            CaseFile.Instance != null && CaseFile.Instance.HasId(id)));

        /// <summary>
        /// Para onde o objetivo atual aponta, visto de <paramref name="from"/> (o HUD desenha o marcador).
        /// Falso quando não há destino: cutscene, luta com o chefe, fim.
        /// </summary>
        public bool TryGetWaypoint(Vector3 from, out Vector3 point)
        {
            point = default;
            switch (Current)
            {
                case Stage.Investigate:
                    return Nearest(from, requiredClueIds
                        .Where(id => CaseFile.Instance == null || !CaseFile.Instance.HasId(id))
                        .Select(id => _clueObjects.TryGetValue(id, out var c) && c != null ? c.transform : null),
                        0.6f, out point);
                case Stage.Fight:
                    return Nearest(from, gang
                        .Where(g => g != null && g.activeInHierarchy && g.TryGetComponent(out Health h) && !h.IsDead)
                        .Select(g => g.transform), 1f, out point);
                case Stage.WarehouseFight:
                    return Nearest(from, warehouseGang
                        .Where(g => g != null && g.activeInHierarchy && g.TryGetComponent(out Health h) && !h.IsDead)
                        .Select(g => g.transform), 1f, out point);
                case Stage.ToArena:
                    if (arenaTrigger == null) return false;
                    point = arenaTrigger.transform.position;
                    return true;
                case Stage.FinalClue:
                    if (finalClue == null || !finalClue.activeInHierarchy) return false;
                    point = finalClue.transform.position;
                    return true;
                default:
                    return false;
            }
        }

        private static bool Nearest(Vector3 from, IEnumerable<Transform> targets, float lift, out Vector3 point)
        {
            point = default;
            float best = float.MaxValue;
            foreach (var t in targets)
            {
                if (t == null) continue;
                float d = (t.position - from).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                point = t.position + Vector3.up * lift;
            }
            return best < float.MaxValue;
        }

        public int CluesFound => CaseFile.Instance == null ? 0 : requiredClueIds.Count(CaseFile.Instance.HasId);
        public int GangAlive => gang.Count(g => g != null && g.activeInHierarchy && g.TryGetComponent(out Health h) && !h.IsDead);
        public int WarehouseAlive => warehouseGang.Count(g => g != null && g.activeInHierarchy && g.TryGetComponent(out Health h) && !h.IsDead);

        /// <summary>Texto do objetivo atual, mostrado no HUD.</summary>
        public string Objective => Current switch
        {
            Stage.Intro => "",
            Stage.Investigate => $"Examine a cena do crime  ({CluesFound}/{requiredClueIds.Length} pistas)",
            Stage.Ambush => "",
            Stage.Fight => $"Sobreviva aos capangas  ({GangAlive} de pé)",
            Stage.ToArena => "Siga o sinal do transmissor até o galpão",
            Stage.WarehouseFight => $"Limpe o galpão  ({WarehouseAlive} de pé)",
            Stage.Boss => "Derrube o Vigia  (golpe forte e contra-ataque o fazem cambalear)",
            Stage.FinalClue => "Examine a cabine telefônica",
            _ => ""
        };

        private void Update()
        {
            // Morto, a onda não avança de trecho: a cutscene do chefe começava por cima da tela
            // de morte e o R ficava bloqueado (CheckpointManager só aceita R em Dead).
            bool canAdvance = GameManager.Instance == null || GameManager.Instance.State == GameState.Exploring;
            if (canAdvance && Current == Stage.Fight && GangAlive == 0)
            {
                Current = Stage.ToArena;
                if (gate != null) gate.SetOpen(true);
            }
            if (canAdvance && Current == Stage.WarehouseFight && WarehouseAlive == 0) BeginBoss();

            var gm = GameManager.Instance;
            if (Current == Stage.Done && gm != null && gm.State == GameState.ChapterEnd)
            {
                if (GameInput.RetryPressed()) Restart();
                else if (GameInput.QuitPressed()) Application.Quit();
            }
        }

        private void OnClueAdded(ClueData clue)
        {
            if (Current == Stage.Investigate && CluesFound >= requiredClueIds.Length)
            {
                Current = Stage.Ambush;
                SetActive(gang);
                StartCoroutine(AfterDelay(1.2f, () => Play(ambush, () =>
                {
                    if (barrier != null) barrier.SetActive(false);
                    Current = Stage.Fight;
                    Save(StoryPoint.Alley);
                })));
            }
            else if (Current == Stage.Investigate) Save(StoryPoint.Investigation, announce: false); // pista achada não se perde
            else if (Current == Stage.FinalClue && clue != null && clue.id == finalClueId)
            {
                Current = Stage.Ending;
                StartCoroutine(AfterDelay(0.8f, () => Play(ending, () =>
                {
                    Current = Stage.Done;
                    Ecos.Save.SaveSystem.Delete(); // capítulo fechado: a próxima vez começa do início
                    GameManager.Instance?.SetState(GameState.ChapterEnd);
                    CutscenePlayer.Instance?.ClearFade(); // a tela final do HUD já é preta
                })));
            }
        }

        private void OnArenaEntered()
        {
            if (Current != Stage.ToArena && Current != Stage.Fight) return;
            Current = Stage.WarehouseFight;
            if (gate != null) gate.SetOpen(false); // não há volta: a história anda para a frente
            SetActive(warehouseGang);
            Save(StoryPoint.Warehouse);
        }

        /// <summary>O galpão caiu: aí sim o Vigia entra.</summary>
        private void BeginBoss()
        {
            Current = Stage.Boss;
            Save(StoryPoint.Boss);
            if (boss != null)
            {
                boss.SetActive(true);
                if (boss.TryGetComponent(out Health h))
                {
                    if (_bossHealth != null) _bossHealth.Died -= OnBossDied;
                    _bossHealth = h;
                    _bossHealth.Died += OnBossDied;
                }
            }
            Play(bossIntro, null);
        }

        private void OnBossDied()
        {
            Current = Stage.FinalClue;
            StartCoroutine(AfterDelay(1.5f, () =>
            {
                if (finalClue != null) finalClue.SetActive(true);
                Save(StoryPoint.Booth);
            }));
        }

        private void Play(Cutscene c, System.Action done)
        {
            if (CutscenePlayer.Instance != null && c != null) CutscenePlayer.Instance.Play(c, done);
            else done?.Invoke();
        }

        private static IEnumerator AfterDelay(float seconds, System.Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            // A espera é em tempo real: sem isto, uma cutscene começaria por cima da pausa, conversa ou painel.
            while (GameManager.Instance != null
                && GameManager.Instance.State is GameState.Paused or GameState.Dead or GameState.Dialogue or GameState.Investigating)
                yield return null;
            action();
        }

        /// <summary>Recomeça o capítulo do zero (o GameManager persiste entre cenas, então sai junto).</summary>
        public void Restart()
        {
            Ecos.Save.SaveSystem.Delete();
            AttackCoordinator.Clear();
            Time.timeScale = 1f;
            if (GameManager.Instance != null) Destroy(GameManager.Instance.gameObject);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
