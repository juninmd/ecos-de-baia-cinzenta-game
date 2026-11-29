using UnityEngine;

namespace Ecos.Cinematics
{
    /// <summary>Sequência de planos tocada pelo <see cref="CutscenePlayer"/>.</summary>
    public class Cutscene : MonoBehaviour
    {
        public string id = "cutscene";
        public bool fadeInFromBlack;
        public bool fadeOutToBlack;
        public bool skippable = true;
        public CutsceneShot[] shots = new CutsceneShot[0];

        public float TotalDuration
        {
            get
            {
                float t = 0f;
                foreach (var s in shots) t += s.duration;
                return t;
            }
        }
    }
}
