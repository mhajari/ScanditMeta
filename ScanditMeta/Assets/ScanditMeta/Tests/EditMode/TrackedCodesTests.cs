using NUnit.Framework;
using ScanditMeta.Core.Scanning;

namespace ScanditMeta.Tests
{
    public class TrackedCodesTests
    {
        [Test]
        public void FirstFrameReportsEveryCodeOnce()
        {
            var codes = new TrackedCodes();
            var fresh = codes.Observe(new[] { "2000000000015", "2000000000022", "2000000000015" });
            CollectionAssert.AreEqual(new[] { "2000000000015", "2000000000022" }, fresh);
        }

        [Test]
        public void CodeStillInViewIsNotReportedAgain()
        {
            var codes = new TrackedCodes();
            codes.Observe(new[] { "2000000000015" });
            var fresh = codes.Observe(new[] { "2000000000015", "2000000000039" });
            CollectionAssert.AreEqual(new[] { "2000000000039" }, fresh);
        }

        [Test]
        public void CodeThatLeavesAndComesBackIsNotReportedAgain()
        {
            var codes = new TrackedCodes();
            codes.Observe(new[] { "2000000000015" });
            codes.Observe(new string[0]);
            Assert.IsEmpty(codes.Observe(new[] { "2000000000015" }));
        }

        [Test]
        public void ResetStartsANewSession()
        {
            var codes = new TrackedCodes();
            codes.Observe(new[] { "2000000000015" });
            codes.Reset();
            Assert.IsEmpty(codes.Seen);
            CollectionAssert.AreEqual(new[] { "2000000000015" }, codes.Observe(new[] { "2000000000015" }));
        }

        [Test]
        public void BlankEntriesAreIgnoredAndWhitespaceTrimmed()
        {
            var codes = new TrackedCodes();
            var fresh = codes.Observe(new[] { "", null, "   ", " 2000000000015 " });
            CollectionAssert.AreEqual(new[] { "2000000000015" }, fresh);
            Assert.IsEmpty(codes.Observe(new[] { "2000000000015" }));
        }

        [Test]
        public void SeenKeepsFirstSeenOrder()
        {
            var codes = new TrackedCodes();
            codes.Observe(new[] { "b", "a" });
            codes.Observe(new[] { "c", "a" });
            CollectionAssert.AreEqual(new[] { "b", "a", "c" }, codes.Seen);
        }

        [Test]
        public void NullFrameIsEmpty()
        {
            Assert.IsEmpty(new TrackedCodes().Observe(null));
        }
    }
}
