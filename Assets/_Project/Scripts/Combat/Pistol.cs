using System;
using Ecos.Audio;
using Ecos.Core;
using Ecos.Fx;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Pistola de serviço do Gabo, no estilo Max Payne / RE4: botão direito (LT) aproxima a
    /// câmera do ombro e mira pelo centro da tela; botão esquerdo (X) atira.
    /// O tiro é um raio com dispersão, dano em Health, faísca no impacto e empurrão em Rigidbody.
    /// A esquiva mirando vira um mergulho (shootdodge) e o bullet time vale para o mundo todo.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class Pistol : MonoBehaviour
    {
        [Header("Pistola")]
        [SerializeField] private float damage = 26f;
        [SerializeField] private float range = 60f;
        [SerializeField] private float fireInterval = 0.22f;
        [SerializeField] private int magazineSize = 12;
        [SerializeField] private float reloadSeconds = 1.35f;
        [SerializeField] private float spreadDegrees = 0.7f;
        [SerializeField] private float impactForce = 5f;
        [SerializeField] private Material tracerMaterial;

        private PlayerController _mover;
        private Health _health;
        private AnimatorBridge _anim;
        private Magazine _magazine;
        private Light _flash;
        private LineRenderer _tracer;
        private float _nextShot;
        private float _flashUntil;
        private float _tracerUntil;

        public bool Aiming { get; private set; }
        public Magazine Magazine => _magazine;
        public bool Reloading => _magazine != null && _magazine.Reloading;

        /// <summary>Disparado em cada tiro: ponto final do traçante e se acertou alguém.</summary>
        public event Action<Vector3, bool> Shot;

        /// <summary>Ganchos do tour automático (o tour não consegue apertar botões).</summary>
        public bool ForceAim { get; set; }
        public bool ForceFireRequested { get; set; }

        /// <summary>
        /// Mira presa por outro sistema (Último Recurso): o Gabo no chão continua apontando e
        /// atirando sem o jogador precisar segurar o botão direito.
        /// </summary>
        public bool AimLocked { get; set; }

        /// <summary>Material do traçante criado pelo gerador de cena (fica no build).</summary>
        public void Configure(Material tracer) => tracerMaterial = tracer;

        private void Awake()
        {
            _mover = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _anim = new AnimatorBridge(GetComponentInChildren<Animator>());
            _magazine ??= new Magazine(magazineSize, reloadSeconds);
            BuildFlashAndTracer();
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

            _magazine.Tick(Time.deltaTime);
            UpdateFlashAndTracer();
            if (!canAct) return;

            if (GameInput.ReloadPressed()) BeginReload();

            bool wantsShot = ForceFireRequested || (Aiming && GameInput.LightAttackPressed());
            ForceFireRequested = false;
            if (!wantsShot || Time.time < _nextShot) return;

            if (_magazine.Loaded <= 0) BeginReload();
            else if (Aiming) Fire();
        }

        /// <summary>Recarrega se houver espaço no carregador.</summary>
        public void BeginReload()
        {
            if (!_magazine.BeginReload()) return;
            _anim.Trigger("Reload");
            SfxBank.Reload();
        }

        /// <summary>Dispara um raio pela mira. Público para o tour de prints.</summary>
        public void Fire()
        {
            if (!_magazine.TryFire()) return;
            _nextShot = Time.time + fireInterval;
            _anim.Trigger("Shoot");
            SfxBank.Gunshot();
            CameraShake.Shake(0.045f, 0.09f);

            Camera cam = Camera.main;
            Transform view = cam != null ? cam.transform : transform;
            Vector3 origin = view.position + view.forward * 0.8f;
            Vector3 dir = view.forward;
            float spread = Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
            dir = (dir + view.right * UnityEngine.Random.Range(-spread, spread)
                       + view.up * UnityEngine.Random.Range(-spread, spread)).normalized;

            bool hitSomeone = false;
            Vector3 end = origin + dir * range;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null && target != _health && target.Team != _health.Team)
                {
                    target.TakeDamage(new DamageInfo(damage, AttackKind.Ranged, gameObject, dir));
                    hitSomeone = true;
                }

                var body = hit.collider.attachedRigidbody;
                if (body != null && !body.isKinematic)
                    body.AddForceAtPosition(dir * impactForce, hit.point, ForceMode.Impulse);

                Impacts.Play(hit.point, hit.normal);
            }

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
            _flash.intensity = 7f;
            _flashUntil = Time.time + 0.05f;
            if (_tracer == null) return;
            _tracer.SetPosition(0, muzzle);
            _tracer.SetPosition(1, hitPoint);
            _tracer.enabled = true;
            _tracerUntil = Time.time + 0.04f;
        }

        private void UpdateFlashAndTracer()
        {
            if (_flash != null && _flash.intensity > 0f && Time.time >= _flashUntil) _flash.intensity = 0f;
            if (_tracer != null && _tracer.enabled && Time.time >= _tracerUntil) _tracer.enabled = false;
        }
    }
}
