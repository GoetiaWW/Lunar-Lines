// Test doubles only. No game, BepInEx or Unity binaries are needed for these checks.
using System;
using System.Collections.Generic;
using DevGoetia.MoonSweepGuide;
using MoonCleaners;
using UnityEngine;
using UnityEngine.InputSystem;
using Vec = System.Numerics.Vector3;
using Object = UnityEngine.Object;

static class GuideChecks
{
    static void Assert(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Console.WriteLine("PASS  " + description);
    }

    static void Main()
    {
        new Plugin().Load();
        var guide = new SweepRails(IntPtr.Zero);
        guide.LateUpdate();
        Assert(LineRenderer.All.Count == 0, "No guides on foot");
        var car = Object.Player.mountedVehicle = new MoonPrototypeVehicle { IsDriven=true, Cleaning=true };
        car.SweepingFrame.position = new Vector3(10,0,10);
        car.CleaningWidth = 2f;
        Plugin.Thickness.Value = float.NaN;
        guide.LateUpdate();
        var left = LineRenderer.All[0];
        var right = LineRenderer.All[1];
        Assert(left.enabled && right.enabled && left.Points[0].X == 9 && right.Points[0].X == 11,
            "Both rails use half the live width");
        Assert(left.Points[0].Z == 12 && left.Points[10].Z > 15, "Start at brush offset and extend ahead");
        Assert(left.widthMultiplier == .028f && right.widthMultiplier == .028f, "Default thickness for NaN");
        Plugin.Length.Value = Plugin.Lift.Value = float.NaN;
        guide.LateUpdate();
        Assert(left.enabled && left.Points[10].Z == 15.4f && left.Points[10].Y == .055f,
            "Default reach and lift for NaN");
        Plugin.Length.Value = 3.4f;
        Plugin.Lift.Value = .055f;
        car.CleaningWidth = 3.5f;
        car.SweepingFrame.forward = Vector3.UnitX;
        car.SweepingFrame.right = -Vector3.UnitZ;
        guide.LateUpdate();
        Assert(left.Points[0].Z-right.Points[0].Z == 3.5f && left.Points[10].X>15,
            "Changed width and 90 degree turn in one frame");
        car.World.Slope = .1f;
        car.lastCleanPoint = new Vector3(12.2f,0,10);
        car.lastCleanRight = -Vector3.UnitZ;
        car.hasCleanPoint = true;
        guide.LateUpdate();
        Assert(left.Points[0].X==12.2f && left.Points[10].Y>left.Points[0].Y,
            "Follow recent stroke on sloped terrain");
        car.lastCleanPoint = new Vector3(500,0,500);
        guide.LateUpdate();
        Assert(left.Points[0].X==12, "Discard stale strokes");
        Keyboard.current.f8Key.wasPressedThisFrame = true;
        guide.LateUpdate();
        Assert(!left.enabled && !right.enabled, "Toggle off");
        guide.LateUpdate();
        Keyboard.current.f8Key.wasPressedThisFrame = false;
        Assert(left.enabled && right.enabled, "Toggle on");
        car.CleaningWidth = float.NaN;
        guide.LateUpdate();
        Assert(!left.enabled, "Skip invalid width");
        car.CleaningWidth = 2;
        guide.LateUpdate();
        Object.Player.mountedVehicle = null;
        guide.LateUpdate();
        Assert(!left.enabled && !right.enabled && LineRenderer.All.Count == 2,
            "Reuse rails and hide on exit");
    }
}

