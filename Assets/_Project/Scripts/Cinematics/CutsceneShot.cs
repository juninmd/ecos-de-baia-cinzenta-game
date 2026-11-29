using System;
using UnityEngine;

namespace Ecos.Cinematics
{
    /// <summary>
    /// Um plano da cutscene: a câmera vai de <see cref="camFrom"/> a <see cref="camTo"/> olhando
    /// de <see cref="lookFrom"/> a <see cref="lookTo"/>, com uma fala legendada. Opcionalmente
    /// move um ator (anda de A para B) ou dispara um gatilho do Animator dele.
    /// </summary>
    [Serializable]
    public class CutsceneShot
    {
        public float duration = 3f;
        [Header("Câmera (mundo)")]
        public Vector3 camFrom;
        public Vector3 camTo;
        public Vector3 lookFrom;
        public Vector3 lookTo;
        public float fov = 40f;

        [Header("Legenda")]
        public string speaker;
        [TextArea(2, 4)] public string line;

        [Header("Ator (opcional)")]
        public Transform actor;
        public bool moveActor;
        public Vector3 actorFrom;
        public Vector3 actorTo;
        public string actorTrigger;
    }
}
