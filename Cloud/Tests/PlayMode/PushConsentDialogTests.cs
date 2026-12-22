using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RiseOn.Notification.Cloud.PlayTests {
    public sealed class PushConsentDialogTests {
        [UnityTest]
        public IEnumerator CustomViewGetsTheCopyAndItsAnswerIsTheChoice() {
            var view = new GameObject("Consent view").AddComponent<TestView>();
            try {
                var dialog = PushConsentDialog.Show(new PushType { customConsentView = view, consentTitle = "Your choice", decline = "No thanks", sortingOrder = 16027 });
                var shown = dialog.GetComponent<TestView>();
                Assert.That(shown, Is.Not.SameAs(view));
                Assert.That(shown.Prompt.Title, Is.EqualTo("Your choice"));
                Assert.That(shown.Prompt.Decline, Is.EqualTo("No thanks"));
                Assert.That(shown.Prompt.SortingOrder, Is.EqualTo(16027));
                Assert.That(dialog.Choice.IsCompleted, Is.False);
                shown.Answer.TrySetResult(false);
                Assert.That(dialog.Choice.IsCompletedSuccessfully, Is.True);
                Assert.That(dialog.Choice.Result, Is.False);
                yield return null;
                Assert.That(shown == null, Is.True, "The pack destroys the view after the answer.");
            } finally { Object.Destroy(view.gameObject); }
        }

        [UnityTest]
        public IEnumerator CustomViewThatFailsLeavesTheChoiceOpen() {
            var view = new GameObject("Consent view").AddComponent<TestView>();
            try {
                var dialog = PushConsentDialog.Show(new PushType { customConsentView = view });
                LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken view");
                dialog.GetComponent<TestView>().Answer.TrySetException(new System.InvalidOperationException("broken view"));
                Assert.That(dialog.Choice.Result, Is.Null);
                yield return null;
            } finally { Object.Destroy(view.gameObject); }
        }

        private sealed class TestView : PushConsentView {
            internal readonly UniTaskCompletionSource<bool?> Answer = new();
            internal PushConsentPrompt Prompt;
            public override UniTask<bool?> ChooseAsync(PushConsentPrompt prompt, CancellationToken token) { Prompt = prompt; return Answer.Task; }
        }

        [UnityTest]
        public IEnumerator DialogUsesConfiguredCopyAndWaitsForAnExplicitChoice() {
            var type = new PushType();
            type.consentTitle = "Your choice";
            type.consentBody = "Receive optional in-game offer notifications.";
            type.accept = "Receive offers";
            type.decline = "Keep disabled";
            type.sortingOrder = 16027;
            var dialog = PushConsentDialog.Show(type);
            try {
                yield return null;
                var document = dialog.GetComponent<UIDocument>();
                var root = document.rootVisualElement;
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(16027));
                Assert.That(root.Q<Label>("consent-body").text, Is.EqualTo(type.consentBody));
                Assert.That(dialog.Choice.IsCompleted, Is.False);
                var button = root.Q<Button>("consent-decline");
                Assert.That(button.text, Is.EqualTo("Keep disabled"));
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = button;
                button.SendEvent(submit);
                Assert.That(dialog.Choice.IsCompletedSuccessfully, Is.True);
                Assert.That(dialog.Choice.Result, Is.False);
            } finally {
                if (dialog != null) UnityEngine.Object.Destroy(dialog.gameObject);
            }
        }
    }
}