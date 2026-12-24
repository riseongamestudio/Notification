using System;
using Newtonsoft.Json;
using RiseOn.Core.Editor;

namespace RiseOn.Notification.Editor {
    [Serializable]
    internal sealed class NotificationSimulationInput { [JsonProperty(Required = Required.Always)] public NotificationPermission permission; }

    /// <summary>The settings page's Editor permission, for the CLI. In Play mode the running game sees the change.</summary>
    internal sealed class NotificationSimulationAction : ICoreAction {
        internal const string Id = "notification.simulation.set";
        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, headless = true, kind = ActionKind.Mutation,
            description = "Change the notification permission in the Editor, as the player does in the system's settings",
            sideEffects = "Changes only this user's Editor simulation"
        };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new ActionPlan { actionId = Id, inputJson = inputJson, revision = Revision.Current() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var picked = Parse(plan.inputJson);
            if (NotificationSimulation.Permission == picked) return new ActionResult { status = "noOp" };
            NotificationSimulation.ChangePermission(picked);
            return new ActionResult { status = "applied", changed = true };
        }
        private static NotificationPermission Parse(string json) {
            var picked = ActionInput.Parse<NotificationSimulationInput>(json).permission;
            return picked is NotificationPermission.NotDetermined or NotificationPermission.Allowed or NotificationPermission.Denied ? picked : throw new ArgumentException("permission is NotDetermined, Allowed or Denied.");
        }
    }
}