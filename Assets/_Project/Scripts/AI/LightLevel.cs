using UnityEngine;

namespace Ecos.AI
{
    /// <summary>
    /// Quanta luz bate num ponto (0 breu, 1 claro), somando as luzes pontuais e spots próximas
    /// e uma base da luz ambiente. Barato: a lista de luzes é refeita a cada poucos segundos.
    /// Serve para a furtividade: nas sombras do beco o Gabo demora mais para ser visto.
    /// </summary>
    public static class LightLevel
    {
        private static Light[] _lights = new Light[0];
        private static float _refreshAt = -1f;
        public static float Ambient = 0.18f;

        public static float At(Vector3 p)
        {
            if (Time.time >= _refreshAt)
            {
                _lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                _refreshAt = Time.time + 3f;
            }
            float sum = Ambient;
            foreach (var l in _lights)
            {
                if (l == null || !l.isActiveAndEnabled) continue;
                if (l.type == LightType.Directional) { sum += 0.25f * l.intensity; continue; }
                Vector3 d = p - l.transform.position;
                float dist = d.magnitude;
                if (dist > l.range) continue;
                float att = 1f - dist / Mathf.Max(0.01f, l.range);
                if (l.type == LightType.Spot)
                {
                    float ang = Vector3.Angle(l.transform.forward, d);
                    if (ang > l.spotAngle * 0.5f) continue;
                }
                sum += att * att * Mathf.Min(l.intensity, 3f) * 0.5f;
            }
            return Mathf.Clamp01(sum);
        }
    }
}
