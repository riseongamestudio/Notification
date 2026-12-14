using System;
using System.IO;
using NUnit.Framework;

namespace RiseOn.Notifications.Tests {
    public sealed class NotificationAtomicReplaceTests {
        sealed class ReplaceError : IOException {
            internal ReplaceError(uint code) { HResult = unchecked((int)code); }
        }

        [Test]
        public void TransientLedgerReplacementRetriesTheSamePathsUntilSuccess() {
            var attempts = 0;
            AtomicReplaceRetry.Run("ledger.json.tmp", "ledger.json", (source, destination) => {
                Assert.That(source, Is.EqualTo("ledger.json.tmp"));
                Assert.That(destination, Is.EqualTo("ledger.json"));
                if (++attempts < 3) throw new ReplaceError(0x80070497u);
            }, delayMilliseconds: 0);
            Assert.That(attempts, Is.EqualTo(3));
        }

        [Test]
        public void PersistentLedgerReplacementReturnsItsOriginalFailureAtTheBound() {
            var attempts = 0;
            var expected = new ReplaceError(0x80070497u);
            var failure = Assert.Throws<ReplaceError>(() => AtomicReplaceRetry.Run("ledger.json.tmp", "ledger.json", (source, destination) => {
                attempts++;
                throw expected;
            }, delayMilliseconds: 0));
            Assert.That(failure, Is.SameAs(expected));
            Assert.That(attempts, Is.EqualTo(3));
        }

        [Test]
        public void SharingViolationDoesNotRetryOrReportAStoredLedger() {
            var attempts = 0;
            var expected = new ReplaceError(0x80070020u);
            var failure = Assert.Throws<ReplaceError>(() => AtomicReplaceRetry.Run("ledger.json.tmp", "ledger.json", (source, destination) => {
                attempts++;
                throw expected;
            }, delayMilliseconds: 0));
            Assert.That(failure, Is.SameAs(expected));
            Assert.That(attempts, Is.EqualTo(1));
        }
    }
}