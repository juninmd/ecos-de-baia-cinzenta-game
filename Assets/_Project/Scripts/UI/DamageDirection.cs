using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// De onde veio o tiro, em ângulo de tela. Sem MonoBehaviour para poder testar:
    /// 0° é na frente do jogador, +90° é à direita, -90° é à esquerda.
    /// </summary>
    public static class DamageDirection
    {
        public static float ScreenAngle(Vector3 cameraForward, Vector3 toSource)
        {
            Vector3 forward = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            Vector3 source = Vector3.ProjectOnPlane(toSource, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f || source.sqrMagnitude < 0.0001f) return 0f;
            return Vector3.SignedAngle(forward, source, Vector3.up);
        }
    }
}
