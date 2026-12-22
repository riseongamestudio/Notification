using RiseOn.Core.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Notification.Cloud.Editor {
    internal static partial class PushSettingsProvider {
        private const string TypesSection = "RiseOn.Notification.Cloud.Types";
        private static readonly SectionRows typeRows = new();

        private static void SetTypeFolds(bool open) {
            SessionState.SetBool(TypesSection, open);
            foreach (var type in draft.types ?? new()) SessionState.SetBool(TypeSection(type), open);
        }

        private static string TypeSection(PushType type) { return TypesSection + "." + type.guid; }

        private static void DrawTypes(SerializedObject asset) {
            var list = asset.FindProperty("types");
            using var section = Section.Foldout(TypesSection, "Notification types", "Each type owns its Android channel and Firebase audience.",
                buttons: 1, padded: false, showArrow: list.arraySize > 0, onFold: (open, alt) => { if (alt) SetTypeFolds(open); });
            if (section.Button(0, SdfIconType.Plus, "Add a notification type")) {
                asset.ApplyModifiedProperties();
                Undo.RecordObject(draft, "Add Cloud notification type");
                draft.types ??= new();
                var added = new PushType();
                draft.types.Add(added);
                SessionState.SetBool(TypesSection, true);
                SessionState.SetBool(TypeSection(added), true);
                asset.Update();
            }
            if (!section.Open) return;
            typeRows.Draw(list.arraySize, index => DrawType(asset, list.GetArrayElementAtIndex(index), draft.types[index]), "Add a notification type.",
                (from, to) => {
                    asset.ApplyModifiedProperties();
                    Undo.RecordObject(draft, "Reorder Cloud notification types");
                    var moved = draft.types[from];
                    draft.types.RemoveAt(from);
                    draft.types.Insert(to, moved);
                    asset.Update();
                },
                index => {
                    asset.ApplyModifiedProperties();
                    Remove(draft.types[index]);
                    asset.Update();
                }, "Remove this type");

            static void DrawType(SerializedObject asset, SerializedProperty property, PushType type) {
                using var row = Section.NamedFoldout(TypeSection(type), type.id, out var renamed, "Type ID, lowercase. It names the type in generated code.",
                    open: false, suffix: type.displayName);
                if (renamed != null) {
                    asset.ApplyModifiedProperties();
                    Undo.RecordObject(draft, "Rename Cloud notification type");
                    type.id = renamed;
                    asset.Update();
                }
                if (!row.Open) return;
                Field(property, "displayName", "Display name");
                Field(property, "channelId", "Channel ID");
                Field(property, "channelDescription", "Channel note");
                Field(property, "topicSuffix", "Topic suffix");
                Field(property, "requiresConsent", "Explicit consent");
                if (!property.FindPropertyRelative("requiresConsent").boolValue) return;
                Field(property, "copyVersion", "Copy version");
                Field(property, "consentTitle", "Prompt title");
                Field(property, "consentBody", "Prompt body");
                Field(property, "accept", "Accept text");
                Field(property, "decline", "Decline text");
                Field(property, "customConsentView", "Custom Consent View");
                var view = property.FindPropertyRelative("customConsentView").objectReferenceValue as PushConsentView;
                if (view == null) EditorGUILayout.HelpBox("Empty uses the built-in view.", MessageType.None);
                else if (view.MissingReferences() is { Length: > 0 } missing) HelpBoxUtility.Draw($"Assign {missing} on this view.", MessageType.Error);
                Field(property, "sortingOrder", "Sorting order");

                static void Field(SerializedProperty type, string name, string label) { EditorGUILayout.PropertyField(type.FindPropertyRelative(name), new GUIContent(label)); }
            }

            static void Remove(PushType selected) {
                Run(() => {
                    var previous = applied.types.Find(item => item.guid == selected.guid);
                    var usages = previous == null ? System.Array.Empty<string>() : PushKeys.Usages(applied, previous);
                    if (usages.Count > 0) throw new System.InvalidOperationException("Remove or reassign these callers first: " + string.Join(", ", usages));
                    if (!EditorUtility.DisplayDialog("Remove notification type", "No callers found. Remove this type from the pending runtime settings?", "Remove unused type", "Keep type")) return;
                    Undo.RecordObject(draft, "Remove Cloud notification type");
                    draft.types.Remove(selected);
                });
            }
        }
    }
}