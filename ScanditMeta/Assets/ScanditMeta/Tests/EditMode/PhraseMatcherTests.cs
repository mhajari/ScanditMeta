using NUnit.Framework;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Tests
{
    public class PhraseMatcherTests
    {
        [TestCase("Hey Scandit")]
        [TestCase("hey, scandit!")]
        [TestCase("Hey scan it")]
        [TestCase("ok Scandit")]
        public void WakeWordAlone(string said)
        {
            var match = PhraseMatcher.Match(said);
            Assert.IsTrue(match.HasWakeWord);
            Assert.IsNull(match.Command);
        }

        [TestCase("Hey Scandit, stop", VoiceCommand.StopScanning)]
        [TestCase("hey scandit stop scanning please", VoiceCommand.StopScanning)]
        [TestCase("Hey Scandit, I'm done", VoiceCommand.StopScanning)]
        [TestCase("hey scandit start recording", VoiceCommand.StartScanning)]
        [TestCase("Hey Scandit what can I say", VoiceCommand.Help)]
        [TestCase("hey scandit say that again", VoiceCommand.Repeat)]
        public void WakeWordWithCommand(string said, VoiceCommand expected)
        {
            var match = PhraseMatcher.Match(said);
            Assert.IsTrue(match.HasWakeWord);
            Assert.AreEqual(expected, match.Command);
        }

        [TestCase("confirm", VoiceCommand.Confirm)]
        [TestCase("Yes, save it.", VoiceCommand.Confirm)]
        [TestCase("cancel", VoiceCommand.Cancel)]
        [TestCase("throw it away", VoiceCommand.Cancel)]
        [TestCase("repeat", VoiceCommand.Repeat)]
        public void CommandWithoutWakeWord(string said, VoiceCommand expected)
        {
            var match = PhraseMatcher.Match(said);
            Assert.IsFalse(match.HasWakeWord);
            Assert.AreEqual(expected, match.Command);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("the weather is nice today")]
        [TestCase("I know a nostalgic story")] // "no" inside other words must not match
        public void NothingRecognised(string said)
        {
            Assert.IsTrue(PhraseMatcher.Match(said).IsEmpty);
        }

        [Test]
        public void LongerPhraseWinsAtSamePosition()
        {
            // "stop scanning" contains "scan" later on, but "stop scanning" starts first.
            Assert.AreEqual(VoiceCommand.StopScanning, PhraseMatcher.Match("stop scanning").Command);
        }

        [Test]
        public void NormalizeRemovesPunctuationAndCase()
        {
            Assert.AreEqual("hey scandit im done", PhraseMatcher.Normalize("  Hey,  SCANDIT — I'm done! "));
        }

        [Test]
        public void IntentsMapToCommands()
        {
            Assert.IsTrue(VoiceIntents.TryFromIntent("stopScanning", out var command));
            Assert.AreEqual(VoiceCommand.StopScanning, command);
            Assert.IsTrue(VoiceIntents.TryFromIntent("CONFIRM", out command));
            Assert.AreEqual(VoiceCommand.Confirm, command);
            Assert.IsFalse(VoiceIntents.TryFromIntent("orderPizza", out _));
            Assert.IsFalse(VoiceIntents.TryFromIntent(null, out _));
        }

        [Test]
        public void EveryCommandHasAnIntent()
        {
            foreach (VoiceCommand command in System.Enum.GetValues(typeof(VoiceCommand)))
            {
                var found = false;
                foreach (var intent in VoiceIntents.IntentNames)
                {
                    if (VoiceIntents.TryFromIntent(intent, out var mapped) && mapped == command)
                    {
                        found = true;
                    }
                }

                Assert.IsTrue(found, "No Rhino intent for " + command);
            }
        }
    }
}
