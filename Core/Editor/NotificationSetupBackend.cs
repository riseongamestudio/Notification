using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace RiseOn.Notification.Editor {
    internal sealed class NotificationSetupBackend : INotificationSetupBackend {
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        public string State => AuthoringState();

        internal static string AuthoringState() {
            var settings = NotificationProjectSettings.Find();
            var objects = settings ? AuthoredObjects(settings).ToArray() : Array.Empty<UnityEngine.Object>();
            var paths = new[] { NotificationCompiler.Input, NotificationCompiler.Catalog, NotificationCompiler.Snapshot, NotificationCompiler.Refactored,
                NotificationProjectSettings.Path, NotificationCompiler.GeneratedOutput, NotificationCompiler.AssemblyReference, AssemblyDefinition(settings) }
                .Concat(objects.Select(AssetDatabase.GetAssetPath)).Concat(AssemblyBoundaries()).Where(path => !string.IsNullOrEmpty(path)).Distinct().OrderBy(path => path, StringComparer.Ordinal);
            return Hash(Encoding.UTF8.GetBytes(EditorApplication.isPlayingOrWillChangePlaymode + "\n"
                + string.Join("\n", objects.Select(value => AssetDatabase.GetAssetPath(value) + ":" + EditorJsonUtility.ToJson(value) + ":" + EditorUtility.IsDirty(value))) + "\n"
                + string.Join("\n", paths.Select(path => path + ":" + FileHash(path) + ":" + FileHash(path + ".meta") + ":" + Directory.Exists(path)))));
        }

        public List<FileChange> Preview(string id) {
            RequireKnownAction(id);
            var settings = NotificationProjectSettings.Find();
            if (id == NotificationSetupAction.Create) {
                if (settings)
                    return new List<FileChange>();
                RequireFree(NotificationProjectSettings.Path);
                var create = new List<FileChange> { Change(NotificationProjectSettings.Path) };
                AddMetadata(create, new[] { NotificationProjectSettings.Path });
                return Sorted(create);
            }
            if (!settings)
                throw new InvalidOperationException("Create Notification settings before validating or applying the catalog.");
            Validate(settings);
            if (id == NotificationSetupAction.Validate)
                return new List<FileChange>();
            var changes = DirtyAuthoringPaths(settings).Select(path => Change(path)).ToList();
            if (!NotificationCompiler.IsApplied(settings)) {
                changes.Add(Change(NotificationCompiler.Catalog));
                AddTextChange(changes, NotificationCompiler.Input, NotificationCompiler.BuildInput(settings), false);
                AddTextChange(changes, NotificationCompiler.OutputPath(settings), NotificationCompiler.BuildCode(settings).Replace("\n", "\r\n"), true);
                changes.Add(Change(NotificationCompiler.Snapshot));
                if (settings.outputAssembly != "Assembly-CSharp")
                    AddTextChange(changes, NotificationCompiler.AssemblyReference, NotificationCompiler.AssemblyReferenceContent(settings), false);
                if (File.Exists(NotificationCompiler.Refactored))
                    changes.Add(new FileChange(NotificationCompiler.Refactored, FileHash(NotificationCompiler.Refactored), "", "delete"));
                // Apply imports both files even when their contents are unchanged.
                AddMetadata(changes, new[] { NotificationCompiler.Input, NotificationCompiler.GeneratedOutput, NotificationCompiler.Catalog });
                if (settings.outputAssembly != "Assembly-CSharp")
                    AddMetadata(changes, new[] { NotificationCompiler.AssemblyReference });
            }
            AddMetadata(changes, changes.Where(change => change.operation != "delete" && !change.path.EndsWith(".meta", StringComparison.Ordinal)).Select(change => change.path).ToArray());
            return Sorted(changes);
        }

        public void Apply(string id) {
            IssueService.RequireMutation();
            if (id is not (NotificationSetupAction.Create or NotificationSetupAction.ApplyCatalog))
                throw new InvalidOperationException("A read-only Notification action cannot write.");
            if (Playing)
                throw new InvalidOperationException("Change Notification authoring outside Play mode.");
            if (id == NotificationSetupAction.Create) {
                if (NotificationProjectSettings.Find())
                    return;
                RequireFree(NotificationProjectSettings.Path);
                var created = NotificationProjectSettings.Create();
                EditorUtility.SetDirty(created.data);
                EditorUtility.SetDirty(created);
                AssetDatabase.SaveAssetIfDirty(created.data);
                AssetDatabase.SaveAssetIfDirty(created);
                return;
            }
            var settings = NotificationProjectSettings.Find() ?? throw new InvalidOperationException("Create Notification settings before applying the catalog.");
            Validate(settings);
            foreach (var value in AuthoredObjects(settings).Where(EditorUtility.IsDirty))
                AssetDatabase.SaveAssetIfDirty(value);
            NotificationCompiler.Apply(settings);
        }

        public List<FileChange> Readback(List<FileChange> changes) {
            foreach (var change in changes) {
                if (change.operation == "delete") {
                    if (File.Exists(change.path) || Directory.Exists(change.path))
                        throw new IOException("A Notification output was not removed.");
                } else if (!File.Exists(change.path) || !string.IsNullOrEmpty(change.afterHash) && FileHash(change.path) != change.afterHash)
                    throw new IOException("A Notification output was not written as previewed.");
            }
            return changes.Select(change => new FileChange(change.path, change.beforeHash, FileHash(change.path), change.operation)).ToList();
        }

        static void Validate(NotificationProjectSettings settings) {
            if (!settings.data || AssetDatabase.GetAssetPath(settings) != AssetDatabase.GetAssetPath(settings.data))
                throw new InvalidOperationException("Notification authoring data must belong to the project settings asset.");
            foreach (var value in AuthoredObjects(settings)) {
                var path = AssetDatabase.GetAssetPath(value);
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains("/../") || !File.Exists(path) || !File.Exists(path + ".meta"))
                    throw new InvalidOperationException("Notification authoring must use persistent project-owned assets.");
            }
            var issues = NotificationValidator.Issues(settings, false);
            if (issues.Length > 0)
                throw new InvalidOperationException("Notification authoring is invalid:\n- " + string.Join("\n- ", issues));
            if (NotificationCompiler.HeadlessMutationProblem(settings) is { } problem)
                throw new InvalidOperationException(problem);
            if (!File.Exists(NotificationCompiler.Input) && File.Exists(NotificationCompiler.Input + ".meta"))
                throw new InvalidOperationException("Notification generated input has orphan metadata. Restore its ownership through the editor.");
            foreach (var path in new[] { NotificationCompiler.Input, NotificationCompiler.GeneratedOutput, NotificationCompiler.Catalog, NotificationCompiler.Snapshot, NotificationCompiler.Refactored, NotificationCompiler.AssemblyReference })
                RequireOutputPath(path);
            foreach (var boundary in AssemblyBoundaries())
                if (boundary != NotificationCompiler.AssemblyReference)
                    throw new InvalidOperationException("Notification generated output has an unowned assembly boundary. Resolve it in the editor before applying headlessly.");
            var reference = NotificationCompiler.AssemblyReference;
            if (settings.outputAssembly == "Assembly-CSharp") {
                if (File.Exists(reference) || File.Exists(reference + ".meta"))
                    throw new InvalidOperationException("Headless Notification cannot remove an assembly reference. Use the editor refactor workflow.");
            } else if (File.Exists(reference) ? File.ReadAllText(reference) != NotificationCompiler.AssemblyReferenceContent(settings) : File.Exists(reference + ".meta"))
                throw new InvalidOperationException("Notification assembly reference is not owned by the applied declaration. Resolve it in the editor.");
        }
        static IEnumerable<UnityEngine.Object> AuthoredObjects(NotificationProjectSettings settings) => new UnityEngine.Object[] { settings, settings.data }
            .Concat(settings.data ? settings.data.definitions.Cast<UnityEngine.Object>() : Enumerable.Empty<UnityEngine.Object>()).Where(value => value).Distinct();
        static IEnumerable<string> DirtyAuthoringPaths(NotificationProjectSettings settings) => AuthoredObjects(settings).Where(EditorUtility.IsDirty).Select(AssetDatabase.GetAssetPath).Distinct(StringComparer.Ordinal);
        static string AssemblyDefinition(NotificationProjectSettings settings) => settings && !string.IsNullOrEmpty(settings.outputAssembly) && settings.outputAssembly != "Assembly-CSharp"
            ? CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(settings.outputAssembly)?.Replace('\\', '/') : "";
        static IEnumerable<string> AssemblyBoundaries() {
            var folder = Path.GetDirectoryName(NotificationCompiler.GeneratedOutput)?.Replace('\\', '/');
            while (!string.IsNullOrEmpty(folder) && (folder == "Assets" || folder.StartsWith("Assets/", StringComparison.Ordinal))) {
                if (Directory.Exists(folder))
                    foreach (var path in Directory.EnumerateFiles(folder).Where(path => Path.GetExtension(path) is ".asmdef" or ".asmref"))
                        yield return path.Replace('\\', '/');
                folder = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            }
        }
        static void RequireKnownAction(string id) {
            if (id is not (NotificationSetupAction.Create or NotificationSetupAction.Validate or NotificationSetupAction.PreviewCatalog or NotificationSetupAction.ApplyCatalog))
                throw new InvalidOperationException("Unknown Notification action.");
        }
        static void RequireOutputPath(string path) {
            if (Directory.Exists(path) || Directory.Exists(path + ".meta"))
                throw new InvalidOperationException("A Notification output path is occupied by a directory.");
            var parent = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(parent)) {
                if (File.Exists(parent) || Directory.Exists(parent + ".meta"))
                    throw new InvalidOperationException("A Notification parent directory or its metadata is occupied.");
                parent = Path.GetDirectoryName(parent);
            }
        }
        static void RequireFree(string path) {
            RequireOutputPath(path);
            if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("A Notification settings path is occupied. Resolve it before creating settings.");
            var parent = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(parent)) {
                if (File.Exists(parent) || Directory.Exists(parent + ".meta"))
                    throw new InvalidOperationException("A Notification parent directory or its metadata is occupied.");
                parent = Path.GetDirectoryName(parent);
            }
        }
        static List<FileChange> Sorted(List<FileChange> changes) => changes.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
        static FileChange Change(string path) => new(path, FileHash(path), "", File.Exists(path) ? "update" : "create");
        static void AddTextChange(List<FileChange> changes, string path, string text, bool bom) {
            if (File.Exists(path) && File.ReadAllText(path) == text)
                return;
            var bytes = new UTF8Encoding(bom).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();
            changes.Add(new FileChange(path, FileHash(path), Hash(bytes), File.Exists(path) ? "update" : "create"));
        }
        internal static string FileHash(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : "";
        internal static string Hash(byte[] bytes) {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        static void AddMetadata(List<FileChange> changes, IEnumerable<string> outputs) {
            foreach (var output in outputs) {
                var path = output;
                while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                    if (!Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal) && !File.Exists(path + ".meta") && !changes.Any(change => change.path == path + ".meta"))
                        changes.Add(Change(path + ".meta"));
                    path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
                }
            }
        }
    }
}