using System;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Notifications.Editor {
    internal sealed class NotificationSlotDrawer : OdinValueDrawer<int> {
        protected override void DrawPropertyLayout(GUIContent label) {
            if (Property.Tree.WeakTargets[0] is not NotificationSettings || Property.Parent?.Name is not "slotMinutes") { CallNextDrawer(label); return; }
            var rect = EditorGUILayout.GetControlRect(); if (label != null) rect = EditorGUI.PrefixLabel(rect, label);
            var current = Mathf.Clamp(ValueEntry.SmartValue, 0, 1439);
            EditorGUI.BeginChangeCheck();
            var text = EditorGUI.DelayedTextField(rect, $"{current / 60:00}:{current % 60:00}");
            if (!EditorGUI.EndChangeCheck()) return;
            var value = TryParseClock(text, out var minutes) ? minutes : current;
            Property.Tree.DelayActionUntilRepaint(() => ValueEntry.SmartValue = value);
        }
        internal static bool TryParseClock(string text, out int minutes) {
            minutes = 0;
            text = text?.Trim();
            if (text == null || text.Length != 5 || text[2] != ':') return false;
            if (text[0] < '0' || text[0] > '2' || text[1] < '0' || text[1] > '9' ||
                text[3] < '0' || text[3] > '5' || text[4] < '0' || text[4] > '9') return false;
            var hours = (text[0] - '0') * 10 + text[1] - '0';
            if (hours >= 24) return false;
            minutes = hours * 60 + (text[3] - '0') * 10 + text[4] - '0';
            return true;
        }
    }
}
