using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace RiseOn.Notification.Cloud {
    /// <summary>The texts of a consent prompt, from the notification type's settings.</summary>
    public readonly struct PushConsentPrompt {
        public readonly string Title, Body, Accept, Decline;
        /// <summary>The type's sorting order; use it on the view's Canvas or panel.</summary>
        public readonly int SortingOrder;

        public PushConsentPrompt(string title, string body, string accept, string decline, int sortingOrder) {
            Title = title;
            Body = body;
            Accept = accept;
            Decline = decline;
            SortingOrder = sortingOrder;
        }
    }

    /// <summary>
    /// Base class of a game's own consent prompt, in uGUI or UI Toolkit. Put it on a prefab's root and select the prefab as the type's Custom Consent View.<br/>
    /// The pack creates the prefab when it has to ask and destroys it when the method returns.
    /// </summary>
    public abstract class PushConsentView : MonoBehaviour {
        /// <summary>True when the player accepts, false when they decline, null when they close the prompt without a choice.</summary>
        public abstract UniTask<bool?> ChooseAsync(PushConsentPrompt prompt, CancellationToken token);
    }
}