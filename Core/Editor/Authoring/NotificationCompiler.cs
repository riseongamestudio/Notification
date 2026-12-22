using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using RiseOn.Notification.Generation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEngine;
namespace RiseOn.Notification.Editor {
    internal static class NotificationCompiler {
        internal const string GeneratedOutput = "Assets/RiseOn/Notification/Generated/Notification.g.cs";
        internal const string AssemblyReference = "Assets/RiseOn/Notification/Generated/Notification.asmref";
        internal const string Input = "Assets/RiseOn/Notification/Generated/Notification.RiseOnNotificationGenerator.additionalfile";
        internal const string Catalog = "Assets/RiseOn/Notification/Resources/RiseOnNotificationCatalog.asset";
        internal const string Snapshot = "UserSettings/RiseOnNotificationsSnapshot.json";
        internal const string Refactored = "UserSettings/RiseOnNotificationsRefactored.txt";
        [Serializable] private sealed class Saved { public string project, data; public SavedDefinition[] definitions; }
        [Serializable] private sealed class SavedDefinition { public string guid, json; }
        internal static string Hash(NotificationProjectSettings settings) {
            using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Canonical(settings)))).Replace("-", "").ToLowerInvariant();
        }
        internal static string Canonical(NotificationProjectSettings settings) {
            var text = new StringBuilder("Notification:2{");
            using var project = new SerializedObject(settings);
            AppendProperty(project.FindProperty("outputNamespace"), text, new());
            AppendProperty(project.FindProperty("outputAssembly"), text, new());
            using var data = new SerializedObject(settings.data);
            var property = data.GetIterator();
            if (property.Next(true)) do {
                if (property.name.StartsWith("m_", StringComparison.Ordinal) || property.name is "hash" or "definitions" or "rules") continue;
                AppendProperty(property, text, new());
            } while (property.Next(false));
            text.Append("|definitions[").Append(settings.data.definitions.Count).Append(']');
            foreach (var definition in settings.data.definitions.Where(x => x != null).OrderBy(x => x.guid, StringComparer.Ordinal)) {
                using var serialized = new SerializedObject(definition);
                var field = serialized.GetIterator(); text.Append('{');
                if (field.Next(true)) do { if (!field.name.StartsWith("m_", StringComparison.Ordinal)) AppendProperty(field, text, new()); } while (field.Next(false));
                text.Append('}');
            }
            var rules = data.FindProperty("rules"); text.Append("|rules[").Append(rules.arraySize).Append(']');
            foreach (var i in Enumerable.Range(0, rules.arraySize).OrderBy(i => rules.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue, StringComparer.Ordinal)) AppendProperty(rules.GetArrayElementAtIndex(i), text, new());
            return text.Append('}').ToString();
        }
        internal static string CanonicalProperty(SerializedProperty property) {
            var text = new StringBuilder(); AppendProperty(property, text, new()); return text.ToString();
        }
        private static void AppendProperty(SerializedProperty property, StringBuilder text, List<long> ancestors) {
            text.Append('|'); AppendString(text, property.name.StartsWith("data[", StringComparison.Ordinal) ? "item" : property.name);
            text.Append(':').Append(property.propertyType).Append(':'); AppendString(text, property.type); text.Append('{');
            if (property.isArray && property.propertyType is not SerializedPropertyType.String) {
                text.Append("size=").Append(property.arraySize.ToString(System.Globalization.CultureInfo.InvariantCulture));
                for (var i = 0; i < property.arraySize; i++) AppendProperty(property.GetArrayElementAtIndex(i), text, ancestors);
            } else switch (property.propertyType) {
                case SerializedPropertyType.ObjectReference: AppendReference(property.objectReferenceValue, text); break;
                case SerializedPropertyType.ExposedReference: AppendReference(property.exposedReferenceValue, text); break;
                case SerializedPropertyType.String: AppendString(text, property.stringValue); break;
                case SerializedPropertyType.Boolean: text.Append(property.boolValue ? "true" : "false"); break;
                case SerializedPropertyType.Integer: text.Append(property.type is "ulong" ? property.ulongValue.ToString(System.Globalization.CultureInfo.InvariantCulture) : property.longValue.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.RenderingLayerMask: text.Append(property.uintValue.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case SerializedPropertyType.Enum: text.Append(property.intValue.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case SerializedPropertyType.Character:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.FixedBufferSize: text.Append(property.intValue.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case SerializedPropertyType.Float: AppendNumbers(text, property.doubleValue); break;
                case SerializedPropertyType.Color: var color = property.colorValue; AppendNumbers(text, color.r, color.g, color.b, color.a); break;
                case SerializedPropertyType.Vector2: var v2 = property.vector2Value; AppendNumbers(text, v2.x, v2.y); break;
                case SerializedPropertyType.Vector3: var v3 = property.vector3Value; AppendNumbers(text, v3.x, v3.y, v3.z); break;
                case SerializedPropertyType.Vector4: var v4 = property.vector4Value; AppendNumbers(text, v4.x, v4.y, v4.z, v4.w); break;
                case SerializedPropertyType.Quaternion: var q = property.quaternionValue; AppendNumbers(text, q.x, q.y, q.z, q.w); break;
                case SerializedPropertyType.Rect: var rect = property.rectValue; AppendNumbers(text, rect.x, rect.y, rect.width, rect.height); break;
                case SerializedPropertyType.Bounds: var bounds = property.boundsValue; AppendNumbers(text, bounds.center.x, bounds.center.y, bounds.center.z, bounds.size.x, bounds.size.y, bounds.size.z); break;
                case SerializedPropertyType.Vector2Int: var v2i = property.vector2IntValue; AppendNumbers(text, v2i.x, v2i.y); break;
                case SerializedPropertyType.Vector3Int: var v3i = property.vector3IntValue; AppendNumbers(text, v3i.x, v3i.y, v3i.z); break;
                case SerializedPropertyType.RectInt: var ri = property.rectIntValue; AppendNumbers(text, ri.x, ri.y, ri.width, ri.height); break;
                case SerializedPropertyType.BoundsInt: var bi = property.boundsIntValue; AppendNumbers(text, bi.position.x, bi.position.y, bi.position.z, bi.size.x, bi.size.y, bi.size.z); break;
                case SerializedPropertyType.AnimationCurve:
                    var curve = property.animationCurveValue; AppendNumbers(text, (int)curve.preWrapMode, (int)curve.postWrapMode, curve.length);
                    foreach (var key in curve.keys) AppendNumbers(text, key.time, key.value, key.inTangent, key.outTangent, key.inWeight, key.outWeight, (int)key.weightedMode);
                    break;
                case SerializedPropertyType.Gradient:
                    var gradient = property.gradientValue; AppendNumbers(text, (int)gradient.mode, (int)gradient.colorSpace, gradient.colorKeys.Length);
                    foreach (var key in gradient.colorKeys) AppendNumbers(text, key.time, key.color.r, key.color.g, key.color.b, key.color.a);
                    AppendNumbers(text, gradient.alphaKeys.Length); foreach (var key in gradient.alphaKeys) AppendNumbers(text, key.time, key.alpha);
                    break;
                case SerializedPropertyType.Hash128: AppendString(text, property.hash128Value.ToString()); break;
                // Entity IDs and nonpersistent object references belong to the current Editor session.
                case SerializedPropertyType.EntityId: text.Append("excluded-session-state"); break;
                case SerializedPropertyType.ManagedReference:
                    AppendString(text, property.managedReferenceFullTypename);
                    if (property.managedReferenceValue == null) { text.Append("null"); break; }
                    var id = property.managedReferenceId; var ancestor = ancestors.IndexOf(id);
                    if (ancestor >= 0) { text.Append("cycle:").Append(ancestor); break; }
                    ancestors.Add(id); AppendChildren(property, text, ancestors); ancestors.RemoveAt(ancestors.Count - 1);
                    break;
                case SerializedPropertyType.Generic: AppendChildren(property, text, ancestors); break;
                default: throw new NotSupportedException("Unsupported canonical property: " + property.propertyType + " at " + property.propertyPath);
            }
            text.Append('}');
        }
        private static void AppendChildren(SerializedProperty property, StringBuilder text, List<long> ancestors) {
            var child = property.Copy();
            if (child.Next(true)) while (child.depth > property.depth) { AppendProperty(child, text, ancestors); if (!child.Next(false)) break; }
        }
        private static void AppendReference(UnityEngine.Object value, StringBuilder text) {
            if (value == null || !EditorUtility.IsPersistent(value)) { text.Append("null"); return; }
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out var guid, out long id) || string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Persistent reference has no stable asset identifier.");
            AppendString(text, guid); text.Append(':').Append(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        private static void AppendString(StringBuilder text, string value) {
            value ??= string.Empty;
            var escaped = value.Replace("\\", "\\\\").Replace("|", "\\|").Replace(":", "\\:").Replace("{", "\\{").Replace("}", "\\}").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\0", "\\0");
            text.Append('s').Append(Encoding.UTF8.GetByteCount(escaped).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(':').Append(escaped);
        }
        private static void AppendNumbers(StringBuilder text, params double[] values) { foreach (var value in values) text.Append('|').Append(value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); }
        internal static string OutputPath(NotificationProjectSettings settings) {
            if (settings.outputAssembly is "Assembly-CSharp") return GeneratedOutput;
            var asmdef = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(settings.outputAssembly);
            if (string.IsNullOrEmpty(asmdef) || !asmdef.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("Choose a game assembly defined under Assets.");
            return GeneratedOutput;
        }
        internal static string BuildCode(NotificationProjectSettings settings) { return Generation.NotificationCode.Build(settings.outputNamespace, Hash(settings), settings.data.definitions.Select(x => (x.guid, x.key))); }
        internal static string BuildInput(NotificationProjectSettings settings) {
            return "V|1\nH|" + Hash(settings) + "\nA|" + settings.outputAssembly + "\nN|" + settings.outputNamespace + "\nO|" + OutputPath(settings) + "\n" + string.Join("\n", settings.data.definitions.OrderBy(x => x.guid, StringComparer.Ordinal).Select(x => "T|" + x.guid + "|" + x.key));
        }
        internal static string AssemblyReferenceContent(NotificationProjectSettings settings) => "{\"reference\":\"GUID:" + AssetDatabase.AssetPathToGUID(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(settings.outputAssembly)) + "\"}";
        internal static bool IsApplied(NotificationProjectSettings settings) {
            return settings != null && File.Exists(Input) && File.ReadAllText(Input).Replace("\r\n", "\n") == BuildInput(settings)
                && File.Exists(OutputPath(settings)) && File.ReadAllText(OutputPath(settings)).Replace("\r\n", "\n") == BuildCode(settings)
                && AssetDatabase.LoadAssetAtPath<NotificationSettings>(Catalog)?.hash == Hash(settings)
                && (settings.outputAssembly == "Assembly-CSharp" ? !File.Exists(AssemblyReference)
                    : File.Exists(AssemblyReference) && File.Exists(AssemblyReference + ".meta") && File.ReadAllText(AssemblyReference) == AssemblyReferenceContent(settings));
        }
        internal static Type OutputType(NotificationProjectSettings settings) {
            return AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(x => x.GetName().Name == settings.outputAssembly)?.GetType(settings.outputNamespace + ".Notification") ?? throw new InvalidOperationException("The last applied Notification type is not compiled/resolvable. Restore that type before previewing usages or renames.");
        }
        internal static List<(string From, string To)> Renames(NotificationProjectSettings settings) {
            var old = Previous(); return settings.data.definitions.Where(x => old.TryGetValue(x.guid, out var key) && key != x.key).Select(x => (old[x.guid], x.key)).ToList();
        }

        /// <summary>Refuses headless catalog mutations that would silently rename or remove generated members.</summary>
        internal static string HeadlessMutationProblem(NotificationProjectSettings settings) {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            var baseline = File.Exists(Input) ? NotificationHeadlessInput.Parse(File.ReadAllText(Input)) : null;
            if (baseline == null) {
                foreach (var path in new[] { GeneratedOutput, Catalog, AssemblyReference })
                    if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                        return "Notification output is occupied without an applied declaration. Restore ownership through the editor before applying headlessly.";
                return null;
            }
            if (baseline.Assembly != settings.outputAssembly || baseline.Namespace != settings.outputNamespace || baseline.Output != OutputPath(settings))
                return "Notification assembly, namespace and output changes require the production refactor workflow in the editor.";
            var written = baseline.Types;
            var current = settings.data.definitions.Where(definition => definition != null).ToDictionary(definition => definition.guid, definition => definition.key);
            var renames = written.Where(pair => current.TryGetValue(pair.Key, out var key) && key != pair.Value)
                .Select(pair => $"{pair.Value} -> {current[pair.Key]}").ToArray();
            var removals = written.Where(pair => !current.ContainsKey(pair.Key)).Select(pair => pair.Value).ToArray();
            if (renames.Length is 0 && removals.Length is 0) {
                if (Directory.Exists(baseline.Output) || File.Exists(baseline.Output) && File.ReadAllText(baseline.Output).Replace("\r\n", "\n") != Generation.NotificationCode.Build(baseline.Namespace, baseline.Hash, written.Select(pair => (pair.Key, pair.Value))))
                    return "Notification generated source contains unowned edits. Restore the generated source through the editor before applying headlessly.";
                var catalog = AssetDatabase.LoadAssetAtPath<NotificationSettings>(Catalog);
                if ((File.Exists(Catalog) || File.Exists(Catalog + ".meta") || Directory.Exists(Catalog)) && (catalog == null || catalog.hash != baseline.Hash))
                    return "Notification runtime catalog does not match the applied declaration. Restore the catalog through the editor before applying headlessly.";
                return null;
            }
            var details = new List<string>();
            if (renames.Length > 0) details.Add("renames: " + string.Join(", ", renames));
            if (removals.Length > 0) details.Add("removed types: " + string.Join(", ", removals));
            return "Notification catalog members changed (" + string.Join("; ", details) + "). Use the production refactor workflow in Project Settings > RiseOn > Notification before regenerating code.";
        }
        private static Dictionary<string, string> Previous() { return !File.Exists(Input) ? new() : File.ReadAllLines(Input).Select(x => x.Split('|')).Where(x => x.Length is 3 && x[0] is "T").ToDictionary(x => x[1], x => x[2]); }
        internal static string[] Usages(NotificationProjectSettings settings, NotificationDefinition definition) {
            var found = new List<string>();
            foreach (var rule in settings.data.rules.Where(x => x.type == definition)) found.Add("Rule " + rule.id);
            var old = Previous();
            if (old.TryGetValue(definition.guid, out var key)) {
                var plan = CodeRename.Preview(OutputType(settings), new[] { (key, "__DeletedNotification" + definition.guid) }); found.AddRange(plan.Paths);
            }
            foreach (var path in AssetFindUtility.Paths("t:Object").Where(x => x.StartsWith("Assets/", StringComparison.Ordinal) && !x.EndsWith(".cs", StringComparison.Ordinal) && x is not NotificationProjectSettings.Path && x is not Catalog && !x.StartsWith(NotificationProjectSettings.Folder + "/Editor/Definitions/", StringComparison.Ordinal))) {
                if (AssetDatabase.GetDependencies(path, false).Contains(AssetDatabase.GetAssetPath(definition))) found.Add(path);
            }
            return found.Distinct().ToArray();
        }
        internal static void Apply(NotificationProjectSettings settings) {
            var issues = NotificationValidator.Issues(settings, false); if (issues.Length > 0) throw new InvalidOperationException(string.Join("\n", issues));
            if (IsApplied(settings)) return;
            if (Renames(settings).Count > 0 && (!File.Exists(Refactored) || File.ReadAllText(Refactored) != Hash(settings))) throw new InvalidOperationException("Preview renames, then Refactor before Apply.");
            var old = Previous(); var current = new HashSet<string>(settings.data.definitions.Select(x => x.guid));
            foreach (var deleted in old.Where(x => !current.Contains(x.Key))) {
                var plan = CodeRename.Preview(OutputType(settings), new[] { (deleted.Value, "__DeletedNotification" + deleted.Key) });
                if (plan.Paths.Count > 0) throw new InvalidOperationException("Deleted type still has callers: " + string.Join(", ", plan.Paths));
                if (settings.data.rules.Any(x => x.type != null && x.type.guid == deleted.Key)) throw new InvalidOperationException("Deleted type still has rule bindings.");
            }
            string previousOutput = null;
            if (File.Exists(Input)) {
                var rows = File.ReadAllLines(Input).Select(x => x.Split('|')).ToArray();
                previousOutput = Value(rows, "O");
                if (previousOutput != null && previousOutput != OutputPath(settings)) {
                    var expected = Generation.NotificationCode.Build(Value(rows, "N"), Value(rows, "H"), rows.Where(x => x.Length is 3 && x[0] is "T").Select(x => (x[1], x[2])));
                    if (!previousOutput.StartsWith("Assets/", StringComparison.Ordinal) || !previousOutput.EndsWith(".cs", StringComparison.Ordinal) || !File.Exists(previousOutput) || File.ReadAllText(previousOutput).Replace("\r\n", "\n") != expected) throw new InvalidOperationException("Restore the last applied generated output before moving its assembly: " + previousOutput);
                }
            }
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Catalog)); AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<NotificationSettings>(Catalog);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<NotificationSettings>(); AssetDatabase.CreateAsset(catalog, Catalog); }
            Undo.RecordObject(catalog, "Apply Notification catalog");
            EditorUtility.CopySerialized(settings.data, catalog);
            var existing = AssetDatabase.LoadAllAssetsAtPath(Catalog).OfType<NotificationDefinition>().ToDictionary(x => x.guid);
            catalog.definitions = settings.data.definitions.OrderBy(x => x.guid, StringComparer.Ordinal).Select(source => {
                if (!existing.TryGetValue(source.guid, out var target)) { target = ScriptableObject.CreateInstance<NotificationDefinition>(); AssetDatabase.AddObjectToAsset(target, catalog); }
                if (EditorJsonUtility.ToJson(target) != EditorJsonUtility.ToJson(source)) { Undo.RecordObject(target, "Apply notification definition"); EditorUtility.CopySerialized(source, target); target.name = source.key; EditorUtility.SetDirty(target); }
                return target;
            }).ToList();
            foreach (var rule in catalog.rules) rule.type = catalog.definitions.Single(x => x.guid == rule.type.guid);
            foreach (var removed in existing.Values.Where(x => !current.Contains(x.guid))) Undo.DestroyObjectImmediate(removed);
            catalog.hash = Hash(settings); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
            var output = OutputPath(settings); Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            const string assemblyReference = AssemblyReference;
            if (settings.outputAssembly is "Assembly-CSharp") {
                if (File.Exists(assemblyReference) && !AssetDatabase.DeleteAsset(assemblyReference)) throw new IOException("Could not remove Notification assembly reference.");
            } else {
                var reference = AssemblyReferenceContent(settings);
                if (!File.Exists(assemblyReference) || File.ReadAllText(assemblyReference) != reference) File.WriteAllText(assemblyReference, reference, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(assemblyReference);
            }
            var code = BuildCode(settings).Replace("\n", "\r\n"); if (!File.Exists(output) || File.ReadAllText(output) != code) File.WriteAllText(output, code, new UTF8Encoding(true));
            if (previousOutput != null && previousOutput != output && !AssetDatabase.DeleteAsset(previousOutput)) throw new IOException("Could not remove the previous Notification generated output: " + previousOutput);
            var input = BuildInput(settings); if (!File.Exists(Input) || File.ReadAllText(Input) != input) File.WriteAllText(Input, input, new UTF8Encoding(false));
            var snapshot = new Saved { project = EditorJsonUtility.ToJson(settings), data = EditorJsonUtility.ToJson(settings.data), definitions = settings.data.definitions.Select(x => new SavedDefinition { guid = x.guid, json = EditorJsonUtility.ToJson(x) }).ToArray() };
            Directory.CreateDirectory("UserSettings"); File.WriteAllText(Snapshot, JsonUtility.ToJson(snapshot));
            if (File.Exists(Refactored)) File.Delete(Refactored);
            AssetDatabase.ImportAsset(output); AssetDatabase.ImportAsset(Input); CompilationPipeline.RequestScriptCompilation();
            static string Value(string[][] rows, string key) { return rows.SingleOrDefault(x => x.Length is 2 && x[0] == key)?[1]; }
        }
        internal static void Revert(NotificationProjectSettings settings) {
            if (!File.Exists(Snapshot)) throw new InvalidOperationException("No matching local Apply snapshot.");
            var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(Snapshot));
            Undo.RecordObjects(new UnityEngine.Object[] { settings, settings.data }.Concat(settings.data.definitions.Cast<UnityEngine.Object>()).ToArray(), "Revert Notification authoring");
            EditorJsonUtility.FromJsonOverwrite(saved.project, settings); EditorJsonUtility.FromJsonOverwrite(saved.data, settings.data);
            foreach (var item in saved.definitions) {
                var definition = AssetDatabase.LoadAssetAtPath<NotificationDefinition>(AssetDatabase.GUIDToAssetPath(item.guid)) ?? throw new InvalidOperationException("Restore missing definition asset/meta: " + item.guid);
                EditorJsonUtility.FromJsonOverwrite(item.json, definition); EditorUtility.SetDirty(definition); DeferredSave.Request(definition);
            }
            EditorUtility.SetDirty(settings); EditorUtility.SetDirty(settings.data); DeferredSave.Request(settings); DeferredSave.Request(settings.data);
        }
    }
}