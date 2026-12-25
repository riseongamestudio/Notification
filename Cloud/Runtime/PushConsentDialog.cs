using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Notification.Cloud {
    public static partial class NotificationCloudSdk {
        private static readonly Dictionary<string, PushConsentDialog> consentDialogs = new();
        private static readonly Dictionary<string, Task<bool>> consentRequests = new();

        /// <summary>Waits for Boot, then shows the configured consent prompt once per copy version. Dismissal leaves the choice open.<br/>
        /// False when push is not running. Canceling ends only this wait: an open prompt stays and records the choice.</summary>
        public static async UniTask<bool> RequestConsentAsync(PushTypeKey key, CancellationToken token = default) {
            CheckThread(); token.ThrowIfCancellationRequested();
            if (session == null) {
                // Boot throws when it is not part of the running startup; that is reported like any boot that did not succeed.
                try { await Boot.WhenReady(token); } catch (InvalidOperationException) { }
                if (session == null) {
                    Debug.LogWarning("Notification Cloud is not running; the consent choice stays open.");
                    return false;
                }
            }
            return await Ask(key).AsUniTask().AttachExternalCancellation(token);

            // The prompt and its answer are shared by every caller and outlive a canceled wait.
            static Task<bool> Ask(PushTypeKey key) {
                var session = Current;
                var type = session.Type(key);
                if (!type.requiresConsent) throw new ArgumentException("This type does not require consent.", nameof(key));
                if (session.State.ConsentChoice(type) is { } prior) return Task.FromResult(prior);
                if (consentRequests.TryGetValue(type.id, out var request)) return request;
                if (consentRequests.Count is not 0) throw new InvalidOperationException("Wait for the open consent prompt to close.");
                if (!type.HasDialogCopy) throw new InvalidOperationException("Configure the consent title, body and buttons for this type.");
                var dialog = PushConsentDialog.Show(type);
                consentDialogs.Add(type.id, dialog);
                return consentRequests[type.id] = RecordChoice(session, type, dialog);
            }

            static async Task<bool> RecordChoice(PushSession session, PushType type, PushConsentDialog dialog) {
                var version = type.copyVersion;
                try {
                    var choice = await dialog.Choice;
                    if (choice.HasValue) session.SetEnabled(type, choice.Value, version);
                    return choice is true;
                } finally {
                    consentDialogs.Remove(type.id);
                    consentRequests.Remove(type.id);
                }
            }
        }
    }

    /// <summary>The device's own dialog, or the game's Custom Consent View.</summary>
    internal sealed class PushConsentDialog : MonoBehaviour {
        private readonly TaskCompletionSource<bool?> choice = new();
        internal Task<bool?> Choice => choice.Task;

        internal static PushConsentDialog Show(PushType type) {
            var root = type.customConsentView == null ? new GameObject("RiseOn push consent") : Instantiate(type.customConsentView).gameObject;
            DontDestroyOnLoad(root);
            var dialog = root.AddComponent<PushConsentDialog>();
            dialog.AskAsync(root.GetComponent<PushConsentView>(), type).Forget();
            return dialog;
        }

        private async UniTaskVoid AskAsync(PushConsentView view, PushType type) {
            bool? result = null;
            try {
                result = view != null
                    ? await view.ChooseAsync(new PushConsentPrompt(type.consentTitle, type.consentBody, type.accept, type.decline, type.sortingOrder), destroyCancellationToken)
                    : await PlatformSdk.ShowAlertAsync(new PlatformAlert(type.consentTitle, type.consentBody, new PlatformAlertAction[] { new(type.accept), new(type.decline, PlatformAlertActionStyle.Cancel) }), destroyCancellationToken) is 0;
            }
            catch (OperationCanceledException) when (this == null) { return; }
            catch (Exception error) { Debug.LogException(error, this); } // A broken view leaves the choice open, so the game can ask again.
            if (this != null) Close(result);
        }

        internal void Close(bool? result) {
            choice.TrySetResult(result);
            Destroy(gameObject);
        }

        private void OnDestroy() { choice.TrySetResult(null); }
    }
}