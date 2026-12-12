// Substitutos mínimos da UnityEngine para rodar as regras puras fora do editor.
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = System.MathF.PI;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Abs(float a) => a < 0 ? -a : a;
        public static float Sqrt(float a) => System.MathF.Sqrt(a);
        public static float Exp(float a) => System.MathF.Exp(a);
        public static float Tan(float a) => System.MathF.Tan(a);
        public static float Sin(float a) => System.MathF.Sin(a);
        public static float Cos(float a) => System.MathF.Cos(a);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Abs(b - a) > 1e-6f ? Clamp01((v - a) / (b - a)) : 0f;
        public static bool Approximately(float a, float b) => Abs(a - b) < 1e-6f;
    }
    public class SerializeField : System.Attribute { }
    public class TextAreaAttribute : System.Attribute { public TextAreaAttribute(int a, int b) { } }
    public class GameObject { }
    public struct Vector3 { public static Vector3 zero => default; }
}
