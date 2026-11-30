using NUnit.Framework;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Tests
{
    public class UtteranceInterpreterTests
    {
        [Test]
        public void WakeWordAloneStartsASession()
        {
            var meaning = UtteranceInterpreter.Interpret(" Hey Scandit.", false);
            Assert.IsTrue(meaning.WakeWord);
            Assert.IsNull(meaning.Command);
            Assert.IsFalse(meaning.IsIgnored);
        }

        [Test]
        public void WakeWordWithCommandInOneUtterance()
        {
            var meaning = UtteranceInterpreter.Interpret("Hey, Scandit, stop.", false);
            Assert.IsTrue(meaning.WakeWord);
            Assert.AreEqual(VoiceCommand.StopScanning, meaning.Command);
        }

        [Test]
        public void SpeechWithoutWakeWordIsIgnoredNormally()
        {
            var meaning = UtteranceInterpreter.Interpret("Can you pass me the milk?", false);
            Assert.IsTrue(meaning.IsIgnored);
            Assert.AreEqual("Can you pass me the milk?", meaning.Text);
        }

        [Test]
        public void BareCommandCountsWhileWaitingForAnAnswer()
        {
            var meaning = UtteranceInterpreter.Interpret("Confirm.", true);
            Assert.IsFalse(meaning.WakeWord);
            Assert.AreEqual(VoiceCommand.Confirm, meaning.Command);
        }

        [Test]
        public void UnknownSpeechWhileWaitingIsNotUnderstood()
        {
            var meaning = UtteranceInterpreter.Interpret("What a nice day.", true);
            Assert.IsTrue(meaning.NotUnderstood);
        }

        [TestCase("[BLANK_AUDIO]")]
        [TestCase(" (music) ")]
        [TestCase("*coughs*")]
        [TestCase("")]
        [TestCase(null)]
        public void NoiseIsIgnoredEvenWhileWaiting(string transcript)
        {
            var meaning = UtteranceInterpreter.Interpret(transcript, true);
            Assert.IsTrue(meaning.IsIgnored);
            Assert.AreEqual("", meaning.Text);
        }

        [Test]
        public void MarkersAreRemovedAroundRealWords()
        {
            Assert.AreEqual("Hey Scandit stop", UtteranceInterpreter.Clean("[BLANK_AUDIO] Hey Scandit  (static) stop"));
        }
    }
}
