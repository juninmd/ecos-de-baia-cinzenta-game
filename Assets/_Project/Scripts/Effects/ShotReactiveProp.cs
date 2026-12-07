using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Cenário que responde a bala: caixa de força solta faísca e estala (e pisca a luz perto),
    /// cano vaza vapor ou água pelo furo por alguns segundos. Precisa de um collider no objeto
    /// ou num filho. O gerador de cena põe nos props certos.
    /// </summary>
    public class ShotReactiveProp : MonoBehaviour, IShotReactive
    {
        public enum Reaction { Sparks, Steam, Water }

        [SerializeField] private Reaction reaction = Reaction.Sparks;
        [SerializeField] private float seconds = 6f;
        [SerializeField] private Light flickerLight;

        private ParticleSystem _jet;
        private Vector3 _point, _normal;
        private float _until;
        private float _nextPop;
        private float _baseLight = -1f;
        private AudioSource _loop;

        public void Configure(Reaction kind, Light nearbyLight)
        {
            reaction = kind;
            flickerLight = nearbyLight;
        }

        public void OnShot(RaycastHit hit, Vector3 direction)
        {
            _point = hit.point;
            _normal = hit.normal;
            _until = Time.time + seconds;
            switch (reaction)
            {
                case Reaction.Sparks:
                    if (SurfaceImpacts.Instance != null) SurfaceImpacts.Instance.SparkBurst(_point, _normal, 30);
                    SynthBank.PlayAt(SynthSound.ElectricCrackle, _point, 0.8f, 0.1f);
                    break;
                case Reaction.Steam:
                case Reaction.Water:
                    EnsureJet();
                    _jet.transform.SetPositionAndRotation(_point + _normal * 0.02f, Quaternion.LookRotation(_normal));
                    if (!_jet.isPlaying) _jet.Play();
                    EnsureLoop();
                    _loop.transform.position = _point;
                    if (!_loop.isPlaying) _loop.Play();
                    break;
            }
        }

        private void Update()
        {
            bool active = Time.time < _until;
            if (reaction == Reaction.Sparks)
            {
                if (active && Time.time >= _nextPop)
                {
                    _nextPop = Time.time + Random.Range(0.15f, 0.7f);
                    if (SurfaceImpacts.Instance != null) SurfaceImpacts.Instance.SparkBurst(_point, _normal + Random.insideUnitSphere * 0.4f, Random.Range(4, 14));
                    if (Random.value < 0.4f) SynthBank.PlayAt(SynthSound.ElectricCrackle, _point, 0.35f, 0.2f);
                }
                if (flickerLight != null)
                {
                    if (_baseLight < 0f) _baseLight = flickerLight.intensity;
                    flickerLight.intensity = active ? _baseLight * (Random.value < 0.3f ? 0.1f : 1f) : _baseLight;
                }
                return;
            }
            if (_jet != null && _jet.isPlaying && !active) _jet.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_loop != null && _loop.isPlaying)
            {
                if (!active) _loop.Stop();
                else _loop.volume = 0.5f * Mathf.Clamp01((_until - Time.time) / 2f);
            }
        }

        private void EnsureJet()
        {
            if (_jet != null) return;
            bool steam = reaction == Reaction.Steam;
            var ps = ParticleKit.Build(transform, new ParticleKit.Spec
            {
                Name = steam ? "Vazamento de vapor" : "Vazamento d'água",
                Material = steam ? FxAssets.SmokeMat : FxAssets.SplashMat,
                Gravity = steam ? -0.05f : 1.1f,
                Max = 400,
                Drag = steam ? 2.5f : 0f,
                SizeGrowth = steam ? 5f : 1f,
                FadeOut = true,
                Noise = steam ? 0.6f : 0f,
                Stretch = !steam,
                LengthScale = 1.5f,
                VelocityScale = 0.04f,
                Rotate = steam
            });
            var main = ps.main;
            main.startSpeed = steam ? new ParticleSystem.MinMaxCurve(3f, 5f) : new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startLifetime = steam ? new ParticleSystem.MinMaxCurve(0.6f, 1.2f) : new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSize = steam ? new ParticleSystem.MinMaxCurve(0.08f, 0.15f) : new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
            main.startColor = steam ? new Color(0.85f, 0.87f, 0.9f, 0.35f) : new Color(0.7f, 0.8f, 0.9f, 0.6f);
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = steam ? 60f : 90f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = steam ? 12f : 6f;
            shape.radius = 0.01f;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _jet = ps;
        }

        private void EnsureLoop()
        {
            if (_loop != null) return;
            var go = new GameObject("Som do vazamento");
            go.transform.SetParent(transform, false);
            _loop = go.AddComponent<AudioSource>();
            _loop.loop = true;
            _loop.playOnAwake = false;
            _loop.spatialBlend = 1f;
            _loop.maxDistance = 18f;
            _loop.rolloffMode = AudioRolloffMode.Linear;
            _loop.clip = SynthBank.Instance != null
                ? SynthBank.Instance.Clip(reaction == Reaction.Steam ? SynthSound.SteamHiss : SynthSound.ImpactWater, 0)
                : null;
        }
    }
}
