using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Notification.Editor {
    internal sealed class NotificationSetupBackend : INotificationSetupBackend {
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        public string State => AuthoringState();

        internal static string AuthoringState() {
            var settings = NotificationProjectSettings.Find();
            var paths = new[] { NotificationCompiler.Input, NotificationCompiler.Catalog, NotificationCompiler.Snapshot, NotificationCompiler.Refactored, NotificationProjectSettings.Path };
            return Hash(Encoding.UTF8.GetBytes((settings ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(settings)) + "\n" + EditorJsonUtility.ToJson(settings) : "absent") + "\n" + EditorApplication.isPlayingOrWillChangePlaymode + "\n" + string.Join("\n", paths.Select(path => path + ":" + FileHash(path) + ":" + FileHash(path + ".meta")))));
        }

        public List<FileChange> Preview(string id) {
            var settings = NotificationProjectSettings.Find();
            if (id == NotificationSetupAction.Create) {
                if (settings) return new List<FileChange>();
                RequireFree(NotificationProjectSettings.Path);
                var create = new List<FileChange> { Change(NotificationProjectSettings.Path, null, "create") };
                AddMetadata(create, new[] { NotificationProjectSettings.Path });
                return Sorted(create);
            }
            if (!settings) throw new InvalidOperationException("Create Notification settings before validating or applying the catalog.");
            Validate(settings);
            if (id == NotificationSetupAction.Validate) return new List<FileChange>();
            if (NotificationCompiler.IsApplied(settings)) return new List<FileChange>();
            var output = NotificationCompiler.OutputPath(settings);
            var changes = new List<FileChange> {
                Change(NotificationCompiler.Catalog, null, File.Exists(NotificationCompiler.Catalog) ? "update" : "create"),
                Change(NotificationCompiler.Input, null, File.Exists(NotificationCompiler.Input) ? "update" : "create"),
                Change(output, null, File.Exists(output) ? "update" : "create"),
                Change(NotificationCompiler.Snapshot, null, File.Exists(NotificationCompiler.Snapshot) ? "update" : "create")
            };
            if (settings.outputAssembly is not "Assembly-CSharp") changes.Add(Change("Assets/RiseOn/Notification/Generated/Notification.asmref", null, "create"));
            AddMetadata(changes, changes.Where(change => change.path.StartsWith("Assets/", StringComparison.Ordinal)).Select(change => change.path).ToArray());
            return Sorted(changes);
        }

        public void Apply(string id) {
            if (id == NotificationSetupAction.Create) { NotificationProjectSettings.Create(); return; }
            var settings = NotificationProjectSettings.Find() ?? throw new InvalidOperationException("Create Notification settings before applying the catalog.");
            Validate(settings);
            if (id != NotificationSetupAction.Validate) NotificationCompiler.Apply(settings);
        }

        public List<FileChange> Readback(List<FileChange> changes) => changes.Select(change => new FileChange(change.path, change.beforeHash, FileHash(change.path), change.operation)).ToList();

        static void Validate(NotificationProjectSettings settings) {
            var issues = NotificationValidator.Issues(settings, false);
            if (issues.Length > 0) throw new InvalidOperationException("Notification authoring is invalid:\n- " + string.Join("\n- ", issues));
            if (NotificationCompiler.HeadlessMutationProblem(settings) is { } problem) throw new InvalidOperationException(problem);
        }
        static void RequireFree(string path) { if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("A Notification settings path is occupied. Resolve it before creating settings."); }
        static List<FileChange> Sorted(List<FileChange> changes) => changes.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
        static FileChange Change(string path, string after, string operation) => new(path, FileHash(path), after, operation);
        static string FileHash(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : "";
        internal static string Hash(byte[] bytes) { using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        static void AddMetadata(List<FileChange> changes, IEnumerable<string> outputs) {
            foreach (var output in outputs) {
                var path = output;
                while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                    if (!Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal) && !File.Exists(path + ".meta") && !changes.Any(change => change.path == path + ".meta")) changes.Add(Change(path + ".meta", null, "create"));
                    path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
                }
            }
        }
    }
}