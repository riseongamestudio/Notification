using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrap;
using UnityEngine;
namespace RiseOn.Notification {
    public static class NotificationSdk {
        public static Notification Boot { get; } = new();
        private static NotificationSession session;
        private static Action<NotificationOpenContext> waiting;
        private static int thread;
        private static NotificationHost host;
        private static void CheckThread() { if (thread is 0) thread = Thread.CurrentThread.ManagedThreadId; if (thread != Thread.CurrentThread.ManagedThreadId) throw new InvalidOperationException("Notification API must run on the Unity thread."); }
        public static NotificationSnapshot Snapshot { get { CheckThread(); return session?.Snapshot; } }
        public static event Action<NotificationOpenContext> Opened {
            add { CheckThread(); waiting += value; session?.Subscribe(value); }
            remove { CheckThread(); waiting -= value; session?.Unsubscribe(value); }
        }
        private static NotificationSession Current { get { CheckThread(); return session is { Ready: true } ? session : throw new InvalidOperationException("Await NotificationSdk.Boot.WhenReady() and check its outcome first."); } }
        public static event Action<NotificationPermissionResult> PermissionObserved;
        internal static void NotifyPermissionObserved(NotificationPermissionResult result) {
            if (PermissionObserved == null) return;
            foreach (Action<NotificationPermissionResult> handler in PermissionObserved.GetInvocationList()) {
                try { handler(result); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
        }
        public static Task<NotificationPermissionResult> RequestPermission() { return Current.RequestPermission(); }
        public static NotificationPermissionResult RefreshPermission() { return Current.RefreshPermission(); }
        public static NotificationResult OpenSettings() { return Current.OpenSettings(); }
        public static bool GetEnabled(NotificationType type) { return Current.GetEnabled(type); }
        public static NotificationResult SetEnabled(NotificationType type, bool enabled) { return session is { Ready: true } ? Current.SetEnabled(type, enabled) : NotReady("Set enabled"); }
        public static NotificationResult SetReminder(NotificationType type, NotificationWhen when, NotificationContent contentOverride = null, DateTimeOffset? expiresAt = null) { return session is { Ready: true } ? Current.SetReminder(type, when, contentOverride, expiresAt) : NotReady("Set reminder"); }
        public static NotificationResult RemoveReminder(NotificationType type) { return session is { Ready: true } ? Current.RemoveReminder(type) : NotReady("Remove reminder"); }
        public static NotificationResult ClearDelivered(NotificationType type) { return session is { Ready: true } ? Current.ClearDelivered(type) : NotReady("Clear delivered"); }
        public static NotificationResult ClearAllDelivered() { return session is { Ready: true } ? Current.ClearDelivered(null) : NotReady("Clear all owned delivered"); }
        private static NotificationResult NotReady(string operation) { CheckThread(); return new(NotificationSettings.Current == null ? NotificationOutcome.NotConfigured : NotificationOutcome.NotReady, operation); }
        internal static async Task Initialize(CancellationToken token) {
            CheckThread(); token.ThrowIfCancellationRequested();
            if (session != null) throw new InvalidOperationException("Notification has already initialized this session.");
            var settings = NotificationSettings.Current;
            host = new GameObject("RiseOn Notification").AddComponent<NotificationHost>(); UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
            try {
                var backend = NotificationPlatform.Create(host);
                var path = Path.Combine(Application.persistentDataPath, backend.Source is NotificationSource.Simulation ? "RiseOnNotification.simulation.json" : "RiseOnNotification.json");
                session = new(settings, new NotificationStore(path), backend, () => DateTimeOffset.UtcNow, () => Time.realtimeSinceStartupAsDouble, ReadLocalZone, () => Boot.WhenReady().IsCompletedSuccessfully && Boot.WhenReady().Result.Outcome is BootOutcome.Succeeded);
                if (waiting != null) foreach (Action<NotificationOpenContext> handler in waiting.GetInvocationList()) session.Subscribe(handler);
                await session.Initialize(); token.ThrowIfCancellationRequested(); host.session = session;
            } catch { if (host != null) UnityEngine.Object.Destroy(host.gameObject); session = null; throw; }
        }
        private static TimeZoneInfo ReadLocalZone() {
            // The OS may have changed zones since the previous foreground session.
            TimeZoneInfo.ClearCachedData(); return TimeZoneInfo.Local;
        }
        internal static void SimulateOpen(NotificationType type, string occurrence) {
            if (Current.Snapshot.Source is not NotificationSource.Simulation) throw new InvalidOperationException("SimulateOpen requires Editor simulation.");
            var id = string.IsNullOrEmpty(occurrence) ? Guid.NewGuid().ToString("N") : Guid.ParseExact(occurrence, "N").ToString("N");
            Current.Capture(new NativeOpen { native = "simulation:" + id, payload = NotificationPayload.Encode(new Occurrence { type = type.Id, id = id }) });
        }
        internal static void FinishBoot() { session?.Complete(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset() { if (host != null) UnityEngine.Object.Destroy(host.gameObject); session = null; waiting = null; PermissionObserved = null; NotificationRemoteResponses.Reset(); thread = Thread.CurrentThread.ManagedThreadId; host = null; }
    }
    internal enum NotificationStage { Initialize }
    public sealed class Notification : BootStep {
        private static bool unsupportedReported;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetUnsupported() { unsupportedReported = false; }
        internal Notification() { }
        public override bool CanRetry => true;
        public override Task<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("Notification supports Retry recovery only.");
            return ExecuteAsync(context, token);
        }
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings(); value.Stages.Add(new(nameof(NotificationStage.Initialize), "Preparing reminders")); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Stages<NotificationStage>(); }
        public override async Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context.Begin(NotificationStage.Initialize);
            if (!NotificationPlatform.Supports(Application.platform)) {
                const string reason = "Notification is unsupported on this platform; use Android, iOS, or Editor simulation.";
                if (!unsupportedReported) { unsupportedReported = true; UnityEngine.Debug.LogError(reason); }
                return BootResult.NotApplicable(reason, postcondition: true);
            }
            if (NotificationSettings.Current == null) {
                const string problem = "Notification is not configured. Open Project Settings > RiseOn > Notification.";
                // In the Editor PlayCheck reports this once. The build validator keeps it out of players, so there it is a real fault.
                if (!Application.isEditor) UnityEngine.Debug.LogError(problem);
                return BootResult.NotApplicable(problem, postcondition: true);
            }
            try { await NotificationSdk.Initialize(token); return BootResult.Succeeded("Notification ledger and backend initialized"); }
            catch (OperationCanceledException) { throw; }
            catch (Exception error) { return BootResult.Failed(new BootFailure("Notification", "Initialize", "Initialize", "Notification failed", error.Message, new[] { BootAction.Retry }, exception: error)); }
        }
    }
}