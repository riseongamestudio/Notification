using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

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

    internal sealed class PushConsentDialog : MonoBehaviour {
        private readonly TaskCompletionSource<bool?> choice = new();
        private PanelSettings panel;
        private UIDocument document;
        private PanelRenderer customRenderer;
        internal Task<bool?> Choice => choice.Task;

        internal static PushConsentDialog Show(PushType type) {
            var view = type.customConsentView;
            if (view != null && view.MissingReferences() is { Length: > 0 } missing)
                throw new InvalidOperationException("Assign " + missing + " on the Custom Consent View.");
            GameObject root = null;
            try {
                root = view == null ? new GameObject("RiseOn push consent", typeof(UIDocument)) : Instantiate(view).gameObject;
                DontDestroyOnLoad(root);
                var dialog = root.AddComponent<PushConsentDialog>();
                if (view == null) dialog.Build(type);
                else dialog.Bind(root.GetComponent<PushConsentView>(), type);
                return dialog;
            } catch {
                if (root != null) Destroy(root);
                throw;
            }
        }

        private void Bind(PushConsentView view, PushType type) {
            customRenderer = view.GetComponent<PanelRenderer>();
            panel = CreatePanel(customRenderer.panelSettings, type.sortingOrder);
            customRenderer.panelSettings = panel;
            customRenderer.RegisterUIReloadCallback(Theme);
            view.title.RegisterReferenceResolvedCallback(label => label.text = type.consentTitle);
            view.body.RegisterReferenceResolvedCallback(label => label.text = type.consentBody);
            view.accept.RegisterReferenceResolvedCallback(button => Answer(button, type.accept, Accept));
            view.decline.RegisterReferenceResolvedCallback(button => Answer(button, type.decline, Decline));

            static void Theme(PanelRenderer _, VisualElement root) { root.EnableInClassList("riseon-consent-dark", IsDark()); }

            // A reload resolves the reference again, possibly to the same element.
            static void Answer(Button button, string text, Action answer) {
                button.text = text;
                button.clicked -= answer;
                button.clicked += answer;
            }
        }

        private void Build(PushType type) {
            document = GetComponent<UIDocument>();
            panel = CreatePanel(document.panelSettings, type.sortingOrder);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(960, 600);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            document.panelSettings = panel;
            var root = document.rootVisualElement ?? throw new InvalidOperationException("The push consent UIDocument must be enabled.");
            root.EnableInClassList("riseon-consent-dark", IsDark());
            var style = Resources.Load<StyleSheet>("RiseOnPushConsent");
            if (style == null) throw new InvalidOperationException("The push consent stylesheet is missing.");
            root.styleSheets.Add(style);
            var overlay = new VisualElement();
            overlay.AddToClassList("riseon-consent-overlay");
            var card = new VisualElement();
            card.AddToClassList("riseon-consent-card");
            var buttons = new VisualElement();
            buttons.AddToClassList("riseon-consent-buttons");
            card.Add(new Label(type.consentTitle) { name = "consent-title" });
            var scroll = new ScrollView();
            scroll.Add(new Label(type.consentBody) { name = "consent-body" });
            card.Add(scroll);
            buttons.Add(new Button(Decline) { name = "consent-decline", text = type.decline });
            buttons.Add(new Button(Accept) { name = "consent-accept", text = type.accept });
            card.Add(buttons);
            overlay.Add(card);
            root.Add(overlay);
        }

        private static PanelSettings CreatePanel(PanelSettings source, int sortingOrder) {
            var theme = Resources.Load<ThemeStyleSheet>("RiseOnPushConsentTheme");
            if (theme == null) throw new InvalidOperationException("The push consent UI theme is missing.");
            var panel = source != null ? Instantiate(source) : ScriptableObject.CreateInstance<PanelSettings>();
            if (panel.themeStyleSheet == null) panel.themeStyleSheet = theme;
            panel.sortingOrder = sortingOrder;
            return panel;
        }

        private static bool IsDark() {
#if UNITY_EDITOR
            return UnityEditor.EditorGUIUtility.isProSkin;
#elif UNITY_ANDROID
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var resources = activity.Call<AndroidJavaObject>("getResources");
            using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
            return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
#elif UNITY_IOS
            return IOSUsesDarkAppearance() is not 0;
#else
            return false;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "ROPushUsesDarkAppearance")]
        private static extern int IOSUsesDarkAppearance();
#endif

        private void Accept() => Close(true);
        private void Decline() => Close(false);

        internal void Close(bool? result) {
            if (document != null) document.enabled = false;
            if (customRenderer != null) customRenderer.enabled = false;
            choice.TrySetResult(result);
            Destroy(gameObject);
        }

        private void OnDestroy() {
            choice.TrySetResult(null);
            if (panel != null) Destroy(panel);
        }
    }
}