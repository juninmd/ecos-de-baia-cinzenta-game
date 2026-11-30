// Substitutos mínimos da UnityEngine para rodar as regras puras fora do editor.
namespace UnityEngine
{
    public static class Mathf
    {
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Abs(float a) => a < 0 ? -a : a;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
    public class SerializeField : System.Attribute { }
    public class TextAreaAttribute : System.Attribute { public TextAreaAttribute(int a, int b) { } }
    public class GameObject { }
    public struct Vector3 { public static Vector3 zero => default; }
}
