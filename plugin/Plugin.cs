using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
using MoonCleaners;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DevGoetia.MoonSweepGuide;

[BepInPlugin("dev.goetia.moonsweepguide", "Moon Sweep Guide", "1.1.0")]
public sealed class Plugin : BasePlugin
{
    internal static ManualLogSource Messages;
    internal static ConfigEntry<float> Length, Thickness, Lift;
    internal const float DefaultLength = 3.4f, DefaultThickness = .028f, DefaultLift = .055f;
    internal static ConfigEntry<bool> ShowIdle;

    public override void Load()
    {
        Messages = Log;
        Length = Config.Bind("Guide", "Length", DefaultLength, "Length ahead of the brush in metres.");
        Thickness = Config.Bind("Guide", "Thickness", DefaultThickness, "Rail width in metres.");
        Lift = Config.Bind("Guide", "Lift", DefaultLift, "Height above the ground in metres.");
        ShowIdle = Config.Bind("Guide", "ShowIdle", true, "Keep dim guides visible while the brushes are off.");
        AddComponent<SweepRails>();
        Log.LogInfo("Moon Sweep Guide 1.1.0 | By Dev.Goetia | F8 toggles the guides");
    }
}

public sealed class SweepRails : MonoBehaviour
{
    const int Steps = 10;
    MoonWalker player;
    Material paint;
    LineRenderer left, right;
    bool hidden, visible, failed;
    float searchAfter;
    int lastId;
    float lastWidth;

    public SweepRails(IntPtr pointer) : base(pointer) { }

    public void LateUpdate()
    {
        if (failed) return;
        try
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f8Key.wasPressedThisFrame) hidden = !hidden;
            if (hidden) { Hide(); return; }
            if (!player)
            {
                Hide();
                if (Time.unscaledTime < searchAfter) return;
                searchAfter = Time.unscaledTime + 1f;
                var found = Object.FindFirstObjectByType(Il2CppType.Of<MoonWalker>(), FindObjectsInactive.Exclude);
                player = found ? found.TryCast<MoonWalker>() : null;
                if (!player) return;
            }
            var vehicle = player.mountedVehicle;
            if (!vehicle || !vehicle.IsDriven || !vehicle.World || vehicle.Flipped)
            {
                Hide();
                return;
            }
            bool active = vehicle.Cleaning;
            if (!active && !Plugin.ShowIdle.Value) { Hide(); return; }
            var spec = vehicle.Spec;
            if (!active && (spec == null || spec.work != MoonPrototypeCatalog.Work.Clean)) { Hide(); return; }

            // Read the game's computed width on every frame, including after a suction change.
            float width = vehicle.CleaningWidth;
            if (!float.IsFinite(width) || width <= 0 || width > 100) { Hide(); return; }
            var frame = vehicle.SweepingFrame;
            if (!frame) frame = vehicle.transform;
            var forward = frame.forward;
            var across = frame.right;
            var up = frame.up;
            var view = vehicle.AuthoredView;
            float offset = view ? view.cleaningOffset : 1.7f;
            var head = frame.position + forward * offset;

            // Prefer a fresh stroke sample. Ignore stale points after parking or teleporting.
            if (active && vehicle.hasCleanPoint)
            {
                Vector3 sample = vehicle.lastCleanPoint;
                Vector3 axis = vehicle.lastCleanRight;
                if ((sample - head).sqrMagnitude < 4f && Vector3.Dot(axis.normalized, across) > .97f)
                {
                    head = sample;
                    across = axis.normalized;
                }
            }
            if (!paint || !left || !right) CreateRails();
            if (lastId != vehicle.GetInstanceID() || Math.Abs(lastWidth - width) > .005f)
            {
                lastWidth = width;
                lastId = vehicle.GetInstanceID();
                Plugin.Messages.LogInfo($"Guide width {width:0.###} m | suction {vehicle.Suction}");
            }
            Color tint = active ? new Color(.30f, 1f, .78f) : new Color(.46f,.57f,.63f);
            if (paint.HasProperty("_BaseColor")) paint.SetColor("_BaseColor",tint);
            else paint.color = tint;

            float reach = GuideValue(Plugin.Length.Value, Plugin.DefaultLength, .5f, 12f);
            float lift = GuideValue(Plugin.Lift.Value, Plugin.DefaultLift, .01f, .30f);
            var world = vehicle.World;
            var half = across * (width * .5f);
            for (int i = 0; i <= Steps; i++)
            {
                Vector3 mid = head + forward * (reach * i / Steps);
                Vector3 a = world.TrackSurface(mid - half);
                Vector3 b = world.TrackSurface(mid + half);
                // Hide both edges if terrain data is missing during a scene change.
                if (!((a - (mid - half)).sqrMagnitude < 64f && (b - (mid + half)).sqrMagnitude < 64f))
                {
                    Hide();
                    return;
                }
                left.SetPosition(i, a + up * lift);
                right.SetPosition(i, b + up * lift);
            }
            if (!visible) { left.enabled = right.enabled = true; visible = true; }
        }
        catch (Exception error)
        {
            failed = true;
            Hide();
            Plugin.Messages.LogError("Guide disabled for this session. " + error);
        }
    }

    static float GuideValue(float value, float fallback, float min, float max) =>
        float.IsNaN(value) ? fallback : Math.Clamp(value, min, max);

    void CreateRails()
    {
        Clear();
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
        if (!shader || !shader.isSupported) throw new InvalidOperationException("No supported guide shader.");
        paint = new Material(shader);
        left = MakeLine("Left");
        right = MakeLine("Right");
    }

    LineRenderer MakeLine(string side)
    {
        var obj = new GameObject("Moon Sweep Guide / " + side + " / By Dev.Goetia");
        obj.transform.SetParent(transform, false);
        var rail = obj.AddComponent(Il2CppType.Of<LineRenderer>()).Cast<LineRenderer>();
        rail.enabled = false;
        rail.sharedMaterial = paint;
        rail.useWorldSpace = true;
        rail.positionCount = Steps + 1;
        float thickness = GuideValue(Plugin.Thickness.Value, Plugin.DefaultThickness, .01f, .15f);
        rail.widthMultiplier = thickness;
        rail.shadowCastingMode = ShadowCastingMode.Off;
        rail.receiveShadows = false;
        return rail;
    }

    void Hide()
    {
        if (!visible) return;
        if (left) left.enabled = false;
        if (right) right.enabled = false;
        visible = false;
    }

    void Clear()
    {
        Hide();
        if (left) Object.Destroy(left.gameObject);
        if (right) Object.Destroy(right.gameObject);
        if (paint) Object.Destroy(paint);
    }

    public void OnDisable() => Hide();
    public void OnDestroy() => Clear();
}
