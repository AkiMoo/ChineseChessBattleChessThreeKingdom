// ============================================================
// UnityEngine 最小桩（Stub）
// 目的：让项目真实源码（ChessBoard / MoveValidator / DiamondBoard /
//       SynergyManager / ChessPiece 等）能在纯 .NET 下编译并运行，
//       从而离线模拟测试游戏逻辑，无需打开 Unity。
// 只实现源码实际用到的 API。
// ============================================================
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    // ---------- Mathf ----------
    public static class Mathf
    {
        public static int Abs(int v) => Math.Abs(v);
        public static float Abs(float v) => Math.Abs(v);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
    }

    // ---------- Vector ----------
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
    }

    // ---------- Color ----------
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color red => new Color(1, 0, 0, 1);
        public static Color green => new Color(0, 1, 0, 1);
        public static Color blue => new Color(0, 0, 1, 1);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f, 1);
        public static Color yellow => new Color(1, 0.92f, 0.016f, 1);
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a);
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
    }

    // ---------- Debug ----------
    public static class Debug
    {
        public static bool EnableLog = true;
        public static void Log(object msg) { if (EnableLog) Console.WriteLine(msg); }
        public static void LogWarning(object msg) { if (EnableLog) Console.WriteLine("[WARN] " + msg); }
        public static void LogError(object msg) { Console.WriteLine("[ERROR] " + msg); }
        public static void Assert(bool cond, string msg = "") { if (!cond) Console.WriteLine("[ASSERT-FAIL] " + msg); }
    }

    // ---------- Random ----------
    public static class Random
    {
        static System.Random rng = new System.Random(12345);
        public static void InitState(int seed) => rng = new System.Random(seed);
        public static float value => (float)rng.NextDouble();
        public static int Range(int min, int max) => rng.Next(min, max);
        public static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }

    // ---------- Time ----------
    public static class Time
    {
        public static float deltaTime => 0.016f;
        public static float time => 0f;
    }

    // ---------- 属性 ----------
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class | AttributeTargets.Property)]
    public class SerializeField : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class HeaderAttribute : Attribute { public HeaderAttribute(string t) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) { } }

    [AttributeUsage(AttributeTargets.Class)]
    public class CreateAssetMenuAttribute : Attribute
    {
        public string fileName, menuName;
        public int order;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class NonSerializedAttribute : Attribute { }

    // ---------- ScriptableObject ----------
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public class Object
    {
        public string name = "";
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
    }

    public class MonoBehaviour : Object
    {
        public GameObject gameObject { get; } = new GameObject("MonoBehaviour");

        public Coroutine StartCoroutine(System.Collections.IEnumerator routine) => new Coroutine();
        public void StopAllCoroutines() { }
        public static void DontDestroyOnLoad(Object target) { }
    }

    public class Coroutine { }

    public class Sprite : Object { }

    public class GameObject : Object
    {
        readonly Dictionary<Type, Object> components = new Dictionary<Type, Object>();

        public GameObject() { }
        public GameObject(string name) { this.name = name; }

        public T AddComponent<T>() where T : Object, new()
        {
            var c = new T();
            components[typeof(T)] = c;
            return c;
        }

        public T GetComponent<T>() where T : Object
            => components.TryGetValue(typeof(T), out var c) ? (T)c : null;
    }

    // ---------- JsonUtility（离线不落盘，测试只关心不抛异常） ----------
    public static class JsonUtility
    {
        public static string ToJson(object obj, bool prettyPrint = false) => "{}";
        public static T FromJson<T>(string json) => default;
    }

    // ---------- Resources / PlayerPrefs（离线测试用内存实现） ----------
    public static class Resources
    {
        public static T[] LoadAll<T>(string path) where T : Object => new T[0];
        public static T Load<T>(string path) where T : Object => null;
    }

    public static class PlayerPrefs
    {
        static readonly Dictionary<string, string> store = new Dictionary<string, string>();

        public static string GetString(string key, string def = "") => store.TryGetValue(key, out var v) ? v : def;
        public static void SetString(string key, string value) => store[key] = value;

        public static int GetInt(string key, int def = 0)
            => store.TryGetValue(key, out var v) && int.TryParse(v, out var i) ? i : def;
        public static void SetInt(string key, int value) => store[key] = value.ToString();

        public static float GetFloat(string key, float def = 0f)
            => store.TryGetValue(key, out var v) && float.TryParse(v, out var f) ? f : def;
        public static void SetFloat(string key, float value) => store[key] = value.ToString();

        public static bool HasKey(string key) => store.ContainsKey(key);
        public static void DeleteKey(string key) => store.Remove(key);
        public static void Save() { }
    }

    // ---------- 协程（离线测试不真正执行协程，只保证可编译） ----------
    public class WaitForSeconds { public WaitForSeconds(float s) { } }
}
