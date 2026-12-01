using System;
using System.Collections.Generic;
using Ecos.Audio;
using Ecos.CameraRig;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Arsenal do Gabo, no estilo Max Payne 3 / RE4: botão direito (LT) aproxima a câmera do ombro e
    /// mira pelo centro da tela; botão esquerdo (X) atira. Três armas em <see cref="WeaponData"/>,
    /// com reserva de munição por arma, dispersão que abre com o tiro e recuo na câmera.
    /// A mira sobrevive ao mergulho (shootdodge) e o bullet time vale para o mundo todo.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class Arsenal : MonoBehaviour
    {
        [Header("Armas")]
        [SerializeField] private WeaponData[] loadout = new WeaponData[0];
        [SerializeField] private int startSlot;
        [SerializeField] private Material tracerMaterial;

        private readonly List<WeaponData> _weapons = new();
        private Magazine[] _magazines;
        private int[] _reserve;
        private int _slot;
        private PlayerController _mover;
        private Health _health;
        private AnimatorBridge _anim;
        private CameraTargetRig _cameraRig;
        private Light _flash;
        private Transform _flashMesh;
        private LineRenderer _tracer;
        private float _nextShot;
        private float _bloom;
        private float _flashUntil;
        private float _tracerUntil;

        public bool Aiming { get; private set; }
        public WeaponData Current => _weapons.Count > 0 ? _weapons[Mathf.Clamp(_slot, 0, _weapons.Count - 1)] : null;
        public IReadOnlyList<WeaponData> Loadout => _weapons;
        public int Slot => _slot;
        public Magazine Magazine => _magazines != null && _magazines.Length > 0 ? _magazines[_slot] : null;
        public int Reserve => _reserve != null && _reserve.Length > 0 ? _reserve[_slot] : 0;
        public bool Reloading => Magazine != null && Magazine.Reloading;

        /// <summary>Dispersão atual, em graus: base da arma + o que os tiros abriram.</summary>
        public float Spread => Current != null ? Current.baseSpreadDegrees + _bloom : 0f;

        /// <summary>Disparado em cada tiro: ponto final do traçante e se acertou alguém.</summary>
        public event Action<Vector3, bool> Shot;

        /// <summary>Disparado ao trocar de arma (o HUD pisca o slot novo).</summary>
        public event Action<WeaponData> WeaponChanged;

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
            EnsureLoadout();
            BuildMagazines();
            BuildFlashAndTracer();
        }

        /// <summary>Sem assets na cena (testes, prefab solto), o arsenal ainda funciona com uma pistola.</summary>
        private void EnsureLoadout()
        {
            _weapons.Clear();
            if (loadout != null) foreach (var w in loadout) if (w != null) _weapons.Add(w);
            if (_weapons.Count > 0) return;
            var fallback = ScriptableObject.CreateInstance<WeaponData>();
            fallback.name = "Pistola .45 (padrão)";
            _weapons.Add(fallback);
        }

        private void BuildMagazines()
        {
            _magazines = new Magazine[_weapons.Count];
            _reserve = new int[_weapons.Count];
            for (int i = 0; i < _weapons.Count; i++)
            {
                _magazines[i] = new Magazine(_weapons[i].magazineSize, _weapons[i].reloadSeconds);
                _reserve[i] = Mathf.Max(0, _weapons[i].startReserve);
            }
            _slot = Mathf.Clamp(startSlot, 0, _weapons.Count - 1);
        }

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
            _bloom = WeaponStats.Recover(_bloom, Current != null ? Current.spreadRecoveryPerSecond : 0f, Time.deltaTime);
            UpdateFlashAndTracer();
            if (!canAct) return;

            if (GameInput.ReloadPressed()) BeginReload();

            bool canShoot = Aiming || Covered;
            bool wantsShot = ForceFireRequested
                || (canShoot && (Current != null && Current.automatic ? GameInput.LightAttackHeld() : GameInput.LightAttackPressed()));
            ForceFireRequested = false;
            if (!wantsShot || Time.time < _nextShot) return;

            if (Magazine.Loaded <= 0) BeginReload();
            else if (canShoot) Fire();
        }

        private void HandleSwitchInput()
        {
            for (int i = 0; i < _weapons.Count && i < 3; i++)
            {
                if (!GameInput.WeaponSlotPressed(i)) continue;
                SelectSlot(i);
                return;
            }
            if (GameInput.WeaponCyclePressed()) SelectSlot((_slot + 1) % _weapons.Count);
        }

        /// <summary>Troca de arma. A recarga da arma guardada fica onde parou.</summary>
        public void SelectSlot(int slot)
        {
            if (_weapons.Count == 0) return;
            slot = Mathf.Clamp(slot, 0, _weapons.Count - 1);
            if (slot == _slot) return;
            _slot = slot;
            _bloom = 0f;
            _nextShot = Time.time + 0.22f;
            WeaponChanged?.Invoke(Current);
        }

        /// <summary>Recarrega se houver munição na reserva.</summary>
        public void BeginReload()
        {
            if (Magazine == null || Reserve <= 0) return;
            if (!Magazine.BeginReload()) return;
            _anim.Trigger("Reload");
            SfxBank.Reload();
        }

        private void TickMagazine()
        {
            if (Magazine == null) return;
            bool wasReloading = Magazine.Reloading;
            Magazine.Tick(Time.deltaTime);
            if (!wasReloading || Magazine.Reloading) return;

            // A recarga terminou: o carregador só enche com o que existe na reserva.
            int missing = Magazine.Size - Magazine.LoadedAtReloadStart;
            int taken = Mathf.Min(Mathf.Max(0, missing), Reserve);
            _reserve[_slot] -= taken;
            Magazine.SetLoaded(Magazine.LoadedAtReloadStart + taken);
        }

        /// <summary>Guarda munição achada no cenário. Devolve quantas balas entraram.</summary>
        public int AddAmmo(int slot, int rounds)
        {
            if (_reserve == null || rounds <= 0 || slot < 0 || slot >= _reserve.Length) return 0;
            _reserve[slot] += rounds;
            return rounds;
        }

        /// <summary>Dispara. Público para o tour de prints.</summary>
        public void Fire()
        {
            if (Current == null || Magazine == null || !Magazine.TryFire()) return;
            _nextShot = Time.time + Current.FireInterval;
            _anim.Trigger("Shoot");
            SfxBank.Gunshot();
            CameraShake.Shake(Current.shake, 0.09f);

            Camera cam = Camera.main;
            Transform view = cam != null ? cam.transform : transform;
            // Na cobertura o tiro sai por cima do obstáculo e torto: é tiro às cegas, não mira.
            Vector3 origin = Covered
                ? transform.position + Vector3.up * 0.6f + view.forward * 0.5f
                : view.position + view.forward * 0.8f;
            float spreadDegrees = Covered ? CoverMath.BlindSpread(Spread) : Spread;
            float radius = WeaponStats.ConeRadius(spreadDegrees);
            bool hitSomeone = false;
            Vector3 end = origin + view.forward * Current.range;

            // Um disparo de escopeta é UMA pancada: soma os bagos por alvo e aplica de uma vez.
            // (Antes, a invencibilidade curta descartava quase todos os bagos do mesmo tiro.)
            var pelletDamage = new Dictionary<Health, (float damage, Vector3 point, Vector3 direction)>();

            for (int pellet = 0; pellet < Mathf.Max(1, Current.pellets); pellet++)
            {
                Vector3 dir = (view.forward
                    + view.right * UnityEngine.Random.Range(-radius, radius)
                    + view.up * UnityEngine.Random.Range(-radius, radius)).normalized;

                end = origin + dir * Current.range;
                if (!Physics.Raycast(origin, dir, out RaycastHit hit, Current.range, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                end = hit.point;

                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null && target != _health && target.Team != _health.Team)
                {
                    float damage = WeaponStats.Damage(Current.damage, hit.distance,
                        Current.falloffStart, Current.falloffEnd, Current.falloffFloor);
                    if (pelletDamage.TryGetValue(target, out var sum))
                        pelletDamage[target] = (sum.damage + damage, hit.point, dir);
                    else
                        pelletDamage[target] = (damage, hit.point, dir);
                    hitSomeone = true;
                }

                var body = hit.collider.attachedRigidbody;
                if (body != null && !body.isKinematic)
                    body.AddForceAtPosition(dir * Current.impactForce, hit.point, ForceMode.Impulse);

                Impacts.Play(hit.point, hit.normal);
                BulletHoles.Place(hit.point, hit.normal);
            }

            foreach (var pair in pelletDamage)
                pair.Key.TakeDamage(new DamageInfo(pair.Value.damage, AttackKind.Ranged, gameObject, pair.Value.direction)
                    { Point = pair.Value.point });

            _bloom = WeaponStats.Bloom(_bloom, Current.spreadPerShot, Current.maxSpreadDegrees, Current.baseSpreadDegrees);
            if (_cameraRig != null)
                _cameraRig.AddRecoil(Current.recoilPitch, UnityEngine.Random.Range(-Current.recoilYaw, Current.recoilYaw));
            Flash(end);
            Shot?.Invoke(end, hitSomeone);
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

        private void Flash(Vector3 hitPoint)
        {
            Vector3 muzzle = transform.position + Vector3.up * 1.35f + transform.forward * 0.45f + transform.right * 0.18f;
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
