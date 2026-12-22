using System;
using System.Collections.Generic;
using RiseOn.Core;
namespace RiseOn.Notification {
    /// <summary>Stored, Removed, Unchanged, Requested and Simulated are successes; the rest are failures.</summary>
    public enum NotificationCode { Stored, Removed, Unchanged, Requested, Simulated, DisabledByPlayer, PermissionNotAllowed, ChannelBlocked, PastDue, CapacityExceeded, InvalidPlan, InvalidContent, NotReady, Failed, NotConfigured }
    public enum NotificationPermission { Unknown, NotDetermined, Pending, Allowed, Denied, BlockedForApp, Provisional, Ephemeral }
    public enum NotificationSource { Device, Simulation }
    public enum NotificationCondition { Unconditional, ConditionTrue, ConditionFalse, ConditionFailed }
    /// <summary>One line of the pack's recent activity, kept on the snapshot.</summary>
    public sealed class NotificationRecord {
        internal NotificationRecord(Result<NotificationCode> result, string operation, string source = null) { Result = result; Operation = operation; Source = source; }
        public Result<NotificationCode> Result { get; }
        public string Operation { get; }
        public string Source { get; }
        public override string ToString() { return Operation + ": " + Result + (Source == null ? "" : " [" + Source + "]") + (Result.Error?.Exception == null ? "" : " " + Result.Error.Exception); }
    }
    internal static class NotificationResults {
        internal static Result<NotificationCode> Of(NotificationCode code, string operation, Exception error = null) {
            if (code is NotificationCode.Stored or NotificationCode.Removed or NotificationCode.Unchanged or NotificationCode.Requested or NotificationCode.Simulated) return Result<NotificationCode>.Success(code);
            return Result<NotificationCode>.Failure(code, new ResultError(operation, Message(code), exception: error));

            static string Message(NotificationCode code) {
                return code switch {
                    NotificationCode.DisabledByPlayer => "The player turned this notification type off. Call SetEnabled(type, true) when the player asks for it.",
                    NotificationCode.PermissionNotAllowed => "Notifications are not allowed. Call RequestPermissionAsync, or OpenSettings if the player denied it.",
                    NotificationCode.ChannelBlocked => "The notification channel is blocked. Call OpenSettings so the player can turn it on.",
                    NotificationCode.PastDue => "The time or the expiry has already passed. Use a future time.",
                    NotificationCode.CapacityExceeded => "The plan exceeds the 64 pending notifications a device keeps. Use fewer rules or reminders.",
                    NotificationCode.InvalidPlan => "The time plan is invalid. Check the time, the expiry and the rules in Project Settings > RiseOn > Notification.",
                    NotificationCode.InvalidContent => "The notification content is invalid. Give a title and a body in the override or in the type's content source.",
                    NotificationCode.NotReady => "Await NotificationSdk.Boot.WhenReady() and check its outcome first.",
                    NotificationCode.NotConfigured => "Open Project Settings > RiseOn > Notification and create its settings.",
                    _ => "The operation failed. See the exception and the log."
                };
            }
        }
    }
    public sealed class NotificationPermissionState {
        internal NotificationPermissionState(NotificationPermission status, string native, bool? channel = null, bool? alert = null, bool? sound = null, bool? badge = null, bool? center = null, Exception error = null) { Status = status; NativeStatus = native; ChannelAllowed = channel; Alert = alert; Sound = sound; Badge = badge; NotificationCenter = center; Error = error; ObservedAt = DateTimeOffset.UtcNow; }
        public NotificationPermission Status { get; }
        public string NativeStatus { get; }
        public bool? ChannelAllowed { get; }
        public bool? Alert { get; }
        public bool? Sound { get; }
        public bool? Badge { get; }
        public bool? NotificationCenter { get; }
        public DateTimeOffset ObservedAt { get; }
        public Exception Error { get; }
    }
    public enum NotificationOpenStatus { Valid, UnknownDefinition }
    public sealed class NotificationOpenContext {
        internal NotificationOpenContext(string type, string occurrence, string native, NotificationSource source, long observed, NotificationOpenStatus status = NotificationOpenStatus.Valid) { Status = status; Type = new(type); Occurrence = occurrence; NativeIdentifier = native; Source = source; ObservedAt = DateTimeOffset.FromUnixTimeMilliseconds(observed); }
        public NotificationType Type { get; }
        public string Occurrence { get; }
        public string NativeIdentifier { get; }
        public NotificationOpenStatus Status { get; }
        public NotificationSource Source { get; }
        public DateTimeOffset ObservedAt { get; }
    }
    public sealed class NotificationRuleObservation {
        internal NotificationRuleObservation(string rule, NotificationCondition result, Exception error = null) { Rule = rule; Result = result; Error = error; }
        public string Rule { get; }
        public NotificationCondition Result { get; }
        public Exception Error { get; }
    }
    public sealed class NotificationReminderSnapshot {
        internal NotificationReminderSnapshot(Desired entry) { Type = new(entry.type); At = DateTimeOffset.FromUnixTimeMilliseconds(entry.at); ExpiresAt = entry.expiry is 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(entry.expiry); Original = entry.original; Content = entry.hasOverride ? entry.content : null; }
        public NotificationType Type { get; }
        public DateTimeOffset At { get; }
        public DateTimeOffset? ExpiresAt { get; }
        public string Original { get; }
        public NotificationContent Content { get; }
    }
    public sealed class NotificationOccurrenceSnapshot {
        internal NotificationOccurrenceSnapshot(Occurrence entry) { Type = new(entry.type); Occurrence = entry.id; NativeIdentifier = entry.native; At = DateTimeOffset.FromUnixTimeMilliseconds(entry.at); Source = entry.source; Pending = entry.pending; Requested = entry.requested; Content = entry.pending ? entry.content : null; }
        public NotificationType Type { get; }
        public string Occurrence { get; }
        public string NativeIdentifier { get; }
        public DateTimeOffset At { get; }
        public string Source { get; }
        public bool Pending { get; }
        public bool Requested { get; }
        public NotificationContent Content { get; }
    }
    public sealed class NotificationSnapshot {
        internal NotificationSnapshot(bool ready, NotificationSource source, NotificationPermissionState permission, IReadOnlyList<NotificationReminderSnapshot> reminders, IReadOnlyList<NotificationOccurrenceSnapshot> owned, IReadOnlyList<NotificationOpenContext> pending, IReadOnlyList<NotificationRuleObservation> conditions, IReadOnlyList<NotificationRecord> results, int listeners, IReadOnlyDictionary<NotificationType, bool> preferences, IReadOnlyList<NotificationTargetObservation> targetConditions = null) { TargetConditions = targetConditions ?? Array.Empty<NotificationTargetObservation>(); Ready = ready; Source = source; Permission = permission; Reminders = reminders; Owned = owned; PendingOpens = pending; Conditions = conditions; Results = results; Listeners = listeners; Preferences = preferences; }
        public bool Ready { get; }
        public NotificationSource Source { get; }
        public NotificationPermissionState Permission { get; }
        public IReadOnlyList<NotificationReminderSnapshot> Reminders { get; }
        public IReadOnlyList<NotificationOccurrenceSnapshot> Owned { get; }
        public IReadOnlyList<NotificationOpenContext> PendingOpens { get; }
        public IReadOnlyList<NotificationRuleObservation> Conditions { get; }
        public IReadOnlyList<NotificationTargetObservation> TargetConditions { get; }
        public IReadOnlyList<NotificationRecord> Results { get; }
        public IReadOnlyDictionary<NotificationType, bool> Preferences { get; }
        public int Listeners { get; }
    }
}