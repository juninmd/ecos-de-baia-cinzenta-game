using System;
using System.Collections.Generic;
using Ecos.Audio;
using Ecos.CameraRig;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Player;
using Ecos.Weapons;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Arsenal do Gabo, no estilo Max Payne 3 / RE4: botão direito (LT) aproxima a câmera do ombro e
    /// mira pelo centro da tela; botão esquerdo (X) atira. As armas vêm de <see cref="WeaponData"/>.
    /// Regras de cada parte ficam em Scripts/Weapons (testáveis): modo de tiro e rajada, recuo em padrão
    /// que a câmera devolve, dispersão pelo corpo, cabeça/tronco/pernas, bala que fura parede fina,
    /// reserva por calibre, bala na agulha, recarga cartucho a cartucho e arma que emperra.
    /// O resto (coronhada, armas achadas, skins) está em <c>Weapons/Arsenal.Extras.cs</c>.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public partial class Arsenal : MonoBehaviour
    {
        [Header("Armas")]
        [SerializeField] private WeaponData[] loadout = new WeaponData[0];
        [SerializeField] private int startSlot;
        [SerializeField] private Material tracerMaterial;

        private readonly List<WeaponData> _weapons = new();
        private readonly List<Magazine> _magazines = new();
        private readonly List<FireMode> _modes = new();
        private readonly List<float> _condition = new();
        private readonly List<bool> _jammed = new();
        private readonly AmmoLedger _ledger = new();
        private readonly ShellReload _shellReload = new();
        private int _slot;
        private int _lastSlot;
        private PlayerController _mover;
        private Health _health;
        private AnimatorBridge _anim;
        private CameraTargetRig _cameraRig;
        private WeaponVisuals _visuals;
        private Light _flash;
        private Transform _flashMesh;
        private LineRenderer _tracer;
        private float _nextShot;
        private float _drawUntil;
        private float _bloom;
        private float _flashUntil;
        private float _tracerUntil;
        private float _lastShotTime = -10f;
        private int _shotIndex;
        private int _burstLeft;
        private float _recoilDebtPitch, _recoilDebtYaw;

        public bool Aiming { get; private set; }
        public WeaponData Current => _weapons.Count > 0 ? _weapons[Mathf.Clamp(_slot, 0, _weapons.Count - 1)] : null;
        public IReadOnlyList<WeaponData> Loadout => _weapons;
        public int Slot => _slot;
        public Magazine Magazine => _magazines.Count > 0 ? _magazines[_slot] : null;
        public int Reserve => _weapons.Count > 0 ? _ledger.Get(KeyOf(_slot)) : 0;
        public bool Reloading => (Magazine != null && Magazine.Reloading) || _shellReload.Active;

        /// <summary>Modo de tiro da arma na mão.</summary>
        public FireMode CurrentMode => _modes.Count > 0 ? _modes[_slot] : FireMode.Semi;

        /// <summary>A arma na mão emperrou (R destrava).</summary>
        public bool Jammed => _jammed.Count > 0 && _jammed[_slot];

        /// <summary>Estado da arma na mão (1 = nova).</summary>
        public float Condition => _condition.Count > 0 ? _condition[_slot] : 1f;

        /// <summary>Dispersão atual, em graus: base da arma + o que os tiros abriram, já com o corpo.</summary>
        public float Spread => Current != null
            ? SpreadMath.Effective(Current.baseSpreadDegrees, _bloom, ShooterNow(), false)
            : 0f;

        /// <summary>Disparado em cada tiro: ponto final do traçante e se acertou alguém.</summary>
        public event Action<Vector3, bool> Shot;

        /// <summary>Disparado ao trocar de arma (o HUD pisca o slot novo).</summary>
        public event Action<WeaponData> WeaponChanged;

        /// <summary>Acerto em alguém, com a zona do corpo.</summary>
        public event Action<HitZone> HitLanded;

        /// <summary>Recado curto para o jogador (modo de tiro, arma emperrada, skin liberada).</summary>
        public event Action<string> Notice;

        /// <summary>Ganchos do tour automático (o tour não consegue apertar botões).</summary>
        public bool ForceAim { get; set; }
        public bool ForceFireRequested { get; set; }

        /// <summary>
        /// Mira presa por outro sistema (Último Recurso): o Gabo no chão continua apontando e
        /// atirando sem o jogador precisar segurar o botão direito.
        /// </summary>
        public bool AimLocked { get; set; }

        /// <summary>
        /// Na cobertura (X): o clique atira às cegas, por cima do obstáculo, com a mira aberta.
        /// Quem liga/desliga é o <see cref="Ecos.Player.PlayerCover"/>.
        /// </summary>
        public bool Covered { get; set; }

        /// <summary>Material do traçante criado pelo gerador de cena (fica no build).</summary>
        public void Configure(Material tracer) => tracerMaterial = tracer;

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _cameraRig = GetComponent<CameraTargetRig>();
            _visuals = GetComponent<WeaponVisuals>();
            if (_visuals == null) _visuals = gameObject.AddComponent<WeaponVisuals>();
            if (GetComponent<WeaponToast>() == null) gameObject.AddComponent<WeaponToast>();
            EnsureLoadout();
            BuildFlashAndTracer();
        }

        private void Start() => _visuals.Show(Current);

        /// <summary>Sem assets na cena (testes, prefab solto), o arsenal ainda funciona com uma pistola.</summary>
        private void EnsureLoadout()
        {
            _weapons.Clear();
            _magazines.Clear();
            _modes.Clear();
            _condition.Clear();
            _jammed.Clear();
            if (loadout != null) foreach (var w in loadout) if (w != null) Register(w, w.startReserve);
            if (_weapons.Count == 0)
            {
                var fallback = ScriptableObject.CreateInstance<WeaponData>();
                fallback.name = "Pistola .45 (padrão)";
                Register(fallback, fallback.startReserve);
            }
            _slot = Mathf.Clamp(startSlot, 0, _weapons.Count - 1);
            _lastSlot = _slot;
        }

        /// <summary>Põe a arma no arsenal com o pente cheio. Devolve o slot.</summary>
        private int Register(WeaponData w, int reserve)
        {
            _weapons.Add(w);
            _magazines.Add(new Magazine(w.Capacity, w.reloadSeconds));
            // Sai de casa com o pente cheio, sem a bala extra na agulha.
            _magazines[_magazines.Count - 1].SetLoaded(w.magazineSize);
            _modes.Add(FireModeMath.Default(w.AllowedModes));
            _condition.Add(Mathf.Clamp01(w.startCondition));
            _jammed.Add(false);
            int slot = _weapons.Count - 1;
            _ledger.Add(KeyOf(slot), Mathf.Max(0, reserve));
            return slot;
        }

        private string KeyOf(int slot) =>
            slot >= 0 && slot < _weapons.Count ? AmmoLedger.Key(_weapons[slot].caliber, slot) : "#nada";

        private void OnDisable()
        {
            if (_mover != null) _mover.AimMode = false;
        }

        private void Update()
        {
            bool canAct = (GameManager.Instance == null || GameManager.Instance.CanPlayerMove) && !_health.IsDead;
            Aiming = canAct && (ForceAim || AimLocked || GameInput.AimHeld());
            _mover.AimMode = Aiming;
            _anim.Bool("Aim", Aiming);

            if (canAct) HandleSwitchInput();
            TickMagazine();
            TickShellReload();
            _bloom = WeaponStats.Recover(_bloom, Current != null ? Current.spreadRecoveryPerSecond : 0f, Time.deltaTime);
            RecoverRecoil();
            UpdateFlashAndTracer();
            if (!canAct) return;

            if (GameInput.ReloadPressed())
            {
                if (Jammed) ClearJam();
                else BeginReload();
            }
            if (Aiming && GameInput.HeavyAttackPressed()) PistolWhip();

            bool canShoot = Aiming || Covered;
            bool pressed = ForceFireRequested || (canShoot && GameInput.LightAttackPressed());
            bool held = canShoot && GameInput.LightAttackHeld();
            bool wantsShot = ForceFireRequested || FireModeMath.WantsShot(CurrentMode, pressed, held, _burstLeft);
            ForceFireRequested = false;

            if (wantsShot && Time.time >= _nextShot && Time.time >= _drawUntil) TryShoot(canShoot);
            AutoReloadWhenEmpty();
        }

        private void TryShoot(bool canShoot)
        {
            if (Magazine == null) return;
            if (Jammed)
            {
                _burstLeft = 0;
                _nextShot = Time.time + 0.35f;
                SfxBank.Ui(); // clique seco
                Notice?.Invoke("Emperrou! R destrava");
                return;
            }
            // Cartucho a cartucho: atirar interrompe com o que já entrou.
            if (_shellReload.Active && Magazine.Loaded > 0) _shellReload.Interrupt();

            if (Magazine.Loaded <= 0)
            {
                _burstLeft = 0;
                if (Reserve > 0) BeginReload();
                else DryFire();
                return;
            }
            if (canShoot) Fire();
            else _burstLeft = 0; // largou a mira no meio da rajada: o resto não sai depois
        }

        private void DryFire()
        {
            _nextShot = Time.time + 0.3f;
            SfxBank.Ui();
            Notice?.Invoke("Sem munição");
        }

        /// <summary>Pente vazio e dedo fora do gatilho: recarrega sozinho, como no Max Payne.</summary>
        private void AutoReloadWhenEmpty()
        {
            if (Magazine == null || Reloading || Magazine.Loaded > 0 || Reserve <= 0) return;
            if (Time.time < _nextShot || Time.time - _lastShotTime < 0.25f) return;
            BeginReload();
        }

        private void HandleSwitchInput()
        {
            for (int i = 0; i < _weapons.Count && i < 9; i++)
            {
                bool slotKey = i < 3 ? GameInput.WeaponSlotPressed(i) : WeaponInput.SlotPressed(i);
                if (!slotKey) continue;
                SelectSlot(i);
                return;
            }
            if (GameInput.WeaponCyclePressed()) SelectSlot((_slot + 1) % _weapons.Count);
            else if (WeaponInput.QuickSwapPressed()) SelectSlot(_lastSlot);
            else if (WeaponInput.FireModePressed()) CycleFireMode();
            else if (!Aiming && WeaponInput.SkinCyclePressed()) CycleSkin();
        }

        /// <summary>Troca de arma. A recarga da arma guardada fica onde parou; cartucho a cartucho para.</summary>
        public void SelectSlot(int slot)
        {
            if (_weapons.Count == 0) return;
            slot = Mathf.Clamp(slot, 0, _weapons.Count - 1);
            if (slot == _slot) return;
            _shellReload.Interrupt();
            _lastSlot = _slot;
            _slot = slot;
            _bloom = 0f;
            _burstLeft = 0;
            _shotIndex = 0;
            float draw = Mathf.Max(0.05f, Current.drawSeconds);
            _drawUntil = Time.time + draw;
            _nextShot = Mathf.Max(_nextShot, Time.time + draw);
            _visuals.Show(Current);
            WeaponChanged?.Invoke(Current);
        }

        /// <summary>Gira o modo de tiro (T / direcional para cima) entre os que a arma aceita.</summary>
        public void CycleFireMode()
        {
            if (Current == null) return;
            var next = FireModeMath.Next(CurrentMode, Current.AllowedModes);
            if (next == CurrentMode) return;
            _modes[_slot] = next;
            _burstLeft = 0;
            SfxBank.Ui();
            Notice?.Invoke($"{Current.displayName}: {FireModeMath.Label(next)}");
        }

        /// <summary>Recarrega se houver munição na reserva.</summary>
        public void BeginReload()
        {
            if (Magazine == null || Current == null || Reserve <= 0 || Reloading) return;
            if (Current.reloadPerShell)
            {
                if (!_shellReload.Start(Magazine.Loaded, Magazine.Size, Reserve, Current.perShellSeconds, 0.25f)) return;
            }
            else
            {
                float seconds = ReloadMath.Duration(Current.reloadSeconds, Magazine.Loaded, Current.emptyReloadPenalty);
                if (!Magazine.BeginReload(seconds)) return;
            }
            _burstLeft = 0;
            _anim.Trigger("Reload");
            SfxBank.Reload();
        }

        private void TickMagazine()
        {
            if (Magazine == null) return;
            bool wasReloading = Magazine.Reloading;
            Magazine.Tick(Time.deltaTime);
            if (!wasReloading || Magazine.Reloading) return;

            // A recarga terminou: o pente só enche com o que existe na reserva (e a agulha, se havia bala).
            int reserve = Reserve;
            var (loaded, taken) = ReloadMath.Fill(Magazine.LoadedAtReloadStart, Current.magazineSize, Current.chamberRound, reserve);
            _ledger.Take(KeyOf(_slot), taken);
            Magazine.SetLoaded(loaded);
        }

        private void TickShellReload()
        {
            if (!_shellReload.Active || Magazine == null) return;
            int inserted = _shellReload.Tick(Time.deltaTime);
            if (inserted <= 0) return;
            int taken = _ledger.Take(KeyOf(_slot), inserted);
            Magazine.SetLoaded(Magazine.Loaded + taken);
            SfxBank.Reload();
            if (taken < inserted || Magazine.Loaded >= Magazine.Size) _shellReload.Interrupt();
        }

        /// <summary>Destrava a arma emperrada: um tranco no ferrolho.</summary>
        public void ClearJam()
        {
            if (!Jammed) return;
            _jammed[_slot] = false;
            _nextShot = Time.time + 0.6f;
            _anim.Trigger("Reload");
            SfxBank.Reload();
        }

        /// <summary>Guarda munição achada no cenário. Devolve quantas balas entraram.</summary>
        public int AddAmmo(int slot, int rounds)
        {
            if (rounds <= 0 || slot < 0 || slot >= _weapons.Count) return 0;
            return _ledger.Add(KeyOf(slot), rounds);
        }

        private ShooterState ShooterNow() => new()
        {
            Speed01 = _mover != null ? Mathf.Clamp01(_mover.CurrentSpeed / 2.5f) : 0f,
            Airborne = _mover != null && _mover.IsAirborne && !_mover.Diving,
            Diving = _mover != null && _mover.Diving,
            Crouched = false,
            Focus = TimeController.Instance != null && TimeController.Instance.InFocus,
            SinceLastShot = Time.time - _lastShotTime
        };

        /// <summary>Dispara. Público para o tour de prints.</summary>
        public void Fire()
        {
            if (Current == null || Magazine == null || !Magazine.TryFire()) return;
            var w = Current;
            float now = Time.time;
            var shooter = ShooterNow();
            _shotIndex = RecoilMath.NextShotIndex(_shotIndex, now - _lastShotTime, 0.4f);
            _lastShotTime = now;
            _burstLeft = FireModeMath.AfterShot(CurrentMode, _burstLeft, w.burstSize);
            _nextShot = now + w.FireInterval + (CurrentMode == FireMode.Burst && _burstLeft == 0 ? w.burstCooldown : 0f);

            _anim.Trigger("Shoot");
            if (w.action is ActionType.Pump or ActionType.Bolt) _anim.Trigger("Pump");
            SfxBank.Gunshot();
            CameraShake.Shake(w.shake, 0.09f);
            WearAndMaybeJam(w);

            Camera cam = Camera.main;
            Transform view = cam != null ? cam.transform : transform;
            // Na cobertura o tiro sai por cima do obstáculo e torto: é tiro às cegas, não mira.
            Vector3 origin = Covered
                ? transform.position + Vector3.up * 0.6f + view.forward * 0.5f
                : view.position + view.forward * 0.8f;
            float spreadDegrees = Covered
                ? CoverMath.BlindSpread(w.baseSpreadDegrees + _bloom)
                : SpreadMath.Effective(w.baseSpreadDegrees, _bloom, shooter, w.firstShotAccurate);
            float radius = WeaponStats.ConeRadius(spreadDegrees);
            bool hitSomeone = false;
            Vector3 end = origin + view.forward * w.range;

            // Um disparo de escopeta é UMA pancada: soma os bagos por alvo e aplica de uma vez.
            var pelletDamage = new Dictionary<Health, (float damage, Vector3 point, Vector3 direction, HitZone zone)>();

            for (int pellet = 0; pellet < Mathf.Max(1, w.pellets); pellet++)
            {
                Vector3 dir = (view.forward
                    + view.right * UnityEngine.Random.Range(-radius, radius)
                    + view.up * UnityEngine.Random.Range(-radius, radius)).normalized;
                end = TracePellet(origin, dir, w, pelletDamage, ref hitSomeone);
            }

            foreach (var pair in pelletDamage)
            {
                bool wasAlive = !pair.Key.IsDead;
                pair.Key.TakeDamage(new DamageInfo(pair.Value.damage, AttackKind.Ranged, gameObject, pair.Value.direction)
                    { Point = pair.Value.point });
                HitLanded?.Invoke(pair.Value.zone);
                if (wasAlive && pair.Key.IsDead) OnKill(w);
            }

            _bloom = WeaponStats.Bloom(_bloom, w.spreadPerShot, w.maxSpreadDegrees, w.baseSpreadDegrees);
            Kick(w);
            WeaponSkinStore.AddShots(w.Id, 1);
            _visuals.Kick(w.recoilPitch);
            Flash(end);
            Shot?.Invoke(end, hitSomeone);
        }

        /// <summary>
        /// Um bago: atravessa o próprio corpo, para em quem acertar e fura parede fina se a arma tiver força.
        /// Devolve o ponto final para o traçante.
        /// </summary>
        private Vector3 TracePellet(Vector3 origin, Vector3 dir, WeaponData w,
            Dictionary<Health, (float damage, Vector3 point, Vector3 direction, HitZone zone)> pelletDamage, ref bool hitSomeone)
        {
            Vector3 from = origin;
            float travelled = 0f;
            float carry = 1f; // fração de dano que sobrou depois das paredes
            int walls = 0;
            for (int guard = 0; guard < 6; guard++)
            {
                float left = w.range - travelled;
                if (left <= 0.01f) break;
                if (!Physics.Raycast(from, dir, out RaycastHit hit, left, ~0, QueryTriggerInteraction.Ignore))
                    return from + dir * left;
                travelled += hit.distance;

                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null && target == _health)
                {
                    from = hit.point + dir * 0.05f; // o próprio Gabo não segura bala
                    continue;
                }

                var body = hit.collider.attachedRigidbody;
                if (body != null && !body.isKinematic)
                    body.AddForceAtPosition(dir * w.impactForce * carry, hit.point, ForceMode.Impulse);

                if (target != null)
                {
                    if (target.Team == _health.Team) return hit.point;
                    var zone = ZoneOf(target, hit.point);
                    float damage = WeaponStats.Damage(w.damage, travelled, w.falloffStart, w.falloffEnd, w.falloffFloor)
                                   * carry * HitZoneMath.Multiplier(zone, w.headMultiplier);
                    if (pelletDamage.TryGetValue(target, out var sum))
                    {
                        var best = zone > sum.zone ? zone : sum.zone;
                        pelletDamage[target] = (sum.damage + damage, hit.point, dir, best);
                    }
                    else pelletDamage[target] = (damage, hit.point, dir, zone);
                    hitSomeone = true;
                    return hit.point;
                }

                Impacts.Play(hit.point, hit.normal);
                BulletHoles.Place(hit);
                if (w.penetration <= 0f || walls >= 2) return hit.point;

                // Mede a espessura: raio de volta, do fundo da parede até a entrada, só neste colisor.
                float probe = w.penetration;
                var back = new Ray(hit.point + dir * probe, -dir);
                if (!hit.collider.Raycast(back, out RaycastHit exit, probe)) return hit.point;
                float thickness = probe - exit.distance;
                string surface = hit.collider.sharedMaterial != null ? hit.collider.sharedMaterial.name : hit.collider.name;
                float after = PenetrationMath.DamageAfter(carry, thickness, w.penetration, PenetrationMath.SurfaceFactor(surface));
                if (after <= 0f) return hit.point;
                carry = after;
                walls++;
                Impacts.Play(exit.point, exit.normal);
                from = exit.point + dir * 0.02f;
                travelled += thickness;
            }
            return from;
        }

        /// <summary>Cabeça, tronco ou pernas pela altura do acerto no corpo do alvo.</summary>
        private static HitZone ZoneOf(Health target, Vector3 point)
        {
            float height = 1.8f;
            float feet = target.transform.position.y;
            if (target.TryGetComponent(out CharacterController cc))
            {
                height = cc.height;
                feet = target.transform.position.y + cc.center.y - cc.height * 0.5f;
            }
            else if (target.TryGetComponent(out CapsuleCollider cap))
            {
                height = cap.height * target.transform.lossyScale.y;
                feet = target.transform.position.y + (cap.center.y - cap.height * 0.5f) * target.transform.lossyScale.y;
            }
            return HitZoneMath.Classify(HitZoneMath.NormalizedHeight(point.y, feet, height));
        }

        /// <summary>Recuo: padrão fixo ou lado aleatório; parte dele a câmera devolve depois.</summary>
        private void Kick(WeaponData w)
        {
            if (_cameraRig == null) return;
            float pitch, yaw;
            if (w.recoilPattern) (pitch, yaw) = RecoilMath.PatternKick(_shotIndex, w.recoilPitch, w.recoilYaw);
            else (pitch, yaw) = (w.recoilPitch, UnityEngine.Random.Range(-w.recoilYaw, w.recoilYaw));
            _cameraRig.AddRecoil(pitch, yaw);
            _recoilDebtPitch += RecoilMath.Recoverable(pitch, w.recoilReturn);
            _recoilDebtYaw += RecoilMath.Recoverable(yaw, w.recoilReturn);
        }

        /// <summary>Com o dedo fora do gatilho, a mira volta sozinha parte do caminho.</summary>
        private void RecoverRecoil()
        {
            if (_cameraRig == null || Time.time - _lastShotTime < 0.1f) return;
            if (Mathf.Approximately(_recoilDebtPitch, 0f) && Mathf.Approximately(_recoilDebtYaw, 0f)) return;
            float pitch = RecoilMath.RecoverStep(_recoilDebtPitch, 14f, Time.deltaTime);
            float yaw = RecoilMath.RecoverStep(_recoilDebtYaw, 8f, Time.deltaTime);
            _recoilDebtPitch -= pitch;
            _recoilDebtYaw -= yaw;
            _cameraRig.AddRecoil(-pitch, -yaw);
        }

        private void WearAndMaybeJam(WeaponData w)
        {
            _condition[_slot] = JamMath.Wear(_condition[_slot], w.wearPerShot);
            if (!JamMath.Jams(w.jamChance, _condition[_slot], UnityEngine.Random.value)) return;
            _jammed[_slot] = true;
            _burstLeft = 0;
        }

        private void BuildFlashAndTracer()
        {
            var flashGo = new GameObject("Muzzle Flash");
            flashGo.transform.SetParent(transform, false);
            _flash = flashGo.AddComponent<Light>();
            _flash.type = LightType.Point;
            _flash.color = new Color(1f, 0.72f, 0.32f);
            _flash.range = 7f;
            _flash.intensity = 0f;

            // Faísca no cano: esfera emissiva que aparece por dois quadros (luz sozinha some no escuro).
            var meshGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meshGo.name = "Muzzle Flash Mesh";
            var meshCollider = meshGo.GetComponent<Collider>();
            if (meshCollider != null) Destroy(meshCollider);
            meshGo.transform.SetParent(transform, false);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                var flashMaterial = new Material(lit) { name = "Muzzle Flash (runtime)" };
                flashMaterial.EnableKeyword("_EMISSION");
                flashMaterial.SetColor("_BaseColor", new Color(1f, 0.8f, 0.45f));
                flashMaterial.SetColor("_EmissionColor", new Color(6f, 3.4f, 1.2f));
                meshGo.GetComponent<Renderer>().sharedMaterial = flashMaterial;
            }
            meshGo.SetActive(false);
            _flashMesh = meshGo.transform;

            var tracerGo = new GameObject("Tracer");
            tracerGo.transform.SetParent(transform, false);
            var material = tracerMaterial != null ? tracerMaterial : TracerMaterial();
            if (material == null) return; // sem shader no build: o tiro continua, só não desenha o traço
            _tracer = tracerGo.AddComponent<LineRenderer>();
            _tracer.useWorldSpace = true;
            _tracer.positionCount = 2;
            _tracer.widthMultiplier = 0.018f;
            _tracer.numCapVertices = 2;
            _tracer.material = material;
            _tracer.startColor = new Color(1f, 0.85f, 0.55f, 0.9f);
            _tracer.endColor = new Color(1f, 0.85f, 0.55f, 0.05f);
            _tracer.enabled = false;
        }

        private static Material TracerMaterial()
        {
            foreach (var name in new[] { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default" })
            {
                var shader = Shader.Find(name);
                if (shader != null) return new Material(shader) { color = new Color(1f, 0.9f, 0.6f) };
            }
            return null;
        }

        /// <summary>Boca do cano: a do modelo na mão, se houver; senão, uma estimativa no ombro.</summary>
        private Vector3 Muzzle() =>
            _visuals != null && _visuals.HasMuzzle
                ? _visuals.MuzzlePosition
                : transform.position + Vector3.up * 1.35f + transform.forward * 0.45f + transform.right * 0.18f;

        private void Flash(Vector3 hitPoint)
        {
            Vector3 muzzle = Muzzle();
            _flash.transform.position = muzzle;
            _flash.intensity = 7f * (Current != null ? Mathf.Max(0.6f, Current.shake * 120f) : 1f);
            _flashUntil = Time.time + 0.05f;

            if (_flashMesh != null)
            {
                _flashMesh.position = muzzle;
                _flashMesh.rotation = UnityEngine.Random.rotation;
                float pellets = Current != null ? Mathf.Clamp01(Current.pellets / 8f) : 0f;
                float size = Mathf.Lerp(0.09f, 0.17f, pellets);
                _flashMesh.localScale = new Vector3(size, size, size * 1.7f);
                _flashMesh.gameObject.SetActive(true);
            }

            if (_tracer == null) return;
            _tracer.SetPosition(0, muzzle);
            _tracer.SetPosition(1, hitPoint);
            _tracer.enabled = true;
            _tracerUntil = Time.time + 0.04f;
        }

        private void UpdateFlashAndTracer()
        {
            bool expired = Time.time >= _flashUntil;
            if (_flash != null && _flash.intensity > 0f && expired) _flash.intensity = 0f;
            if (_flashMesh != null && expired && _flashMesh.gameObject.activeSelf) _flashMesh.gameObject.SetActive(false);
            if (_tracer != null && _tracer.enabled && Time.time >= _tracerUntil) _tracer.enabled = false;
        }
    }
}
