using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using RiseOn.Notification.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Notification.Cloud.Editor {
    /// <summary>Typed, offline Cloud authoring operations. No credentials, network or device calls are made.</summary>
    internal sealed class PushSetupAction : ICoreAction {
        internal const string SettingsCreate = "notification.cloud.settings.create";
        internal const string SettingsValidate = "notification.cloud.settings.validate";
        internal const string SettingsPreview = "notification.cloud.settings.preview";
        internal const string SettingsApply = "notification.cloud.settings.apply";
        internal const string PushPreview = "notification.cloud.push.preview";
        internal const string PushApply = "notification.cloud.push.apply";
        // Compatibility names for callers inside this package; the wire IDs use the inventory names above.
        internal const string Create = SettingsCreate;
        internal const string Validate = SettingsValidate;
        internal const string SetupPreview = PushPreview;
        internal const string SetupApply = PushApply;

        readonly IPushSetupBackend backend;
        public ActionDescriptor Descriptor { get; }

        internal PushSetupAction(string id) : this(id, new PushSetupBackend()) { }
        internal PushSetupAction(string id, IPushSetupBackend backend) {
            if (id is not (SettingsCreate or SettingsValidate or SettingsPreview or SettingsApply or PushPreview or PushApply))
                throw new ArgumentException("Unknown Notification Cloud setup action.", nameof(id));
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id is SettingsValidate or SettingsPreview or PushPreview ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id is SettingsCreate or SettingsApply or PushApply,
                description = id switch {
                    SettingsCreate => "Create Notification Cloud settings without replacing an existing asset",
                    SettingsValidate => "Validate Notification Cloud settings offline without credentials or networking",
                    SettingsPreview => "Preview generated Notification Cloud type keys without writing",
                    SettingsApply => "Apply generated Notification Cloud type keys from saved settings",
                    PushPreview => "Preview the platform Notification Cloud setup without writing",
                    _ => "Apply the reviewed platform Notification Cloud setup"
                },
                sideEffects = id switch {
                    SettingsCreate => "Creates the project-owned Cloud settings asset and Unity metadata only",
                    SettingsValidate or SettingsPreview or PushPreview => "None",
                    SettingsApply => "Writes project-owned PushTypes.cs from saved settings; never refactors callers or contacts a service",
                    _ => "Writes the owned Android/iOS notification setup; never contacts Firebase or a device"
                },
                undo = id is SettingsCreate or SettingsApply or PushApply,
                requiresRecompile = id == SettingsApply
            };
            Descriptor.inputSchema = id is SettingsCreate or SettingsValidate or SettingsPreview or SettingsApply ? ActionInput.Schema<EmptyActionInput>() : ActionInput.Schema<PushTargetInput>();
        }

        public ActionPlan Preview(string inputJson) {
            var target = ParseTarget(Descriptor.id, inputJson);
            var revision = backend.Revision;
            var state = backend.State;
            var changes = backend.Preview(Descriptor.id, target);
            if (revision != backend.Revision || state != backend.State)
                throw new InvalidOperationException("Notification Cloud authoring changed during preview. Preview again.");
            return new ActionPlan {
                actionId = Descriptor.id,
                inputJson = inputJson ?? "{}",
                revision = revision,
                preparationJson = Preparation(target, state, changes),
                changes = changes,
                warnings = changes.Any(change => change.operation != "delete" && string.IsNullOrEmpty(change.afterHash))
                    ? new[] { "Unity serializes Cloud settings and iOS notification setup; paths with no predicted after-hash are included for readback." }
                    : Array.Empty<string>()
            };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || string.IsNullOrEmpty(expectedRevision) || plan.actionId != Descriptor.id ||
                plan.revision != expectedRevision || expectedRevision != backend.Revision)
                return Error("stalePlan", "Notification Cloud project revision changed. Preview again.");

            BuildTarget target;
            try { target = ParseTarget(Descriptor.id, plan.inputJson); }
            catch (ArgumentException error) { return Error("invalidInput", error.Message); }
            try {
                if (string.IsNullOrEmpty(plan.preparationJson) || plan.preparationJson != Preparation(target, backend.State, plan.changes))
                    return Error("stalePlan", "Notification Cloud settings changed after preview. Preview again.");
                var changes = backend.Preview(Descriptor.id, target);
                if (expectedRevision != backend.Revision || !string.Equals(plan.preparationJson, Preparation(target, backend.State, changes), StringComparison.Ordinal) || !SameChanges(plan.changes, changes))
                    return Error("stalePlan", "Notification Cloud outputs changed after preview. Preview again.");
                if (Descriptor.id == SettingsValidate)
                    return new ActionResult { status = "validated", changes = changes };
                if (Descriptor.id is SettingsPreview or PushPreview)
                    return new ActionResult { status = "previewed", changes = changes };
                if (changes.Count == 0)
                    return new ActionResult { status = "noOp" };
                if (backend.Playing)
                    return Error("unsupportedMode", "Change Notification Cloud authoring outside Play mode.");
                backend.Apply(Descriptor.id, target);
                return new ActionResult { status = "applied", changed = true, undo = Descriptor.undo, requiresRecompile = Descriptor.requiresRecompile, changes = backend.Readback(changes) };
            } catch (InvalidOperationException error) { return Error("needsInput", error.Message); }
            catch (IOException) { return Error("writeFailed", "Notification Cloud setup files could not be written. Check file access and preview again."); }
            catch (UnauthorizedAccessException) { return Error("writeFailed", "Notification Cloud setup files are not writable. Check file access and preview again."); }
        }

        static BuildTarget ParseTarget(string action, string json) {
            if (action is SettingsCreate or SettingsValidate or SettingsPreview or SettingsApply) {
                ActionInput.Parse<EmptyActionInput>(json);
                return BuildTarget.NoTarget;
            }
            var input = ActionInput.Parse<PushTargetInput>(json);
            if (string.Equals(input.target, "Android", StringComparison.OrdinalIgnoreCase)) return BuildTarget.Android;
            if (string.Equals(input.target, "iOS", StringComparison.OrdinalIgnoreCase)) return BuildTarget.iOS;
            throw new ArgumentException("target must be exactly Android or iOS.");
        }

        static string Preparation(BuildTarget target, string state, IEnumerable<FileChange> changes) => HashText(
            target + "\n" + state + "\n" + string.Join("\n", changes.Select(change => change.path + ":" + change.beforeHash + ":" + change.afterHash + ":" + change.operation)));

        static bool SameChanges(IReadOnlyList<FileChange> first, IReadOnlyList<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second, (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(equal => equal);
        static string HashText(string value) { using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }

    [Serializable]
    internal sealed class PushTargetInput {
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public string target;
    }

    internal interface IPushSetupBackend {
        string Revision { get; }
        string State { get; }
        bool Playing { get; }
        List<FileChange> Preview(string id, BuildTarget target);
        void Apply(string id, BuildTarget target);
        List<FileChange> Readback(List<FileChange> changes);
    }

    internal sealed class PushSetupBackend : IPushSetupBackend {
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        public string State => AuthoringState();

        internal static string AuthoringState() {
            var settings = PushBuildSetup.ReadSettings();
            var files = new[] { PushBuildSetup.AssetPath, PushBuildSetup.AndroidManifest, PushBuildSetup.AndroidColors, NotificationSetup.Path, PushKeys.Path }
                .Select(path => path + ":" + FileHash(path));
            return HashText((settings ? EditorJsonUtility.ToJson(settings) : "missing") + "\n" + string.Join("\n", files));
        }

        public List<FileChange> Preview(string id, BuildTarget target) {
            if (id == PushSetupAction.SettingsCreate) return PreviewCreate();
            var settings = PushBuildSetup.ReadSettings() ?? throw new InvalidOperationException("Create Notification Cloud settings before validating or applying setup.");
            if (id == PushSetupAction.SettingsValidate) { Validate(settings, BuildTarget.NoTarget); return new List<FileChange>(); }
            if (id is PushSetupAction.SettingsPreview or PushSetupAction.SettingsApply) return PreviewKeys(settings);
            if (target is not (BuildTarget.Android or BuildTarget.iOS)) throw new ArgumentException("Select Android or iOS.");
            Validate(settings, target, allowSetupFix: true);
            return target == BuildTarget.Android ? PreviewAndroid(settings) : PreviewIos(settings);
        }

        public void Apply(string id, BuildTarget target) {
            IssueService.RequireMutation();
            if (id == PushSetupAction.SettingsCreate) {
                var settings = PushBuildSetup.CreateSettings();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
                return;
            }
            if (id == PushSetupAction.SettingsApply) {
                var settings = PushBuildSetup.ReadSettings() ?? throw new InvalidOperationException("Create Notification Cloud settings before applying generated keys.");
                settings.Validate();
                RequireOwned(PushKeys.Path, "// Generated by Notification Cloud.");
                PushKeys.Write(PushKeys.Source(settings));
                AssetDatabase.Refresh();
            } else if (id == PushSetupAction.PushApply) PushBuildSetup.Apply(PushBuildSetup.ReadSettings() ?? throw new InvalidOperationException("Create Notification Cloud settings before applying setup."), target);
            else throw new InvalidOperationException("A read-only Notification Cloud action cannot write.");
        }

        public List<FileChange> Readback(List<FileChange> changes) {
            foreach (var change in changes) {
                if (change.operation == "delete") {
                    if (File.Exists(change.path) || Directory.Exists(change.path)) throw new IOException("A Notification Cloud output was not removed.");
                } else if (!File.Exists(change.path) || !string.IsNullOrEmpty(change.afterHash) && FileHash(change.path) != change.afterHash)
                    throw new IOException("A Notification Cloud output was not written as previewed.");
            }
            return changes.Select(change => new FileChange(change.path, change.beforeHash, FileHash(change.path), change.operation)).ToList();
        }

        static List<FileChange> PreviewCreate() {
            if (PushBuildSetup.ReadSettings()) return new List<FileChange>();
            if (File.Exists(PushBuildSetup.AssetPath) || Directory.Exists(PushBuildSetup.AssetPath) ||
                File.Exists(PushBuildSetup.AssetPath + ".meta") || Directory.Exists(PushBuildSetup.AssetPath + ".meta"))
                throw new InvalidOperationException("Notification Cloud settings destination is occupied by an unknown asset. Resolve it in the editor before creating settings.");
            return new List<FileChange> {
                Change(PushBuildSetup.AssetPath, "create"),
                Change(PushBuildSetup.AssetPath + ".meta", "create")
            };
        }

        static List<FileChange> PreviewAndroid(PushSettings settings) {
            var changes = new List<FileChange>();
            RequireOwned(PushBuildSetup.AndroidManifest, "com.riseon.notification.cloud.metadata");
            RequireOwned(PushBuildSetup.AndroidColors, "riseon_notifications_cloud_accent");
            AddExpected(changes, PushBuildSetup.AndroidManifest, PushBuildSetup.Manifest(settings));
            var colorPath = PushBuildSetup.AndroidColors;
            if (settings.enabledForGame && settings.useAccentColor) AddExpected(changes, colorPath, PushBuildSetup.Colors(settings));
            else if (File.Exists(colorPath)) changes.Add(new FileChange(colorPath, FileHash(colorPath), "", "delete"));
            return changes.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
        }

        static List<FileChange> PreviewIos(PushSettings settings) {
            if (!settings.enabledForGame || IosMatches(settings)) return new List<FileChange>();
            return new List<FileChange> { new(NotificationSetup.Path, FileHash(NotificationSetup.Path), "", "update") };
        }

        static List<FileChange> PreviewKeys(PushSettings settings) {
            settings.Validate();
            RequireOwned(PushKeys.Path, "// Generated by Notification Cloud.");
            var source = PushKeys.Source(settings).Replace("\n", "\r\n");
            var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(source)).ToArray();
            var expected = Hash(bytes);
            var before = FileHash(PushKeys.Path);
            return before == expected ? new List<FileChange>() : new List<FileChange> { new(PushKeys.Path, before, expected, File.Exists(PushKeys.Path) ? "update" : "create") };
        }

        static bool IosMatches(PushSettings settings) {
            var data = NotificationSetup.Read();
            try {
                var values = data.m_iOSNotificationSettingsValues;
                return values.Get("UnityNotificationRequestAuthorizationOnAppLaunch") is "False" &&
                    values.Get("UnityNotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch") is "False" &&
                    values.Get("UnityAddRemoteNotificationCapability") is "True" &&
                    (values.Get("UnityRemoteNotificationForegroundPresentationOptions") is "None" or "0") &&
                    values.Get("UnityUseAPSReleaseEnvironment") == settings.iosProductionSigning.ToString();
            } finally { UnityEngine.Object.DestroyImmediate(data); }
        }

        static void Validate(PushSettings settings, BuildTarget target, bool allowSetupFix = false) {
            settings.Validate();
            if (target is BuildTarget.Android or BuildTarget.iOS) {
                var blocking = PushBuildSetup.Collect(settings, target).Where(issue => issue.blocking && (!allowSetupFix || issue.fix != PushFix.Setup)).ToArray();
                if (blocking.Length > 0) throw new InvalidOperationException(string.Join("\n", blocking.Select(issue => issue.ToString())));
            }
        }

        static void RequireOwned(string path, string marker) {
            if (File.Exists(path) && !File.ReadAllText(path).Contains(marker, StringComparison.Ordinal))
                throw new InvalidOperationException("Notification Cloud output is not owned by this package: " + path + ". Resolve it in the editor before applying setup.");
        }

        static void AddExpected(List<FileChange> changes, string path, string expected) {
            var before = FileHash(path);
            var after = Hash(Encoding.UTF8.GetBytes(expected));
            if (before != after) changes.Add(new FileChange(path, before, after, File.Exists(path) ? "update" : "create"));
        }

        static FileChange Change(string path, string operation) => new(path, FileHash(path), "", operation);
        static string FileHash(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : "";
        internal static string Hash(byte[] bytes) { using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        static string HashText(string value) => Hash(Encoding.UTF8.GetBytes(value));
    }
}