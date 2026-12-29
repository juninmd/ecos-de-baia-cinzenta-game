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
        public static float Atan2(float y, float x) => System.MathF.Atan2(y, x);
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
    public class CreateAssetMenuAttribute : System.Attribute { public string menuName, fileName; }
    public class HeaderAttribute : System.Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : System.Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : System.Attribute { public RangeAttribute(float a, float b) { } }

    public class Object
    {
        public string name = "";
        public static void DestroyImmediate(Object o) { }
    }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
    public class GameObject : Object { }
    public static class Physics { public static Vector3 gravity => new(0f, -9.81f, 0f); }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color operator *(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a * k);
        public static Color Lerp(Color x, Color y, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
    }

    /// <summary>Só as operações que as regras puras usam, com as mesmas tolerâncias da Unity.</summary>
    public struct Vector3 : System.IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static Vector3 zero => default;
        public static Vector3 up => new(0f, 1f, 0f);
        public static Vector3 right => new(1f, 0f, 0f);
        public static Vector3 left => new(-1f, 0f, 0f);
        public static Vector3 forward => new(0f, 0f, 1f);
        public static Vector3 back => new(0f, 0f, -1f);

        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;

        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new(a.x / k, a.y / k, a.z / k);

        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) =>
            new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 normal) =>
            v - normal * (Dot(v, normal) / normal.sqrMagnitude);
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis)
        {
            float cos = Mathf.Clamp(Dot(from, to) / (from.magnitude * to.magnitude), -1f, 1f);
            float angle = System.MathF.Acos(cos) * Mathf.Rad2Deg;
            return Dot(axis, Cross(from, to)) < 0f ? -angle : angle;
        }

        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => System.HashCode.Combine(x, y, z);
        public override string ToString() => $"({x}, {y}, {z})";
    }
}
