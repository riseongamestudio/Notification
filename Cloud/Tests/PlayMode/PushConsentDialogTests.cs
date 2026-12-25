using System.Collections;
using System.Linq;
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
        public IEnumerator TheDeviceDialogShowsTheCopyAndWaitsForAnExplicitChoice() {
            var dialog = PushConsentDialog.Show(new PushType { consentTitle = "Your choice", consentBody = "Receive optional in-game offer notifications.", accept = "Receive offers", decline = "Keep disabled" });
            try {
                yield return null;
                var root = Object.FindObjectsByType<UIDocument>().Select(document => document.rootVisualElement).Single(element => element.Query<Label>().Where(label => label.text == "Your choice").First() != null);
                Assert.That(root.Query<Label>().Where(label => label.text == "Receive optional in-game offer notifications.").First(), Is.Not.Null);
                Assert.That(dialog.Choice.IsCompleted, Is.False);
                var button = root.Query<Button>().Where(choice => choice.text == "Keep disabled").First();
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = button;
                button.SendEvent(submit);
                yield return null;
                Assert.That(dialog.Choice.IsCompletedSuccessfully, Is.True);
                Assert.That(dialog.Choice.Result, Is.False);
            } finally {
                if (dialog != null) Object.Destroy(dialog.gameObject);
            }
        }
    }
}