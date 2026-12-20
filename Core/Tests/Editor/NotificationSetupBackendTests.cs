using System.IO;
using NUnit.Framework;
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
            try {
                var definition = ScriptableObject.CreateInstance<NotificationDefinition>();
                definition.guid = "0123456789abcdef0123456789abcdef"; definition.key = "ChangedReminder";
                settings.data.definitions.Add(definition);
                File.WriteAllText(NotificationCompiler.Input, "V|1\nT|0123456789abcdef0123456789abcdef|OldReminder\nT|fedcba9876543210fedcba9876543210|RemovedReminder\n");
                var problem = NotificationCompiler.HeadlessMutationProblem(settings);
                StringAssert.Contains("production refactor workflow", problem);
                StringAssert.Contains("renames", problem); StringAssert.Contains("removed types", problem);
                Object.DestroyImmediate(definition);
            } finally { Object.DestroyImmediate(settings.data); Object.DestroyImmediate(settings); }
        }
    }
}