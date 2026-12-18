using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RiseOn.Notification.Editor {
    // This read model belongs only to the open page. Compiler/build validation stays uncached.
    internal sealed class NotificationSettingsCache : IDisposable {
        internal sealed class Snapshot {
            internal NotificationProjectSettings Settings;
            internal string[] Issues = Array.Empty<string>();
            internal List<(string From, string To)> Renames = new();
            internal bool Applied, HasInput;
            internal string Error;
            internal Texture2D SmallIcon, LargeIcon;
        }
        private readonly Dictionary<string, (Object Target, int Dirty)> watched = new();
        private readonly HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, (long Ticks, long Length)> files = new();
        private Snapshot snapshot;
        private bool disposed;
        internal int Builds { get; private set; }
        internal NotificationSettingsCache() {
            EditorApplication.projectChanged += Invalidate;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += PlayChanged;
            EditorUserBuildSettings.activeBuildTargetChanged += Invalidate;
            Undo.postprocessModifications += Modified;
            Undo.undoRedoPerformed += Invalidate;
            ObjectChangeEvents.changesPublished += ObjectChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
        }
        internal Snapshot Read() {
            if (disposed) throw new ObjectDisposedException(nameof(NotificationSettingsCache));
            if (snapshot != null) return snapshot;
            var result = new Snapshot(); Builds++;
            watched.Clear(); paths.Clear(); files.Clear();
            // Track files even if authoring is absent/malformed; external writes are noticed on update.
            foreach (var path in new[] { NotificationCompiler.Input, NotificationCompiler.Catalog, NotificationCompiler.Refactored,
                NotificationSetup.Path, "Assets/RiseOn/Notifications/Generated/Notifications.g.cs" }) files[path] = Version(path);
            try {
                result.Settings = NotificationProjectSettings.Find();
                Watch(result.Settings); Watch(result.Settings?.data);
                if (result.Settings?.data != null) foreach (var item in result.Settings.data.definitions) Watch(item);
                result.Issues = NotificationValidator.Issues(result.Settings, true);
                result.HasInput = File.Exists(NotificationCompiler.Input);
                if (result.Settings?.data != null) {
                    result.Applied = NotificationCompiler.IsApplied(result.Settings);
                    result.Renames = NotificationCompiler.Renames(result.Settings);
                }
                var native = NotificationSetup.Read();
                try {
                    result.SmallIcon = native.DrawableResources.FirstOrDefault(x => x.Id == NotificationPlatform.SmallIcon)?.Asset;
                    result.LargeIcon = native.DrawableResources.FirstOrDefault(x => x.Id == NotificationPlatform.LargeIcon)?.Asset;
                    Watch(result.SmallIcon); Watch(result.LargeIcon);
                } finally { Object.DestroyImmediate(native); }
            } catch (Exception error) { result.Error = error.Message; result.Applied = false; }
            return snapshot = result;
        }
        internal void Invalidate() { if (disposed) return; snapshot = null; SettingsService.RepaintAllSettingsWindow(); }
        private void PlayChanged(PlayModeStateChange _) { Invalidate(); }
        private UndoPropertyModification[] Modified(UndoPropertyModification[] changes) {
            if (changes.Any(x => Tracked(x.currentValue?.target) || Tracked(x.previousValue?.target))) Invalidate();
            return changes;
        }
        private bool Tracked(Object target) => target != null && (watched.ContainsKey(Key(target)) || paths.Contains(AssetDatabase.GetAssetPath(target)));
        private void ObjectChanged(ref ObjectChangeEventStream stream) {
            for (int i = 0; i < stream.length; i++) {
                if (stream.GetEventType(i) != ObjectChangeKind.ChangeAssetObjectProperties) continue;
                stream.GetChangeAssetObjectPropertiesEvent(i, out var change);
                if (watched.ContainsKey(change.entityId.ToString()) || Tracked(EditorUtility.EntityIdToObject(change.entityId))) { Invalidate(); return; }
            }
        }
        // Cheap dirty counts/file metadata run on Editor update, never from OnGUI. No hash or discovery here.
        internal void Poll() {
            if (disposed || snapshot == null) return;
            foreach (var item in watched.Values) if (item.Target == null || EditorUtility.GetDirtyCount(item.Target) != item.Dirty) { Invalidate(); return; }
            foreach (var file in files) if (Version(file.Key) != file.Value) { Invalidate(); return; }
        }
        private void Watch(Object target) {
            if (target == null) return;
            watched[Key(target)] = (target, EditorUtility.GetDirtyCount(target));
            var path = AssetDatabase.GetAssetPath(target);
            if (string.IsNullOrEmpty(path)) return;
            paths.Add(path);
            foreach (var dependency in AssetDatabase.GetDependencies(path, true)) paths.Add(dependency);
        }
        private static string Key(Object target) => target == null ? string.Empty : target.GetEntityId().ToString();
        private static (long Ticks, long Length) Version(string path) {
            var file = new FileInfo(path); return file.Exists ? (file.LastWriteTimeUtc.Ticks, file.Length) : (0, -1);
        }
        internal IDisposable WatchGuiChanges() => new Changes(this);
        private sealed class Changes : IDisposable {
            private readonly NotificationSettingsCache owner;
            internal Changes(NotificationSettingsCache owner) { this.owner = owner; EditorGUI.BeginChangeCheck(); }
            public void Dispose() { if (EditorGUI.EndChangeCheck()) owner.Invalidate(); }
        }
        public void Dispose() {
            if (disposed) return; disposed = true;
            EditorApplication.projectChanged -= Invalidate;
            EditorApplication.update -= Poll;
            EditorApplication.playModeStateChanged -= PlayChanged;
            EditorUserBuildSettings.activeBuildTargetChanged -= Invalidate;
            Undo.postprocessModifications -= Modified;
            Undo.undoRedoPerformed -= Invalidate;
            ObjectChangeEvents.changesPublished -= ObjectChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
            snapshot = null; watched.Clear(); paths.Clear(); files.Clear();
        }
    }
}
