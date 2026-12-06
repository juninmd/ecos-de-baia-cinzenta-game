using System;
using System.Collections.Generic;
using Ecos.Combat;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Ponto de entrada dos efeitos: monta os sistemas (impactos, sangue, cápsulas, cano, bala
    /// lenta, explosão, chuva reativa, sons sintetizados) e escuta a vida de todo mundo — golpe
    /// recebido, morte, último inimigo caindo — sem que Health, MeleeCombat ou cérebros precisem
    /// saber que efeitos existem. O gerador de cena só põe este componente e entrega 2 materiais.
    /// </summary>
    public class EffectsDirector : MonoBehaviour
    {
        public static EffectsDirector Instance { get; private set; }

        [SerializeField] private Material alphaParticles;
        [SerializeField] private Material additiveParticles;
        [Tooltip("Câmera lenta quando cai o último inimigo por perto (Max Payne 3).")]
        [SerializeField] private bool finalKillCam = true;
        [SerializeField] private float finalKillRadius = 25f;

        private readonly HashSet<Health> _watched = new();
        private readonly Dictionary<Health, DamageInfo> _lastHit = new();
        private readonly List<(float at, Action action)> _later = new();
        private float _nextScan;

        public void Configure(Material alpha, Material additive)
        {
            alphaParticles = alpha;
            additiveParticles = additive;
        }

        private void Awake()
        {
            Instance = this;
            FxAssets.Configure(alphaParticles, additiveParticles);
            gameObject.AddComponent<SynthBank>();
            gameObject.AddComponent<SurfaceImpacts>();
            gameObject.AddComponent<BloodFx>();
            gameObject.AddComponent<ShellCasings>();
            gameObject.AddComponent<MuzzleFx>();
            gameObject.AddComponent<SlowBullets>();
            gameObject.AddComponent<ExplosionFx>();
            gameObject.AddComponent<RainRipples>();
        }

        private void Start()
        {
            SynthBank.Instance.Warm(SynthSound.ImpactConcrete, SynthSound.ImpactMetal, SynthSound.ImpactFlesh,
                SynthSound.CasingTink, SynthSound.GunTail, SynthSound.BulletWhiz, SynthSound.BulletCrack);
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraFovPunch>() == null) cam.gameObject.AddComponent<CameraFovPunch>();
            Scan();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var pair in _routers) if (pair.Key != null) pair.Key.Damaged -= pair.Value;
            foreach (var pair in _deathRouters) if (pair.Key != null) pair.Key.Died -= pair.Value;
            _routers.Clear();
            _deathRouters.Clear();
            _watched.Clear();
        }

        private void Update()
        {
            if (Time.time >= _nextScan) { _nextScan = Time.time + 1.5f; Scan(); }
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                if (Time.time < _later[i].at) continue;
                var action = _later[i].action;
                _later.RemoveAt(i);
                action?.Invoke();
            }
        }

        /// <summary>Executa <paramref name="action"/> daqui a <paramref name="seconds"/> (tempo de jogo).</summary>
        public void Later(float seconds, Action action) => _later.Add((Time.time + seconds, action));

        // ------------------------------------------------------------ quem tem vida

        private readonly Dictionary<Health, Action<DamageInfo, float>> _routers = new();
        private readonly Dictionary<Health, Action> _deathRouters = new();

        private Action<DamageInfo, float> OnDamagedRouter(Health h)
        {
            if (!_routers.TryGetValue(h, out var a)) _routers[h] = a = (info, dealt) => OnDamaged(h, info, dealt);
            return a;
        }

        /// <summary>Acha personagens novos (spawn no meio do capítulo) e liga os efeitos deles.</summary>
        private void Scan()
        {
            foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (h == null || _watched.Contains(h)) continue;
                _watched.Add(h);
                h.Damaged += OnDamagedRouter(h);
                Action died = () => OnDied(h);
                _deathRouters[h] = died;
                h.Died += died;

                if (h.GetComponentInChildren<Animator>() == null) continue; // alvo de treino, barril
                if (h.GetComponent<FootstepFx>() == null) h.gameObject.AddComponent<FootstepFx>();
                if (h.GetComponent<BreathFog>() == null) h.gameObject.AddComponent<BreathFog>();
                if (h.Team == Team.Player && h.GetComponent<PlayerStateFx>() == null) h.gameObject.AddComponent<PlayerStateFx>();
                if (h.Team == Team.Player && h.GetComponent<Arsenal>() != null && h.GetComponent<WeaponFxDriver>() == null)
                    h.gameObject.AddComponent<WeaponFxDriver>();
            }
        }

        private void OnDamaged(Health h, DamageInfo info, float dealt)
        {
            if (h == null) return;
            _lastHit[h] = info;
            if (info.Kind == AttackKind.Ranged || dealt <= 0f) return; // tiro: o impacto já veio pela bala

            // Golpe corpo a corpo: respingo pequeno no ponto (ou no tronco), poeira de pancada.
            Vector3 point = info.Point != Vector3.zero ? info.Point : h.transform.position + Vector3.up * 1.3f;
            Vector3 dir = info.Direction.sqrMagnitude > 0.0001f ? info.Direction.normalized : -h.transform.forward;
            bool heavy = info.Kind == AttackKind.Heavy || info.Kind == AttackKind.Counter || info.Kind == AttackKind.Unblockable;
            BloodFx.Spray(point, dir, -dir, heavy ? 0.7f : 0.3f);
            if (SurfaceImpacts.Instance != null)
                SurfaceImpacts.Instance.DustPuff(point, heavy ? 0.35f : 0.2f, new Color(0.8f, 0.8f, 0.82f, 0.25f));
        }

        private void OnDied(Health h)
        {
            if (h == null) return;
            Vector3 body = h.transform.position;
            Later(0.9f, () =>
            {
                Vector3 at = h != null ? h.transform.position : body;
                SynthBank.PlayAt(SynthSound.BodyFall, at, 0.6f);
                if (SurfaceImpacts.Instance != null) SurfaceImpacts.Instance.DustPuff(at, 0.6f, new Color(0.4f, 0.42f, 0.45f, 0.35f));
                if (PuddleRegistry.Contains(at) && SurfaceImpacts.Instance != null) SurfaceImpacts.Instance.Splash(at, 1.8f);
            });
            Later(1.6f, () => BloodFx.Pool(h != null ? h.transform.position : body));

            if (h.Team != Team.Enemy) return;
            bool byPlayer = _lastHit.TryGetValue(h, out var last) && last.Source != null
                && last.Source.GetComponentInParent<Health>() is { } killer && killer.Team == Team.Player;
            if (!byPlayer) return;
            SynthBank.Play2D(SynthSound.KillThump, 0.45f);
            if (finalKillCam && last.Kind == AttackKind.Ranged && NoEnemiesLeftNear(body)) FinalKill();
        }

        private bool NoEnemiesLeftNear(Vector3 at)
        {
            foreach (var h in _watched)
                if (h != null && h.Team == Team.Enemy && !h.IsDead && (h.transform.position - at).sqrMagnitude < finalKillRadius * finalKillRadius)
                    return false;
            return true;
        }

        private static void FinalKill()
        {
            var time = TimeController.Instance;
            if (time == null || time.InFocus || time.InSlowMotion || time.Paused) return;
            time.SlowMotion(0.22f, 1.5f);
            CameraFovPunch.Punch(-2f);
            SynthBank.Play2D(SynthSound.FocusIn, 0.5f);
        }
    }
}
