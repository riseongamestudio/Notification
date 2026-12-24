using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
namespace RiseOn.Notification {
    internal sealed class NotificationSimulation : INotificationBackend {
        private readonly NotificationHost host;
        private NotificationSettings settings;
        private Task<NotificationPermissionState> request;
        internal NotificationSimulation(NotificationHost host) { this.host = host; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() { NotificationPlatform.editor = host => new NotificationSimulation(host); }
        internal readonly Dictionary<string, string> pending = new();
        internal readonly HashSet<string> delivered = new();
        internal NativeOpen open;
        // Kept between Play sessions, as a device keeps it.
        private const string PermissionKey = "RiseOn.Notification.EditorPermission";
        internal static NotificationPermission Permission {
            get => (NotificationPermission)PlayerPrefs.GetInt(PermissionKey, (int)NotificationPermission.NotDetermined);
            private set { PlayerPrefs.SetInt(PermissionKey, (int)value); PlayerPrefs.Save(); }
        }
        /// <summary>The settings page stands in for the system's notification settings; the Editor assembly opens it.</summary>
        internal static Action openSettings;
        /// <summary>As the player does in the system's settings: the game goes to the background and comes back.</summary>
        internal static void ChangePermission(NotificationPermission value) {
            var host = Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<NotificationHost>() : null;
            if (host != null) host.session?.Pause(true);
            Permission = value;
            if (host != null) host.session?.Pause(false);
        }
        public NotificationSource Source => NotificationSource.Simulation;
        public void Initialize(NotificationSettings settings) { this.settings = settings; }
        public NotificationPermissionState ReadPermission() { return new(Permission, "Simulation: " + Permission, true); }
        public Task<NotificationPermissionState> Request() {
            if (request is { IsCompleted: false }) return request;
            if (Permission is not NotificationPermission.NotDetermined) return Task.FromResult(ReadPermission());
            return request = RequestDialog(this);

            static async Task<NotificationPermissionState> RequestDialog(NotificationSimulation context) {
                var choice = await NotificationPermissionDialog.Show(context.host, context.settings.editorPermissionSortingOrder);
                if (choice.HasValue) Permission = choice.Value ? NotificationPermission.Allowed : NotificationPermission.Denied;
                return new(Permission, choice.HasValue ? "Simulation: " + Permission : "Simulation dismissed: " + Permission, true);
            }
        }
        public Task<NativeOpen> QueryOpen() { var value = open; open = null; return Task.FromResult(value); }
        public void Submit(Occurrence value, string payload) { pending[value.native] = payload; }
        public void CancelPending(string id) { pending.Remove(id); }
        public void ClearDelivered(string id) { delivered.Remove(id); }
        public int ForeignPending(IReadOnlyCollection<string> own) { var count = 0; foreach (var id in pending.Keys) if (!own.ContainsId(id)) count++; return count; }
        public bool? ObservedPending(string id) { return pending.ContainsKey(id); }
        public void OpenSettings() { if (!Application.isBatchMode) openSettings?.Invoke(); }
    }
}