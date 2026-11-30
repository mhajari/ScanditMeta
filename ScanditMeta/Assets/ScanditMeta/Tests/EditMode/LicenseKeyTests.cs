using NUnit.Framework;
using ScanditMeta.Core;

namespace ScanditMeta.Tests
{
    public class LicenseKeyTests
    {
        private static readonly string ValidKey = new string('A', LicenseKey.MinimumLength);

        [Test]
        public void Missing_WhenNullOrBlank()
        {
            Assert.AreEqual(LicenseKeyStatus.Missing, LicenseKey.Validate(null));
            Assert.AreEqual(LicenseKeyStatus.Missing, LicenseKey.Validate("   \n"));
        }

        [Test]
        public void TooShort_WhenCutOff()
        {
            Assert.AreEqual(LicenseKeyStatus.TooShort, LicenseKey.Validate("AbC123"));
        }

        [Test]
        public void Ok_WithTrailingNewlineQuotesAndBom()
        {
            Assert.AreEqual(LicenseKeyStatus.Ok, LicenseKey.Validate("﻿\"" + ValidKey + "\"\r\n"));
            Assert.AreEqual(ValidKey, LicenseKey.Normalize("  " + ValidKey + "\n"));
        }

        [Test]
        public void ContainsWhitespace_WhenSplitOverLines()
        {
            var split = ValidKey.Substring(0, 30) + "\n" + ValidKey.Substring(30);
            Assert.AreEqual(LicenseKeyStatus.ContainsWhitespace, LicenseKey.Validate(split));
        }

        [Test]
        public void EveryStatusHasAMessage()
        {
            foreach (LicenseKeyStatus status in System.Enum.GetValues(typeof(LicenseKeyStatus)))
            {
                StringAssert.DoesNotContain("Unknown", LicenseKey.Describe(status));
            }
        }
    }
}
