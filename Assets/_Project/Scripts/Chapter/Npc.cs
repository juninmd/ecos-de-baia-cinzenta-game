using Ecos.Combat;
using UnityEngine;

namespace Ecos.Chapter
{
    /// <summary>
    /// Personagem de cena (Oficial Silva, a vítima): cor própria sem duplicar material
    /// e, opcionalmente, um gatilho do Animator no início (ex.: "Die" deixa o corpo caído).
    /// </summary>
    public class Npc : MonoBehaviour
    {
        [SerializeField] private string displayName = "NPC";
        [SerializeField] private Color tint = Color.white;
        [SerializeField] private bool useTint;
        [SerializeField] private string startTrigger;

        public string DisplayName => displayName;

        public void Configure(string name, Color color, string trigger = null)
        {
            displayName = name;
            tint = color;
            useTint = true;
            startTrigger = trigger;
        }

        private void Start()
        {
            if (useTint)
            {
                var mpb = new MaterialPropertyBlock();
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", tint);
                    r.SetPropertyBlock(mpb);
                }
            }
            if (string.IsNullOrEmpty(startTrigger)) return;
            var animator = GetComponentInChildren<Animator>();
            if (animator != null) new AnimatorBridge(animator).Trigger(startTrigger);
            else if (startTrigger == "Die") transform.rotation *= Quaternion.Euler(-80f, 0f, 0f); // cápsula de teste: deita
        }
    }
}
