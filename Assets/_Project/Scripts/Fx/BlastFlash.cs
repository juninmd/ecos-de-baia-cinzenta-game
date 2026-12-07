using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>Clarão curto do estouro: uma luz que apaga em frações de segundo — a leitura do "aconteceu".</summary>
    public class BlastFlash : MonoBehaviour
    {
        private Light _light;
        private Transform _sphere;
        private Material _material;
        private float _sphereRadius = 1f;
        private float _startedAt;
        private float _duration = 0.3f;
        private float _peak = 9f;

        public static void Spawn(Vector3 at, float radius, float peak = 9f, float seconds = 0.3f)
        {
            Ecos.Effects.ExplosionFx.Trigger(at, radius);
            var go = new GameObject("Clarão da granada");
            go.transform.position = at + Vector3.up * 0.4f;

            var flash = go.AddComponent<BlastFlash>();
            flash._light = go.AddComponent<Light>();
            flash._light.type = LightType.Point;
            flash._light.color = new Color(1f, 0.72f, 0.38f);
            flash._light.range = Mathf.Max(2f, radius * 2.2f);
            flash._light.intensity = peak;
            flash._light.shadows = LightShadows.None;
            flash._peak = peak;
            flash._duration = Mathf.Max(0.05f, seconds);
            flash._startedAt = Time.unscaledTime;

            // Bola de fogo: esfera emissiva que cresce — dá volume ao estouro mesmo sem prefab.
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = sphere.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            sphere.name = "Bola de fogo";
            sphere.transform.SetParent(go.transform, false);
            sphere.transform.localScale = Vector3.one * 0.5f;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                var material = new Material(lit) { name = "Explosão (runtime)" };
                material.EnableKeyword("_EMISSION");
                material.SetColor("_BaseColor", new Color(1f, 0.62f, 0.2f));
                material.SetColor("_EmissionColor", new Color(5f, 2.2f, 0.6f));
                sphere.GetComponent<Renderer>().sharedMaterial = material;
                flash._material = material;
            }
            flash._sphere = sphere.transform;
            flash._sphereRadius = Mathf.Max(0.8f, radius * 0.75f);
        }

        private void Update()
        {
            float t = (Time.unscaledTime - _startedAt) / _duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            _light.intensity = _peak * (1f - t) * (1f - t);
            if (_sphere != null)
                _sphere.localScale = Vector3.one * Mathf.Lerp(0.5f, _sphereRadius, Mathf.Sqrt(t));
        }

        // O material é criado em runtime: destruir o objeto não libera ele (vazava um por estouro).
        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
