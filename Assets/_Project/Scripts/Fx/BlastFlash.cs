using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>Clarão curto do estouro: uma luz que apaga em frações de segundo — a leitura do "aconteceu".</summary>
    public class BlastFlash : MonoBehaviour
    {
        private Light _light;
        private float _startedAt;
        private float _duration = 0.3f;
        private float _peak = 9f;

        public static void Spawn(Vector3 at, float radius, float peak = 9f, float seconds = 0.3f)
        {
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
            flash._startedAt = Time.time;
        }

        private void Update()
        {
            float t = (Time.time - _startedAt) / _duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            _light.intensity = _peak * (1f - t) * (1f - t);
        }
    }
}
