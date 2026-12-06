using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// Faíscas e marcas de tiro: um único sistema de partículas no mundo, emitido no ponto
    /// do impacto. Sem instanciar objeto por bala e sem depender de prefab.
    /// </summary>
    public class Impacts : MonoBehaviour
    {
        public static Impacts Instance { get; private set; }

        [SerializeField] private Material sparkMaterial;

        private ParticleSystem _sparks;

        /// <summary>Material criado pelo gerador de cena (garante o shader no build).</summary>
        public void Configure(Material spark) => sparkMaterial = spark;

        private void Awake()
        {
            Instance = this;
            _sparks = CreateSparks();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Emite faíscas no ponto, na direção da normal da superfície.</summary>
        public static void Play(Vector3 point, Vector3 normal)
        {
            if (Instance == null || Instance._sparks == null) return;
            // Com o sistema por material ligado, ele decide (faísca só onde faz sentido).
            if (Ecos.Effects.SurfaceImpacts.Active) return;
            var emit = new ParticleSystem.EmitParams
            {
                position = point + normal * 0.01f,
                applyShapeToPosition = true,
                startLifetime = Random.Range(0.12f, 0.28f),
                startSize = Random.Range(0.02f, 0.05f),
                startColor = new Color(1f, Random.Range(0.55f, 0.85f), 0.25f, 1f),
                velocity = normal * 2f + Random.insideUnitSphere * 2.5f
            };
            Instance._sparks.Emit(emit, Random.Range(5, 10));
        }

        private ParticleSystem CreateSparks()
        {
            var go = new GameObject("Faíscas");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 0.25f;
            main.startSize = 0.03f;
            main.maxParticles = 300;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            var material = sparkMaterial != null ? sparkMaterial : SparkMaterial();
            if (material != null) renderer.material = material;
            ps.Play();
            return ps;
        }

        private static Material SparkMaterial()
        {
            foreach (var name in new[] { "Universal Render Pipeline/Particles/Unlit", "Sprites/Default", "Unlit/Color" })
            {
                var shader = Shader.Find(name);
                if (shader != null) return new Material(shader) { color = new Color(1f, 0.8f, 0.4f) };
            }
            return null;
        }
    }
}
