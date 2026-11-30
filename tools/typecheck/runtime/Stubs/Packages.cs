// Substitutos mínimos dos tipos de pacote (Cinemachine 3, SRP Core) usados pelo runtime.
using UnityEngine;
namespace Unity.Cinemachine
{
    public struct LensSettings { public float FieldOfView; }
    public struct PrioritySettings
    {
        public int Value;
        public static implicit operator PrioritySettings(int v) => new PrioritySettings { Value = v };
        public static implicit operator int(PrioritySettings p) => p.Value;
    }
    public class CinemachineCamera : MonoBehaviour
    {
        public LensSettings Lens;
        public PrioritySettings Priority;
        public Transform Follow;
        public Transform LookAt;
    }
    public class CinemachineThirdPersonFollow : MonoBehaviour
    {
        public Vector3 ShoulderOffset;
        public float VerticalArmLength;
        public float CameraSide;
        public float CameraDistance;
        public Vector3 Damping;
    }
}
namespace UnityEngine.Rendering
{
    public class Volume : MonoBehaviour { public float weight; public bool isGlobal; public float priority; }
}
