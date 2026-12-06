using Ecos.AI;
using Ecos.Audio;
using Ecos.Combat;
using Ecos.Investigation;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Destrutível (caixa, vidro, lâmpada): quebra com dano, solta cacos e, se tiver luz, apaga
    /// — atirar nas lâmpadas deixa o beco escuro e ajuda a furtividade.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Breakable : MonoBehaviour
    {
        [SerializeField] private int debris = 6;
        [SerializeField] private float noiseRadius = 8f;

        private void Awake() => GetComponent<Health>().Died += Break;

        private void Break()
        {
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Impact, gameObject);
            SfxBank.Blocked();
            var mine = GetComponentInChildren<Renderer>();
            var b = mine != null ? mine.bounds : new Bounds(transform.position, Vector3.one * 0.5f);
            for (int i = 0; i < debris; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.transform.position = b.center + Vector3.Scale(Random.insideUnitSphere, b.extents);
                s.transform.localScale = b.size * Random.Range(0.12f, 0.25f);
                s.transform.rotation = Random.rotation;
                if (mine != null) s.GetComponent<Renderer>().sharedMaterial = mine.sharedMaterial;
                var rb = s.AddComponent<Rigidbody>();
                rb.AddExplosionForce(3f, b.center, b.size.magnitude, 0.2f, ForceMode.Impulse);
                Destroy(s, 6f);
            }
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            Destroy(gameObject);
        }
    }
}
