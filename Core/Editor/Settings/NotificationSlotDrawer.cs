using System;
using System.Globalization;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace RiseOn.Notification.Editor {
    internal sealed class NotificationSlotDrawer : OdinValueDrawer<int> {
        protected override void DrawPropertyLayout(GUIContent label) {
            if (Property.Tree.WeakTargets[0] is not NotificationSettings || Property.Parent?.Name is not "slotMinutes") { CallNextDrawer(label); return; }
            var rect = EditorGUILayout.GetControlRect(); if (label != null) rect = EditorGUI.PrefixLabel(rect, label);
            var value = ValueEntry.SmartValue;
            EditorGUI.BeginChangeCheck();
            var text = EditorGUI.DelayedTextField(rect, $"{value / 60:00}:{value % 60:00}");
            GUI.Label(rect, new GUIContent("", "Local time as HH:mm, 00:00 to 23:59."));
            // Refused input leaves the value, so the field shows it again.
            if (EditorGUI.EndChangeCheck() && TryParse(text, out var minute)) ValueEntry.SmartValue = minute;

            static bool TryParse(string text, out int minute) {
                var parsed = TimeSpan.TryParseExact(text?.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out var time);
                minute = parsed ? (int) time.TotalMinutes : 0;
                return parsed;
            }
        }
    }
}