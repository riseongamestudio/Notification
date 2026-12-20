using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Core.TestSupport;
using RiseOn.Notification.Editor;
using UnityEngine;

namespace RiseOn.Notification.Tests {
    [Category("UnityRequired")]
    public sealed class NotificationSetupBackendTests {
        [Test]
        public void GeneratedRenameAndRemovalFailClosedWithoutRefactor() {
            var settings = ScriptableObject.CreateInstance<NotificationProjectSettings>();
            settings.data = ScriptableObject.CreateInstance<NotificationSettings>();
            using var guard = new FileGuard(NotificationCompiler.Input);
            var definition = ScriptableObject.CreateInstance<NotificationDefinition>();
            try {
                definition.guid = "0123456789abcdef0123456789abcdef";
                definition.key = "ChangedReminder";
                settings.data.definitions.Add(definition);
                File.WriteAllText(NotificationCompiler.Input, NotificationHeadlessInputTests.Declaration("T|0123456789abcdef0123456789abcdef|OldReminder\nT|fedcba9876543210fedcba9876543210|RemovedReminder"));
                var problem = NotificationCompiler.HeadlessMutationProblem(settings);
                StringAssert.Contains("production refactor workflow", problem);
                StringAssert.Contains("renames", problem);
                StringAssert.Contains("removed types", problem);
            } finally { UnityEngine.Object.DestroyImmediate(definition); UnityEngine.Object.DestroyImmediate(settings.data); UnityEngine.Object.DestroyImmediate(settings); }
        }
        [TestCase("assembly")]
        [TestCase("namespace")]
        [TestCase("output")]
        public void HeadlessCannotChangeDeclarationLocation(string edit) {
            var settings = ScriptableObject.CreateInstance<NotificationProjectSettings>();
            settings.data = ScriptableObject.CreateInstance<NotificationSettings>();
            using var guard = new FileGuard(NotificationCompiler.Input);
            try {
                var input = NotificationHeadlessInputTests.Declaration("");
                if (edit == "assembly")
                    input = input.Replace("A|Assembly-CSharp", "A|OtherGame");
                if (edit == "namespace")
                    input = input.Replace("N|Game", "N|OtherGame");
                if (edit == "output")
                    input = input.Replace(NotificationCompiler.GeneratedOutput, "Assets/Unowned.cs");
                File.WriteAllText(NotificationCompiler.Input, input);
                if (edit == "output")
                    Assert.Throws<InvalidOperationException>(() => NotificationCompiler.HeadlessMutationProblem(settings));
                else
                    StringAssert.Contains("production refactor workflow", NotificationCompiler.HeadlessMutationProblem(settings));
            } finally { UnityEngine.Object.DestroyImmediate(settings.data); UnityEngine.Object.DestroyImmediate(settings); }
        }
        [Test]
        public void ExistingSourceWithoutDeclarationOrWithUnownedEditsIsNeverOverwritten() {
            var settings = ScriptableObject.CreateInstance<NotificationProjectSettings>();
            settings.data = ScriptableObject.CreateInstance<NotificationSettings>();
            using var guard = new FileGuard(NotificationCompiler.Input, NotificationCompiler.GeneratedOutput);
            try {
                File.WriteAllText(NotificationCompiler.GeneratedOutput, "// user owned source");
                File.Delete(NotificationCompiler.Input);
                StringAssert.Contains("occupied", NotificationCompiler.HeadlessMutationProblem(settings));
                File.WriteAllText(NotificationCompiler.Input, NotificationHeadlessInputTests.Declaration(""));
                StringAssert.Contains("unowned edits", NotificationCompiler.HeadlessMutationProblem(settings));
                Assert.That(File.ReadAllText(NotificationCompiler.GeneratedOutput), Is.EqualTo("// user owned source"));
            } finally { UnityEngine.Object.DestroyImmediate(settings.data); UnityEngine.Object.DestroyImmediate(settings); }
        }
        [TestCase(NotificationSetupAction.Create)]
        [TestCase(NotificationSetupAction.ApplyCatalog)]
        [TestCase(NotificationSetupAction.Validate)]
        [TestCase(NotificationSetupAction.PreviewCatalog)]
        public void ProductionBackendRequiresCoreMutationScope(string id) => Assert.Throws<InvalidOperationException>(() => new NotificationSetupBackend().Apply(id));
        [Test]
        public void ProductionReadbackRequiresEveryWriteAndDeletionAndVerifiesPredictedBytes() {
            const string path = "Library/NotificationHeadlessReadbackProbe.txt";
            Directory.CreateDirectory("Library");
            var existed = File.Exists(path);
            var before = existed ? File.ReadAllBytes(path) : null;
            try {
                var backend = new NotificationSetupBackend();
                var changes = new List<FileChange> { new(path, "prior", "", "create") };
                File.WriteAllText(path, "written");
                var readback = backend.Readback(changes).Single();
                Assert.That(readback.beforeHash, Is.EqualTo("prior"));
                Assert.That(readback.afterHash, Is.EqualTo(NotificationSetupBackend.FileHash(path)));
                Assert.That(changes[0].afterHash, Is.Empty);
                changes[0].afterHash = new string('0', 64);
                Assert.Throws<IOException>(() => backend.Readback(changes));
                changes[0].afterHash = "";
                changes[0].operation = "delete";
                Assert.Throws<IOException>(() => backend.Readback(changes));
                File.Delete(path);
                Assert.That(backend.Readback(changes).Single().afterHash, Is.Empty);
                changes[0].operation = "create";
                Assert.Throws<IOException>(() => backend.Readback(changes));
            } finally { if (existed) File.WriteAllBytes(path, before); else File.Delete(path); }
        }
        [Test]
        public void ProductionPreviewCannotReplaceAnUnownedAssemblyReference() {
            using var guard = new FileGuard(NotificationCompiler.AssemblyReference);
            File.WriteAllText(NotificationCompiler.AssemblyReference, "{\"reference\":\"UnownedAssembly\"}");
            var backend = new NotificationSetupBackend();
            Assert.Throws<InvalidOperationException>(() => backend.Preview(NotificationSetupAction.ApplyCatalog));
            Assert.That(File.ReadAllText(NotificationCompiler.AssemblyReference), Does.Contain("UnownedAssembly"));
        }
        [Test]
        public void ProductionStateTracksUnsavedDataAndDefinitionEdits() {
            var settings = NotificationProjectSettings.Find();
            Assert.That(settings, Is.Not.Null);
            using var guard = new NotificationEditorTests.AuthoringState();
            var before = NotificationSetupBackend.AuthoringState();
            settings.data.channelName += " headless probe";
            Assert.That(NotificationSetupBackend.AuthoringState(), Is.Not.EqualTo(before));
            if (settings.data.definitions.Count == 0)
                return;
            before = NotificationSetupBackend.AuthoringState();
            settings.data.definitions[0].key += "Probe";
            Assert.That(NotificationSetupBackend.AuthoringState(), Is.Not.EqualTo(before));
        }
        [Test]
        public void ProductionApplySavesDirtyAuthoringAndPreviewsAllChangedOutputs() {
            using var guard = new NotificationEditorTests.AuthoringState();
            var settings = NotificationProjectSettings.Find();
            Assert.That(settings, Is.Not.Null);
            Assert.That(NotificationCompiler.IsApplied(settings), Is.True, "The fixture must start from an applied declaration.");
            settings.data.autoRequestPermissionOnAppOpen = !settings.data.autoRequestPermissionOnAppOpen;
            UnityEditor.EditorUtility.SetDirty(settings.data);
            var before = Directory.GetFiles(NotificationProjectSettings.Folder, "*", SearchOption.AllDirectories)
                .Concat(new[] { NotificationCompiler.Snapshot, NotificationCompiler.Refactored }).Distinct().ToDictionary(path => path.Replace('\\', '/'), path => NotificationSetupBackend.FileHash(path), StringComparer.Ordinal);
            var plan = IssueService.Preview(NotificationSetupAction.ApplyCatalog, "{}");
            Assert.That(plan.changes.Any(change => change.path == UnityEditor.AssetDatabase.GetAssetPath(settings)), Is.True);
            var result = IssueService.ApplyPlan(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("applied"), result.message);
            Assert.That(UnityEditor.EditorUtility.IsDirty(settings.data), Is.False);
            Assert.That(NotificationCompiler.IsApplied(settings), Is.True);
            foreach (var change in result.changes)
                Assert.That(change.afterHash, Is.EqualTo(NotificationSetupBackend.FileHash(change.path)), change.path);
            var after = Directory.GetFiles(NotificationProjectSettings.Folder, "*", SearchOption.AllDirectories)
                .Concat(new[] { NotificationCompiler.Snapshot, NotificationCompiler.Refactored }).Select(path => path.Replace('\\', '/')).Distinct();
            foreach (var path in before.Keys.Concat(after).Distinct())
                if ((!before.TryGetValue(path, out var hash) ? "" : hash) != NotificationSetupBackend.FileHash(path))
                    Assert.That(plan.changes.Any(change => change.path == path), Is.True, path);
        }
    }
}