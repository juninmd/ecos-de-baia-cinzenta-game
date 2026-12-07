using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Chuva que reage: anéis abrindo nas poças, gotas grossas pingando de beirais e, de vez em
    /// quando, um pingo forte com "ploc". Só perto da câmera (o resto ninguém vê).
    /// </summary>
    public class RainRipples : MonoBehaviour
    {
        [SerializeField] private float ripplesPerSecondPerPuddle = 7f;
        [SerializeField] private float radius = 22f;
        [SerializeField] private float dripsPerSecond = 3f;

        private float _rippleCarry, _dripCarry;

        private void Update()
        {
            var impacts = SurfaceImpacts.Instance;
            var cam = Camera.main;
            if (impacts == null || cam == null || Time.deltaTime <= 0f) return;
            Vector3 eye = cam.transform.position;

            var puddles = PuddleRegistry.All;
            _rippleCarry += ripplesPerSecondPerPuddle * puddles.Count * Time.deltaTime;
            while (_rippleCarry >= 1f && puddles.Count > 0)
            {
                _rippleCarry -= 1f;
                var b = puddles[Random.Range(0, puddles.Count)];
                Vector3 p = new(Random.Range(b.min.x, b.max.x), b.max.y, Random.Range(b.min.z, b.max.z));
                if ((p - eye).sqrMagnitude > radius * radius) continue;
                impacts.Ripple(p, Random.Range(0.08f, 0.18f));
            }

            _dripCarry += dripsPerSecond * Time.deltaTime;
            while (_dripCarry >= 1f)
            {
                _dripCarry -= 1f;
                Vector3 around = eye + new Vector3(Random.Range(-10f, 10f), 6f, Random.Range(-10f, 10f));
                if (!Physics.Raycast(around, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.7f) continue;
                // Gota grossa de beiral: só onde há algo em cima (marquise, passarela).
                bool sheltered = Physics.Raycast(hit.point + Vector3.up * 0.2f, Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore);
                if (!sheltered && Random.value > 0.25f) continue;
                if (PuddleRegistry.Contains(hit.point)) impacts.Splash(hit.point, 0.35f);
                else impacts.Ripple(hit.point, 0.1f);
                SynthBank.PlayAt(SynthSound.WaterDrip, hit.point, 0.12f, 0.25f, 12f);
            }
        }
    }
}
