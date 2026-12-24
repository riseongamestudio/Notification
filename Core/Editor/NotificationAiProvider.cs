using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Notification.Editor {
    [InitializeOnLoad]
    internal static class NotificationAiRegistration {
        static NotificationAiRegistration() {
            Revision.RegisterContext("notification.authoring", NotificationSetupBackend.AuthoringState);
            ProviderRegistry.Register<NotificationSimulationInput>(new NotificationSimulationAction());
            ProviderRegistry.Register<EmptyActionInput>(new NotificationSetupAction(NotificationSetupAction.Create));
            ProviderRegistry.Register<EmptyActionInput>(new NotificationSetupAction(NotificationSetupAction.Validate));
            ProviderRegistry.Register<EmptyActionInput>(new NotificationSetupAction(NotificationSetupAction.PreviewCatalog));
            ProviderRegistry.Register<EmptyActionInput>(new NotificationSetupAction(NotificationSetupAction.ApplyCatalog));
        }
    }
}