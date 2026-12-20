using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RiseOn.Notification.Editor {
    /// <summary>The previously applied declaration is the ownership boundary for headless writes.</summary>
    internal sealed class NotificationHeadlessInput {
        internal string Hash, Assembly, Namespace, Output;
        internal readonly Dictionary<string, string> Types = new(StringComparer.Ordinal);

        internal static NotificationHeadlessInput Parse(string text) {
            const string malformed = "The existing Notification generated input is malformed. Repair it through the editor before applying headlessly.";
            var rows = (text ?? "").Replace("\r\n", "\n").Split('\n');
            if (rows.Length > 0 && rows[rows.Length - 1].Length == 0) rows = rows.Take(rows.Length - 1).ToArray();
            var headers = new[] { "V", "H", "A", "N", "O" };
            if (rows.Length < headers.Length) throw new InvalidOperationException(malformed);
            var values = new string[headers.Length];
            for (var i = 0; i < headers.Length; i++) {
                var parts = rows[i].Split('|');
                if (parts.Length != 2 || parts[0] != headers[i] || string.IsNullOrWhiteSpace(parts[1])) throw new InvalidOperationException(malformed);
                values[i] = parts[1];
            }
            if (values[0] != "1" || !Regex.IsMatch(values[1], "^[a-f0-9]{64}$") || !Regex.IsMatch(values[2], "^[A-Za-z_][A-Za-z0-9_.-]*$")
                || !NotificationValidator.Identifier(values[3], true) || values[4] != NotificationCompiler.GeneratedOutput) throw new InvalidOperationException(malformed);
            var result = new NotificationHeadlessInput { Hash = values[1], Assembly = values[2], Namespace = values[3], Output = values[4] };
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = headers.Length; i < rows.Length; i++) {
                var parts = rows[i].Split('|');
                if (parts.Length != 3 || parts[0] != "T" || !Guid.TryParseExact(parts[1], "N", out var guid) || parts[1] != guid.ToString("N") || !NotificationValidator.Identifier(parts[2], false)
                    || parts[2] is "Notification" or "CatalogHash" || !result.Types.TryAdd(parts[1], parts[2]) || !keys.Add(parts[2])) throw new InvalidOperationException(malformed);
            }
            return result;
        }
    }
}