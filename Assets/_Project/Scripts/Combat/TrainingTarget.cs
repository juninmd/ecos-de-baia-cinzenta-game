using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Alvo de treino do tour instrumentado: cápsula com vida e combate, sem IA. Serve para medir
    /// tempo-para-matar de cada arma no build de verdade (não no papel). Só existe quando o tour cria.
    /// </summary>
    public class TrainingTarget : MonoBehaviour
    {
        public Health Health { get; private set; }

        private Material _material;

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        /// <summary>Cria um alvo parado em <paramref name="position"/>, com a vida pedida.</summary>
        public static TrainingTarget Spawn(Vector3 position, float health = 60f)
        {
            var root = new GameObject("Alvo de treino");
            root.transform.position = position;

            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Visual";
            capsule.transform.SetParent(root.transform, false);
            capsule.transform.localPosition = Vector3.up * 1f;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material material = null;
            if (shader != null)
            {
                material = new Material(shader) { name = "Alvo (runtime)" };
                material.SetColor("_BaseColor", new Color(0.45f, 0.18f, 0.16f));
                capsule.GetComponent<Renderer>().sharedMaterial = material;
            }

            var target = root.AddComponent<TrainingTarget>();
            target._material = material; // criado em runtime: Destroy(gameObject) não libera sozinho
            target.Health = root.AddComponent<Health>();
            target.Health.Configure(Team.Enemy, health);
            var combatant = root.AddComponent<Combatant>();
            combatant.Configure("Alvo", false);
            return target;
        }
    }
}
