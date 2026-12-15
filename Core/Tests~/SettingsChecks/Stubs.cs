using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
    
    public class Object { static int next; public int id = ++next, dirty; public string path = ""; public int GetInstanceID() => id; public static void DestroyImmediate(UnityEngine.Object value) { } }
    public class Texture2D : Object { }
    public class GUIContent { }
    public struct Rect { }
    public static class Mathf { public static int Clamp(int value, int min, int max) => Math.Min(max, Math.Max(value, min)); }
}
namespace UnityEditor {
    public enum PlayModeStateChange { EnteredPlayMode }
    public static class EditorApplication {
        public static event Action projectChanged, update;
        public static event Action<PlayModeStateChange> playModeStateChanged;
        public static void Project() => projectChanged?.Invoke(); public static void Update() => update?.Invoke(); public static void Play() => playModeStateChanged?.Invoke(PlayModeStateChange.EnteredPlayMode);
    }
    public static class EditorUserBuildSettings { public static event Action activeBuildTargetChanged; public static void Target() => activeBuildTargetChanged?.Invoke(); }
    public static class AssemblyReloadEvents { public static event Action beforeAssemblyReload; public static void Reload() => beforeAssemblyReload?.Invoke(); }
    public class PropertyModification { public UnityEngine.Object target; }
    public struct UndoPropertyModification { public PropertyModification currentValue, previousValue; }
    public static class Undo {
        public delegate UndoPropertyModification[] Post(UndoPropertyModification[] changes);
        public static event Post postprocessModifications; public static event Action undoRedoPerformed;
        public static void Edit(UnityEngine.Object target) => postprocessModifications?.Invoke(new[] { new UndoPropertyModification { currentValue = new PropertyModification { target = target } } });
        public static void Redo() => undoRedoPerformed?.Invoke();
    }
    public enum ObjectChangeKind { ChangeAssetObjectProperties }
    public struct ChangeAssetObjectPropertiesEventArgs { public int instanceId; }
    public struct ObjectChangeEventStream {
        public int id; public int length => 1;
        public ObjectChangeKind GetEventType(int index) => ObjectChangeKind.ChangeAssetObjectProperties;
        public void GetChangeAssetObjectPropertiesEvent(int index, out ChangeAssetObjectPropertiesEventArgs value) { value = new() { instanceId = id }; }
    }
    public static class ObjectChangeEvents {
        public delegate void Changed(ref ObjectChangeEventStream stream); public static event Changed changesPublished;
        public static void Change(UnityEngine.Object target) { var stream = new ObjectChangeEventStream { id = target.id }; EditorUtility.objects[target.id] = target; changesPublished?.Invoke(ref stream); }
    }
    public static class EditorUtility {
        public static readonly Dictionary<int,UnityEngine.Object> objects = new();
        public static int GetDirtyCount(UnityEngine.Object value) => value.dirty;
        public static UnityEngine.Object InstanceIDToObject(int id) => objects.GetValueOrDefault(id);
    }
    public static class AssetDatabase {
        public static string GetAssetPath(UnityEngine.Object value) => value.path;
        public static string[] GetDependencies(string path, bool recursive) => new[] { path, "Assets/shared-condition.asset" };
    }
    public static class SettingsService { public static int repaints; public static void RepaintAllSettingsWindow() { repaints++; } }
    public static class EditorGUI {
        public static bool changed; public static string next;
        public static void BeginChangeCheck() { } public static bool EndChangeCheck() { bool value = changed; changed = false; return value; }
        public static Rect PrefixLabel(Rect rect, GUIContent label) => rect;
        public static string DelayedTextField(Rect rect, string text) => next ?? text;
    }
    public static class EditorGUILayout { public static Rect GetControlRect() => new(); }
}
namespace Sirenix.OdinInspector.Editor {
    public class Tree { public object[] WeakTargets; public void DelayActionUntilRepaint(Action action) => action(); }
    public class InspectorProperty { public Tree Tree; public InspectorProperty Parent; public string Name; }
    public class Value<T> { public T SmartValue; }
    public abstract class OdinValueDrawer<T> {
        public InspectorProperty Property; public Value<T> ValueEntry = new();
        protected abstract void DrawPropertyLayout(GUIContent label); protected void CallNextDrawer(GUIContent label) { }
        public void Draw() => DrawPropertyLayout(null);
    }
}
namespace RiseOn.Notifications {  internal sealed class NotificationSettings : UnityEngine.Object { public List<UnityEngine.Object> definitions = new(); } internal static class NotificationPlatform { public const string SmallIcon = "small", LargeIcon = "large"; } }
namespace RiseOn.Notifications.Editor {
    internal class NotificationProjectSettings : UnityEngine.Object {
        internal NotificationSettings data = new(); internal static NotificationProjectSettings current; internal static int finds; internal static bool fail;
        internal static NotificationProjectSettings Find() { finds++; if (fail) throw new Exception("duplicate settings"); return current; }
    }
    internal static class NotificationValidator { internal static int calls; internal static string[] Issues(NotificationProjectSettings settings, bool native) { calls++; return settings == null ? new[] { "missing" } : Array.Empty<string>(); } }
    internal static class NotificationCompiler {
        internal const string Input = "input", Catalog = "catalog", Refactored = "refactored"; internal static int applied, renames;
        internal static bool IsApplied(NotificationProjectSettings settings) { applied++; return true; }
        internal static List<(string From, string To)> Renames(NotificationProjectSettings settings) { renames++; return new(); }
    }
    internal class Icon { public string Id; public Texture2D Asset; }
    internal class NativeData : UnityEngine.Object { public List<Icon> DrawableResources = new(); }
    internal static class NotificationSetup {
        internal const string Path = "native"; internal static int reads; internal static Texture2D small = new(), large = new();
        internal static NativeData Read() { reads++; return new() { DrawableResources = new() { new() { Id = "small", Asset = small }, new() { Id = "large", Asset = large } } }; }
    }
}






