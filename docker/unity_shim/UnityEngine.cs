// Minimal headless stand-in for the parts of the UnityEngine API used by
// SocraticSwarm's simulation scripts (Assets/Scripts). Written for the OSRR
// replication; NOT Unity. Math types follow Unity semantics; rendering types
// are no-ops; Physics.Raycast hits a flat terrain plane at Physics.TerrainHeight;
// the tiny "scene" (Start/Update/Destroy scheduling) is driven by SceneRunner.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public override string ToString() { return string.Format("({0:F1}, {1:F1})", x, y); }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public float magnitude { get { return (float)Math.Sqrt(x * x + y * y + z * z); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public Vector3 normalized {
            get { float m = magnitude; return m > 1e-5f ? new Vector3(x / m, y / m, z / m) : zero; }
        }
        public void Scale(Vector3 s) { x *= s.x; y *= s.y; z *= s.z; }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static Vector3 MoveTowards(Vector3 cur, Vector3 target, float maxDelta) {
            Vector3 d = target - cur; float m = d.magnitude;
            if (m <= maxDelta || m == 0f) return target;
            return cur + d / m * maxDelta;
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 9.99999944E-11f; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public override bool Equals(object o) { return o is Vector3 && this == (Vector3)o; }
        public override int GetHashCode() { return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2); }
        public override string ToString() { return string.Format("({0:F1}, {1:F1}, {2:F1})", x, y, z); }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity { get { return new Quaternion(0, 0, 0, 1); } }
        public static Quaternion Euler(float ex, float ey, float ez) {
            // Unity order: Z, then X, then Y (degrees)
            double d = Math.PI / 360.0;
            double cx = Math.Cos(ex * d), sx = Math.Sin(ex * d), cy = Math.Cos(ey * d), sy = Math.Sin(ey * d), cz = Math.Cos(ez * d), sz = Math.Sin(ez * d);
            return new Quaternion((float)(cy * sx * cz + sy * cx * sz), (float)(sy * cx * cz - cy * sx * sz),
                                  (float)(cy * cx * sz - sy * sx * cz), (float)(cy * cx * cz + sy * sx * sz));
        }
        public static Quaternion Euler(Vector3 e) { return Euler(e.x, e.y, e.z); }
        public static Quaternion Inverse(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        public static Quaternion operator *(Quaternion a, Quaternion b) {
            return new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
                                  a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) {
            t = Mathf.Clamp01(t);
            float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
            if (dot < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); dot = -dot; }
            Quaternion r = new Quaternion(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t);
            float n = (float)Math.Sqrt(r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w);
            return new Quaternion(r.x / n, r.y / n, r.z / n, r.w / n);
        }
        public Vector3 eulerAngles {
            get {
                double sinp = 2 * (w * x - y * z);
                double ex = Math.Abs(sinp) >= 1 ? Math.PI / 2 * Math.Sign(sinp) : Math.Asin(sinp);
                double ey = Math.Atan2(2 * (w * y + x * z), 1 - 2 * (x * x + y * y));
                double ez = Math.Atan2(2 * (w * z + x * y), 1 - 2 * (x * x + z * z));
                Func<double, float> n = a => { float deg = (float)(a * 180.0 / Math.PI); return deg < 0 ? deg + 360f : deg; };
                return new Vector3(n(ex), n(ey), n(ez));
            }
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color red { get { return new Color(1, 0, 0); } }
        public static Color green { get { return new Color(0, 1, 0); } }
        public static Color yellow { get { return new Color(1, 0.92f, 0.016f); } }
        public static Color cyan { get { return new Color(0, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0); } }
        public static Color white { get { return new Color(1, 1, 1); } }
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; }
    }

    public struct RaycastHit
    {
        public float distance;
        public Vector3 point;
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public const float Rad2Deg = 57.29578f;
        public const float Deg2Rad = 0.0174532924f;
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        public static float Exp(float a) { return (float)Math.Exp(a); }
        public static float Log(float a) { return (float)Math.Log(a); }
        public static float Abs(float a) { return Math.Abs(a); }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Sign(float a) { return a >= 0f ? 1f : -1f; }
        public static float Atan(float a) { return (float)Math.Atan(a); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float Sqrt(float a) { return (float)Math.Sqrt(a); }
    }

    public static class Random
    {
        public static System.Random rng = new System.Random(0);
        public static float Range(float lo, float hi) { return lo + (float)rng.NextDouble() * (hi - lo); }
        public static int Range(int lo, int hi) { return hi <= lo ? lo : rng.Next(lo, hi); }
        public static float value { get { return (float)rng.NextDouble(); } }
    }

    public static class Time
    {
        public static float deltaTime = 0.02f;
        public static float timeScale = 1f;
        public static float time = 0f;
    }

    public static class Debug
    {
        public static bool Verbose = true;
        public static Func<string, bool> Filter = null;
        public static int LogCount = 0;
        public static void Log(object o) {
            LogCount++; string s = "" + o;
            if (Verbose || (Filter != null && Filter(s))) Console.WriteLine("[unity] " + s);
        }
        public static void LogError(object o) { Console.WriteLine("[unity][error] " + o); }
        public static void DrawLine(Vector3 a, Vector3 b) { }
        public static void DrawLine(Vector3 a, Vector3 b, Color c) { }
        public static void DrawRay(Vector3 a, Vector3 b) { }
        public static void DrawRay(Vector3 a, Vector3 b, Color c) { }
    }

    public static class Physics
    {
        // Flat ground plane standing in for the Unity terrain asset.
        public static float TerrainHeight = 100f;
        public static bool Raycast(Vector3 origin, Vector3 dir, out RaycastHit hit) {
            hit = new RaycastHit();
            if (dir.y >= 0 || origin.y <= TerrainHeight) return false;
            float t = (origin.y - TerrainHeight) / -dir.normalized.y;
            hit.distance = t; hit.point = origin + dir.normalized * t;
            return true;
        }
        public static bool Raycast(Ray r, out RaycastHit hit) { return Raycast(r.origin, r.direction, out hit); }
    }

    public class Object
    {
        public string name = "";
        internal bool destroyed;
        public static void Destroy(Object o) { if (o != null) SceneRunner.Destroy(o); }
        public static void Destroy(Object o, float t) { Destroy(o); }
        public static void DestroyImmediate(Object o) { Destroy(o); }
        public static implicit operator bool(Object o) { return !ReferenceEquals(o, null) && !o.destroyed; }
        public static Object Instantiate(Object original, Vector3 pos, Quaternion rot) {
            GameObject src = original as GameObject;
            if (src == null) throw new NotSupportedException("Instantiate supports GameObjects only");
            GameObject go = new GameObject(src.name + "(Clone)");
            go.transform.position = pos; go.transform.rotation = rot;
            foreach (Component c in src.components)
                if (!(c is Transform)) go.AddComponent(c.GetType());
            return go;
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform { get { return gameObject.transform; } }
        public T GetComponent<T>() where T : Component { return gameObject.GetComponent<T>(); }
    }

    public class Behaviour : Component { public bool enabled = true; }

    public class MonoBehaviour : Behaviour { }

    public class Transform : Component
    {
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;
    }

    public class Rigidbody : Component
    {
        public Quaternion rotation { get { return transform.rotation; } set { transform.rotation = value; } }
        public Vector3 velocity;
    }

    public class Collision { }

    public class GameObject : Object
    {
        internal List<Component> components = new List<Component>();
        public Transform transform;
        public bool isPrefab;
        public GameObject() : this("GameObject") { }
        public GameObject(string name) {
            this.name = name;
            transform = new Transform(); transform.gameObject = this; components.Add(transform);
        }
        public Component AddComponent(Type t) {
            Component c = (Component)Activator.CreateInstance(t);
            c.gameObject = this; components.Add(c);
            if (c is MonoBehaviour && !isPrefab) SceneRunner.Register((MonoBehaviour)c);
            return c;
        }
        public T AddComponent<T>() where T : Component { return (T)AddComponent(typeof(T)); }
        public T GetComponent<T>() where T : Component {
            foreach (Component c in components) if (c is T) return (T)c;
            // Lazily provide physics/render components the prefab would carry.
            if (typeof(T) == typeof(Rigidbody) || typeof(T) == typeof(Renderer) || typeof(T) == typeof(MeshRenderer))
                return (T)AddComponent(typeof(T) == typeof(Renderer) ? typeof(MeshRenderer) : typeof(T));
            return null;
        }
        public IEnumerable<Component> AllComponents { get { return components; } }
    }

    // ---- rendering no-ops ----
    public class Shader : Object { public static Shader Find(string n) { return new Shader(); } }
    public class Texture : Object { }
    public class Texture2D : Texture {
        public Texture2D(int w, int h) { }
        public void SetPixel(int x, int y, Color c) { }
        public void Apply() { }
    }
    public class Material : Object { public Texture mainTexture; public Color color; public Shader shader; }
    public class Renderer : Component { public Material material = new Material(); }
    public class MeshRenderer : Renderer { }
    public class Mesh : Object {
        public Vector3[] vertices; public Vector2[] uv; public int[] triangles;
        public void RecalculateNormals() { }
    }
    public class MeshFilter : Component { public Mesh mesh; }

    // ---- minimal scene loop: Start (deferred), Update, deferred Destroy/OnDestroy ----
    public static class SceneRunner
    {
        static List<MonoBehaviour> live = new List<MonoBehaviour>();
        static List<MonoBehaviour> pendingStart = new List<MonoBehaviour>();
        static List<Object> pendingDestroy = new List<Object>();
        const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static void Register(MonoBehaviour b) { pendingStart.Add(b); }
        public static void Destroy(Object o) { if (!pendingDestroy.Contains(o)) pendingDestroy.Add(o); }
        public static IEnumerable<MonoBehaviour> Live { get { return live; } }

        public static void Call(object target, string method, params object[] args) {
            MethodInfo m = target.GetType().GetMethod(method, BF, null, Type.EmptyTypes, null);
            if (m != null) m.Invoke(target, args);
        }

        public static void Frame() {
            // Start every object that has not started yet (also those created during Start)
            while (pendingStart.Count > 0) {
                var batch = new List<MonoBehaviour>(pendingStart); pendingStart.Clear();
                foreach (var b in batch) { if (b.destroyed || b.gameObject.destroyed) continue; live.Add(b); Call(b, "Start"); }
            }
            foreach (var b in new List<MonoBehaviour>(live)) {
                if (b.destroyed || b.gameObject.destroyed || pendingDestroy.Contains(b.gameObject)) continue;
                Call(b, "Update");
            }
            Time.time += Time.deltaTime;
        }

        public static void EndOfFrame() {
            while (pendingDestroy.Count > 0) {
                var batch = new List<Object>(pendingDestroy); pendingDestroy.Clear();
                foreach (var o in batch) {
                    if (o.destroyed) continue;
                    GameObject go = o as GameObject;
                    if (go != null) {
                        foreach (var c in go.components) {
                            c.destroyed = true;
                            var mb = c as MonoBehaviour;
                            if (mb != null) { live.Remove(mb); pendingStart.Remove(mb); Call(mb, "OnDestroy"); }
                        }
                    }
                    o.destroyed = true;
                }
            }
        }
    }
}
