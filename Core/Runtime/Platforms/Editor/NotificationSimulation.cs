using System;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
namespace RiseOn.Notification {
    internal sealed class NotificationSimulation : INotificationBackend {
        private Task<NotificationPermissionState> request;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() { NotificationPlatform.editor = _ => new NotificationSimulation(); }
        internal readonly Dictionary<string, string> pending = new();
        internal readonly HashSet<string> delivered = new();
        internal NativeOpen open;
        // Kept between Play sessions, as a device keeps it.
        private const string PermissionKey = "RiseOn.Notification.EditorPermission";
        internal static NotificationPermission Permission {
            get => (NotificationPermission)EditorDevice.GetInt(PermissionKey, (int)NotificationPermission.NotDetermined);
            private set => EditorDevice.SetInt(PermissionKey, (int)value);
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
        public void Initialize(NotificationSettings settings) { }
        public NotificationPermissionState ReadPermission() { return new(Permission, "Simulation: " + Permission, true); }
        public Task<NotificationPermissionState> Request() {
            if (request is { IsCompleted: false }) return request;
            if (Permission is not NotificationPermission.NotDetermined) return Task.FromResult(ReadPermission());
            return request = Ask();

            static async Task<NotificationPermissionState> Ask() {
                // Batch mode has nobody to answer.
                var choice = Application.isBatchMode ? null : await PermissionStandIn.AskAsync(new PermissionQuestion {
                    IOSTitle     = $"“{Application.productName}” Would Like to Send You Notifications",
                    IOSMessage   = "Notifications may include alerts, sounds, and icon badges. These can be configured in Settings.",
                    AndroidTitle = $"Allow <b>{Application.productName}</b> to send you notifications?",
                    AndroidIcon  = StandInIcon.Mark.Bell
                });
                if (choice.HasValue) Permission = choice.Value ? NotificationPermission.Allowed : NotificationPermission.Denied;
                return new(Permission, (choice.HasValue ? "Simulation: " : "Simulation dismissed: ") + Permission, true);
            }
        }
        public Task<NativeOpen> QueryOpen() { var value = open; open = null; return Task.FromResult(value); }
        public void Submit(Occurrence value, string payload) { pending[value.native] = payload; }
        public void CancelPending(string id) { pending.Remove(id); }
        public void ClearDelivered(string id) { delivered.Remove(id); }
        public int ForeignPending(IReadOnlyCollection<string> own) { var count = 0; foreach (var id in pending.Keys) if (!own.ContainsId(id)) count++; return count; }
        public bool? ObservedPending(string id) { return pending.ContainsKey(id); }
        public void OpenSettings() {
            if (Application.isBatchMode) return;
            if (UnityEditor.EditorUserBuildSettings.activeBuildTarget is UnityEditor.BuildTarget.Android) new NotificationSettingsStandIn().ShowAsync().Forget();
            else openSettings?.Invoke();
        }
    }
}