namespace BepInEx.Configuration { public class ConfigEntry<T> { public T Value; } }
namespace BepInEx.Logging
{
    public class ManualLogSource
    {
        public void LogInfo(string text) {}
        public void LogError(string text) => throw new Exception(text);
    }
}
namespace BepInEx
{
    public class BepInPlugin : Attribute { public BepInPlugin(string id,string title,string version) {} }
    public class Options
    {
        public Configuration.ConfigEntry<T> Bind<T>(string section,string key,T value,string doc) => new(){Value=value};
    }
}
namespace BepInEx.Unity.IL2CPP
{
    public abstract class BasePlugin
    {
        public Options Config = new();
        public Logging.ManualLogSource Log = new();
        public abstract void Load();
        public void AddComponent<T>() {}
    }
}
namespace Il2CppInterop.Runtime { class Il2CppType { public static Type Of<T>() => typeof(T); } }
namespace UnityEngine.InputSystem
{
    public class Keyboard
    {
        public static Keyboard current = new();
        public class Key { public bool wasPressedThisFrame; }
        public Key f8Key = new();
    }
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off } }
namespace UnityEngine
{
    public readonly struct Vector3
    {
        readonly Vec v;
        public Vector3(float x,float y,float z) => v = new Vec(x,y,z);
        Vector3(Vec value) => v=value;
        public float X=>v.X;
        public float Y=>v.Y;
        public float Z=>v.Z;
        public float sqrMagnitude=>v.LengthSquared();
        public Vector3 normalized=>new(Vec.Normalize(v));
        public static Vector3 UnitX=>new(Vec.UnitX);
        public static Vector3 UnitY=>new(Vec.UnitY);
        public static Vector3 UnitZ=>new(Vec.UnitZ);
        public static float Dot(Vector3 a,Vector3 b)=>Vec.Dot(a.v,b.v);
        public static Vector3 operator -(Vector3 a)=>new(-a.v);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.v+b.v);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.v-b.v);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.v*b);
    }
    public enum FindObjectsInactive { Exclude }
    public static class Time { public static float unscaledTime; }
    public class Object
    {
        public static MoonWalker Player = new();
        public static Object FindFirstObjectByType(Type type, FindObjectsInactive mode) => Player;
        public T TryCast<T>() where T:class => this as T;
        public T Cast<T>() where T:class => (T)(object)this;
        public static implicit operator bool(Object value) => value != null;
        public static void Destroy(Object obj) {}
        public int GetInstanceID() => 1;
    }
    public class Transform : Object
    {
        public Vector3 right=Vector3.UnitX, forward=Vector3.UnitZ, up=Vector3.UnitY, position;
        public void SetParent(Transform parent,bool keep) {}
    }
    public class MonoBehaviour : Object
    {
        public Transform transform = new();
        public MonoBehaviour(IntPtr ptr) {}
    }
    public class GameObject : Object
    {
        public Transform transform = new();
        public GameObject(string name) {}
        public Object AddComponent(Type t) => new LineRenderer();
    }
    public class Shader : Object { public bool isSupported=true; public static Shader Find(string name)=>new(); }
    public struct Color { public Color(float r,float g,float b) {} }
    public class Material : Object
    {
        public Material(Shader s) {}
        public Color color;
        public bool HasProperty(string property)=>true;
        public void SetColor(string property,Color c) {}
    }
    public class LineRenderer : Object
    {
        public static List<LineRenderer> All = new();
        public Vector3[] Points = new Vector3[11];
        public LineRenderer() => All.Add(this);
        public GameObject gameObject;
        public bool enabled, useWorldSpace, receiveShadows;
        public Rendering.ShadowCastingMode shadowCastingMode;
        public Material sharedMaterial;
        public int positionCount;
        public float widthMultiplier;
        public void SetPosition(int index,Vector3 value) => Points[index]=value;
    }
}
namespace MoonCleaners
{
    public class MoonWalker : Object { public MoonPrototypeVehicle mountedVehicle; }
    public class MoonWorld : Object
    {
        public float Slope;
        public Vector3 TrackSurface(Vector3 point)=>new(point.X, point.X*Slope, point.Z);
    }
    public class MoonPrototypeCatalog { public enum Work { Clean } public class Item { public Work work; } }
    public class View : Object { public float cleaningOffset=2; }
    public class MoonPrototypeVehicle : Object
    {
        public Transform SweepingFrame=new(), transform=new();
        public MoonWorld World=new();
        public View AuthoredView=new();
        public MoonPrototypeCatalog.Item Spec=new();
        public bool IsDriven, Cleaning, Flipped, hasCleanPoint;
        public int Suction;
        public float CleaningWidth;
        public Vector3 lastCleanPoint, lastCleanRight;
    }
}
