using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Notification.Cloud {
    /// <summary>
    /// The root component of a Custom Consent View prefab, beside its PanelRenderer. Point the four references at elements of the renderer's UXML.<br/>
    /// The pack fills their texts, takes the answer from the two buttons and destroys the instance.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class PushConsentView : MonoBehaviour {
        [SerializeField] internal VisualElementReference<Label> title = new();
        [SerializeField] internal VisualElementReference<Label> body = new();
        [SerializeField] internal VisualElementReference<Button> accept = new();
        [SerializeField] internal VisualElementReference<Button> decline = new();

        /// <summary>The names of the references that point at no element of this object's renderer, comma-separated; empty when all are set.</summary>
        internal string MissingReferences() {
            var renderer = GetComponent<PanelRenderer>();
            var references = new (string Name, VisualElementReference Value)[] { ("Title", title), ("Body", body), ("Accept", accept), ("Decline", decline) };
            return string.Join(", ", references.Where(reference => !IsSet(reference.Value, renderer)).Select(reference => reference.Name));

            static bool IsSet(VisualElementReference reference, PanelRenderer renderer) {
                return reference != null && renderer != null && reference.panelRenderer == renderer && !reference.authoringPath.path.IsEmpty;
            }
        }
    }
}