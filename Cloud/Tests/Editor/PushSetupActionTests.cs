using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Notification.Cloud.Editor;
using UnityEditor;

namespace RiseOn.Notification.Cloud.Tests {
    public sealed class PushSetupActionTests {
        [Test]
        public void ActionsAreTypedHeadlessAndUseStableIds() {
            foreach (var id in new[] { PushSetupAction.SettingsCreate, PushSetupAction.SettingsValidate, PushSetupAction.SettingsPreview, PushSetupAction.SettingsApply, PushSetupAction.PushPreview, PushSetupAction.PushApply }) {
                var descriptor = new PushSetupAction(id).Descriptor;
                Assert.That(descriptor.id, Is.EqualTo(id));
                Assert.That(descriptor.headless, Is.True);
                Assert.That(descriptor.inputSchema, Does.Contain(id is PushSetupAction.PushPreview or PushSetupAction.PushApply ? "target" : "{}"));
            }
        }

        [Test]
        public void TargetInputIsStrictAndPlatformSpecific() {
            var action = new PushSetupAction(PushSetupAction.PushPreview, new Backend());
            Assert.Throws<ArgumentException>(() => action.Preview("{}"));
            Assert.Throws<ArgumentException>(() => action.Preview("{\"target\":\"WebGL\"}"));
            Assert.Throws<ArgumentException>(() => action.Preview("{\"target\":\"Android\",\"extra\":true}"));
            Assert.That(action.Preview("{\"target\":\"Android\"}").changes, Has.Count.EqualTo(1));
        }

        [Test]
        public void ValidateAndPreviewAreReadOnlyAndApplyReadsBack() {
            var backend = new Backend();
            var validate = new PushSetupAction(PushSetupAction.SettingsValidate, backend);
            var result = validate.Apply(validate.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("validated"));
            Assert.That(backend.writes, Is.Zero);

            var keysPreview = new PushSetupAction(PushSetupAction.SettingsPreview, backend);
            result = keysPreview.Apply(keysPreview.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("previewed"));

            var keysApply = new PushSetupAction(PushSetupAction.SettingsApply, backend);
            result = keysApply.Apply(keysApply.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("applied"));
            Assert.That(result.requiresRecompile, Is.True);

            var preview = new PushSetupAction(PushSetupAction.PushPreview, backend);
            result = preview.Apply(preview.Preview("{\"target\":\"Android\"}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("previewed"));
            Assert.That(backend.writes, Is.EqualTo(1), "Only the keys Apply wrote.");

            var apply = new PushSetupAction(PushSetupAction.PushApply, backend);
            result = apply.Apply(apply.Preview("{\"target\":\"Android\"}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("applied"));
            Assert.That(result.changes.Single().afterHash, Is.EqualTo("readback"));
            Assert.That(backend.writes, Is.EqualTo(2));
        }

        [Test]
        public void StalePlanCannotWriteAndEmptyOutputIsNoOp() {
            var backend = new Backend();
            var action = new PushSetupAction(PushSetupAction.PushApply, backend);
            var plan = action.Preview("{\"target\":\"Android\"}");
            backend.state = "changed";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan"));
            Assert.That(backend.writes, Is.Zero);

            backend.state = "state";
            backend.changes.Clear();
            plan = action.Preview("{\"target\":\"Android\"}");
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("noOp"));
            Assert.That(backend.writes, Is.Zero);
        }

        sealed class Backend : IPushSetupBackend {
            internal string revision = "revision", state = "state";
            internal int writes;
            internal List<FileChange> changes = new() { new FileChange("Assets/RiseOn/Notification.Cloud/AndroidManifest.xml", "before", "after", "create") };
            public string Revision => revision;
            public string State => state;
            public bool Playing => false;
            public List<FileChange> Preview(string id, BuildTarget target) => changes.Select(x => new FileChange(x.path, x.beforeHash, x.afterHash, x.operation)).ToList();
            public void Apply(string id, BuildTarget target) => writes++;
            public List<FileChange> Readback(List<FileChange> values) => values.Select(x => new FileChange(x.path, x.beforeHash, "readback", x.operation)).ToList();
        }
    }
}