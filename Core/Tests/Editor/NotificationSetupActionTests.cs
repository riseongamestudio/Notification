using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Notification.Editor;

namespace RiseOn.Notification.Tests {
    public sealed class NotificationSetupActionTests {
        sealed class Backend : INotificationSetupBackend {
            internal string revision = "project-before", state = "authoring-before";
            internal bool playing;
            internal int writes;
            internal Exception failure;
            internal List<FileChange> changes = new() { new FileChange("Assets/RiseOn/Notification/Generated/Notification.g.cs", "old", "new", "update") };
            public string Revision => revision;
            public string State => state;
            public bool Playing => playing;
            public List<FileChange> Preview(string id) => changes.Select(change => new FileChange(change.path, change.beforeHash, change.afterHash, change.operation)).ToList();
            public void Apply(string id) { writes++; if (failure != null) throw failure; }
            public List<FileChange> Readback(List<FileChange> entries) => entries;
        }

        [TestCase(NotificationSetupAction.Create)] [TestCase(NotificationSetupAction.Validate)] [TestCase(NotificationSetupAction.PreviewCatalog)] [TestCase(NotificationSetupAction.ApplyCatalog)]
        public void DiscoveryRegistersTypedHeadlessActions(string id) {
            Assert.That(ProviderRegistry.TryGetAction(id, out var action), Is.True);
            Assert.That(action, Is.InstanceOf<ITypedCoreAction>());
            Assert.That(action.Descriptor.headless, Is.True);
            Assert.That(action.Descriptor.requiresRequestId, Is.EqualTo(id is NotificationSetupAction.Create or NotificationSetupAction.ApplyCatalog));
        }

        [Test] public void PreviewIsReadOnlyAndApplyDelegatesOnce() {
            var backend = new Backend(); var action = new NotificationSetupAction(NotificationSetupAction.ApplyCatalog, backend); var plan = action.Preview("{}");
            var result = action.Apply(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("applied")); Assert.That(result.changed, Is.True); Assert.That(backend.writes, Is.EqualTo(1));
        }
        [Test] public void ValidateDoesNotWrite() {
            var backend = new Backend(); var action = new NotificationSetupAction(NotificationSetupAction.Validate, backend); var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("previewed")); Assert.That(result.changed, Is.False); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void CurrentOutputsReturnNoOp() {
            var backend = new Backend { changes = new List<FileChange>() }; var action = new NotificationSetupAction(NotificationSetupAction.ApplyCatalog, backend); var plan = action.Preview("{}");
            var result = action.Apply(plan, plan.revision); Assert.That(result.status, Is.EqualTo("noOp")); Assert.That(backend.writes, Is.Zero);
        }
        [TestCase("revision")] [TestCase("state")] [TestCase("output")]
        public void StalePlansCannotWrite(string edit) {
            var backend = new Backend(); var action = new NotificationSetupAction(NotificationSetupAction.ApplyCatalog, backend); var plan = action.Preview("{}");
            if (edit == "revision") backend.revision = "changed"; if (edit == "state") backend.state = "changed"; if (edit == "output") backend.changes[0].beforeHash = "edited";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan")); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void SafetyErrorsAreSanitized() {
            var backend = new Backend { failure = new InvalidOperationException("PRIVATE") }; var action = new NotificationSetupAction(NotificationSetupAction.ApplyCatalog, backend);
            var result = action.Apply(action.Preview("{}"), backend.revision); Assert.That(result.status, Is.EqualTo("needsInput")); StringAssert.DoesNotContain("PRIVATE", result.message);
            backend.failure = new IOException("PRIVATE PATH"); result = action.Apply(action.Preview("{}"), backend.revision); Assert.That(result.status, Is.EqualTo("writeFailed")); StringAssert.DoesNotContain("PRIVATE", result.message);
        }
    }
}