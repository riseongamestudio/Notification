using System;
using System.IO;
using RiseOn.Notification;
using RiseOn.Notification.Editor;
using UnityEditor;
using UnityEngine;
using Sirenix.OdinInspector.Editor;
using Object = UnityEngine.Object;

internal static class Program {
    private static int checks;
    private static void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
    private static void Main() {
        for (int minute = 0; minute < 1440; minute++) Check(NotificationSlotDrawer.TryParseClock($"{minute / 60:00}:{minute % 60:00}", out int parsed) && parsed == minute, "clock roundtrip");
        foreach (var invalid in new[] { null, "", "9:00", "24:00", "23:60", "12:99", "-1:00", "12.00", "١٢:٠٠", "12:00:00" }) Check(!NotificationSlotDrawer.TryParseClock(invalid, out _), "reject malformed clock");
        Check(NotificationSlotDrawer.TryParseClock(" 09:05 ", out int trimmed) && trimmed == 545, "whitespace accepted");
        var drawer = new NotificationSlotDrawer { Property = new InspectorProperty { Tree = new Tree { WeakTargets = new object[] { new NotificationSettings() } }, Parent = new InspectorProperty { Name = "slotMinutes" } } };
        drawer.ValueEntry.SmartValue = 600; EditorGUI.changed = true; EditorGUI.next = "bad"; drawer.Draw(); Check(drawer.ValueEntry.SmartValue == 600, "invalid text preserves serialized minutes");
        drawer.ValueEntry.SmartValue = 9000; EditorGUI.changed = true; drawer.Draw(); Check(drawer.ValueEntry.SmartValue == 1439, "invalid old minutes clamped on committed edit");
        EditorGUI.changed = true; EditorGUI.next = "01:23"; drawer.Draw(); Check(drawer.ValueEntry.SmartValue == 83, "valid edit writes minute integer");
        var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "notification-settings-checks-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory); var previous = Environment.CurrentDirectory;
        try {
            Environment.CurrentDirectory = directory;
            NotificationProjectSettings.current = new() { path = "Assets/settings.asset" }; var definition = new Object { path = "Assets/type.asset" }; NotificationProjectSettings.current.data.definitions.Add(definition);
            var cache = new NotificationSettingsCache(); var initial = cache.Read();
            for (int i = 0; i < 500; i++) Check(ReferenceEquals(initial, cache.Read()), "repaint reuses snapshot");
            Check(cache.Builds == 1 && NotificationCompiler.applied == 1 && NotificationProjectSettings.finds == 1 && NotificationSetup.reads == 1, "repaint does not discover hash validate or reread icons");
            definition.dirty++; cache.Poll(); Check(!ReferenceEquals(initial, cache.Read()), "dirty authoring invalidates");
            int count = cache.Builds; Undo.Edit(definition); cache.Read(); Check(cache.Builds == count + 1, "Undo modification invalidates");
            count = cache.Builds; Undo.Redo(); cache.Read(); Check(cache.Builds == count + 1, "Undo redo invalidates");
            count = cache.Builds; EditorApplication.Project(); cache.Read(); Check(cache.Builds == count + 1, "asset import project change invalidates");
            count = cache.Builds; EditorApplication.Play(); cache.Read(); Check(cache.Builds == count + 1, "play mode invalidates");
            count = cache.Builds; EditorUserBuildSettings.Target(); cache.Read(); Check(cache.Builds == count + 1, "build target invalidates");
            count = cache.Builds; ObjectChangeEvents.Change(new Object { path = "Assets/shared-condition.asset" }); cache.Read(); Check(cache.Builds == count + 1, "shared content dependency invalidates");
            count = cache.Builds; File.WriteAllText("input", "external regenerated catalog"); EditorApplication.Update(); cache.Read(); Check(cache.Builds == count + 1, "generated input file invalidates");
            count = cache.Builds; File.WriteAllText("native", "new icon config"); cache.Poll(); cache.Read(); Check(cache.Builds == count + 1, "native file invalidates");
            count = cache.Builds; using (cache.WatchGuiChanges()) { EditorGUI.changed = true; } cache.Read(); Check(cache.Builds == count + 1, "committed GUI edit invalidates");
            Check(cache.Read().SmallIcon == NotificationSetup.small && cache.Read().LargeIcon == NotificationSetup.large, "both icon bindings retained");
            count = SettingsService.repaints; cache.Dispose(); EditorApplication.Project(); Undo.Redo(); EditorApplication.Update(); Check(SettingsService.repaints == count, "dispose detaches callbacks");
            bool threw = false; try { cache.Read(); } catch (ObjectDisposedException) { threw = true; } Check(threw, "disposed cache cannot be reused");
            NotificationProjectSettings.fail = true; using var malformed = new NotificationSettingsCache(); Check(malformed.Read().Error == "duplicate settings", "discovery failure retained"); NotificationProjectSettings.fail = false; EditorApplication.Project(); Check(malformed.Read().Settings != null && malformed.Read().Error == null, "invalidation recovers malformed authoring");
        } finally { Environment.CurrentDirectory = previous; Directory.Delete(directory, true); }
        Console.WriteLine($"Settings checks PASS: {checks}");
    }
}
