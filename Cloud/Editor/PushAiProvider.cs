using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Notification.Cloud.Editor {
    [InitializeOnLoad]
    internal static class PushAiProviderRegistration {
        static PushAiProviderRegistration() {
            Revision.RegisterContext("notification.cloud.authoring", PushSetupBackend.AuthoringState);
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<EmptyActionInput>(new PushSetupAction(PushSetupAction.SettingsCreate), actions);
            ProviderRegistry.Register<EmptyActionInput>(new PushSetupAction(PushSetupAction.SettingsValidate), actions);
            ProviderRegistry.Register<EmptyActionInput>(new PushSetupAction(PushSetupAction.SettingsPreview), actions);
            ProviderRegistry.Register<EmptyActionInput>(new PushSetupAction(PushSetupAction.SettingsApply), actions);
            ProviderRegistry.Register<PushTargetInput>(new PushSetupAction(PushSetupAction.PushPreview), actions);
            ProviderRegistry.Register<PushTargetInput>(new PushSetupAction(PushSetupAction.PushApply), actions);
            ProviderRegistry.Register(new PushCloudIssueProvider(), actions.ToArray());
        }
    }

    /// <summary>Read-only projection of Cloud setup checks. It never contacts Firebase or inspects credentials.</summary>
    internal sealed class PushCloudIssueProvider : IIssueProvider {
        public string Id => "notification.cloud";
        public string DisplayName => "RiseOn Notification Cloud";

        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) {
            var targets = context.Target == BuildTarget.NoTarget
                ? new[] { BuildTarget.Android, BuildTarget.iOS }
                : context.Target is BuildTarget.Android or BuildTarget.iOS ? new[] { context.Target } : new BuildTarget[0];
            var settings = PushBuildSetup.ReadSettings();
            if (settings == null) {
                yield return new IssueDescriptor(
                    "notification.cloud/settings/missing", "notification.cloud.settings.missing", IssueSeverity.Error, true, "all",
                    "Create Notification Cloud settings before configuring push delivery.",
                    fixes: new[] { new IssueFix(PushSetupAction.Create, IssueFixKind.Mutation) });
                yield break;
            }
            foreach (var target in targets) {
                foreach (var issue in PushBuildSetup.Collect(settings, target)) {
                    var id = issue.id + "/" + target;
                    var fixes = issue.fix switch {
                        PushFix.Setup => new[] { new IssueFix(PushSetupAction.PushApply, IssueFixKind.Mutation, "{\"target\":\"" + target + "\"}") },
                        PushFix.Policy => new[] { new IssueFix(PushSetupAction.SettingsApply, IssueFixKind.Mutation, "{}") },
                        _ => System.Array.Empty<IssueFix>()
                    };
                    yield return new IssueDescriptor(id, id, issue.blocking ? IssueSeverity.Error : IssueSeverity.Warning,
                        issue.blocking, target.ToString(), issue.message, fixes: fixes);
                }
            }
        }
    }
}