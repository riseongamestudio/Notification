using System;
using NUnit.Framework;
using RiseOn.Notification.Editor;

namespace RiseOn.Notification.Tests {
    public sealed class NotificationHeadlessInputTests {
        internal static string Declaration(string types = "T|0123456789abcdef0123456789abcdef|Reminder") => "V|1\nH|" + new string('a', 64) + "\nA|Assembly-CSharp\nN|Game\nO|" + NotificationCompiler.GeneratedOutput + "\n" + types;
        [Test] public void CompleteDeclarationKeepsItsOwnershipHeadersAndMembers() {
            var parsed = NotificationHeadlessInput.Parse(Declaration());
            Assert.That(parsed.Hash, Is.EqualTo(new string('a', 64))); Assert.That(parsed.Assembly, Is.EqualTo("Assembly-CSharp")); Assert.That(parsed.Namespace, Is.EqualTo("Game"));
            Assert.That(parsed.Types["0123456789abcdef0123456789abcdef"], Is.EqualTo("Reminder"));
        }
        [TestCase("version")] [TestCase("hash")] [TestCase("missing")] [TestCase("duplicate")] [TestCase("unknown")]
        [TestCase("assembly")] [TestCase("namespace")] [TestCase("output")] [TestCase("blank")]
        public void MalformedHeadersFailClosed(string edit) {
            var input = Declaration();
            if (edit == "version") input = input.Replace("V|1", "V|2");
            if (edit == "hash") input = input.Replace(new string('a', 64), "short");
            if (edit == "missing") input = input.Replace("A|Assembly-CSharp\n", "");
            if (edit == "duplicate") input += "\nH|" + new string('a', 64);
            if (edit == "unknown") input += "\nX|unknown";
            if (edit == "assembly") input = input.Replace("A|Assembly-CSharp", "A|../../Other");
            if (edit == "namespace") input = input.Replace("N|Game", "N|class");
            if (edit == "output") input = input.Replace(NotificationCompiler.GeneratedOutput, "Assets/Other.cs");
            if (edit == "blank") input += "\n\n";
            Assert.Throws<InvalidOperationException>(() => NotificationHeadlessInput.Parse(input));
        }
        [TestCase("T|not-guid|Reminder")]
        [TestCase("T|0123456789ABCDEF0123456789ABCDEF|Reminder")]
        [TestCase("T|0123456789abcdef0123456789abcdef|class")]
        [TestCase("T|0123456789abcdef0123456789abcdef|Notification")]
        [TestCase("T|0123456789abcdef0123456789abcdef|CatalogHash")]
        [TestCase("T|0123456789abcdef0123456789abcdef|Reminder|extra")]
        [TestCase("T|0123456789abcdef0123456789abcdef|Reminder\nT|0123456789abcdef0123456789abcdef|Other")]
        [TestCase("T|0123456789abcdef0123456789abcdef|Reminder\nT|fedcba9876543210fedcba9876543210|Reminder")]
        public void MalformedOrDuplicateTypesFailClosed(string rows) => Assert.Throws<InvalidOperationException>(() => NotificationHeadlessInput.Parse(Declaration(rows)));
        [Test] public void EmptyCatalogAndWindowsLineEndingsRemainValid() {
            Assert.That(NotificationHeadlessInput.Parse(Declaration("").Replace("\n", "\r\n")).Types, Is.Empty);
        }
    }
}