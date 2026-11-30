using System.Collections.Generic;
using NUnit.Framework;
using ScanditMeta.Core.Session;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Tests
{
    public class VoiceSessionTests
    {
        private sealed class FakeEffects : ISessionEffects
        {
            public readonly List<string> Calls = new List<string>();
            public readonly List<string> Said = new List<string>();
            public bool OpenListening;

            public void StartRecording() => Calls.Add("start");
            public void StopRecording() => Calls.Add("stop");
            public void SaveRecording() => Calls.Add("save");
            public void DiscardRecording() => Calls.Add("discard");
            public void Say(string text) => Said.Add(text);
            public void PlayCue(Cue cue) { }
            public void SetOpenListening(bool open) => OpenListening = open;

            public string LastSaid => Said.Count == 0 ? null : Said[Said.Count - 1];
        }

        private FakeEffects _fx;
        private VoiceSession _session;

        [SetUp]
        public void SetUp()
        {
            _fx = new FakeEffects();
            _session = new VoiceSession(_fx, new SessionOptions { MaxRecordingSeconds = 60f, ReviewTimeoutSeconds = 20f });
        }

        [Test]
        public void WakeWordAloneStartsRecording()
        {
            _session.OnWakeWord();

            Assert.AreEqual(SessionState.Recording, _session.State);
            CollectionAssert.AreEqual(new[] { "start" }, _fx.Calls);
            Assert.AreEqual(VoicePrompts.RecordingStarted, _fx.LastSaid);
        }

        [Test]
        public void StopThenConfirmSaves()
        {
            _session.OnWakeWord();
            _session.Tick(12.2f);
            _session.OnBarcodeScanned("4006381333931");
            _session.OnWakeWord(); // "Hey Scandit, ..." while recording does not restart
            _session.OnCommand(VoiceCommand.StopScanning);

            Assert.AreEqual(SessionState.Reviewing, _session.State);
            Assert.IsTrue(_fx.OpenListening, "confirm/cancel must work without the wake word");
            StringAssert.Contains("12 seconds, 1 code scanned", _fx.LastSaid);

            _session.OnCommand(VoiceCommand.Confirm);

            Assert.AreEqual(SessionState.Idle, _session.State);
            Assert.IsFalse(_fx.OpenListening);
            CollectionAssert.AreEqual(new[] { "start", "stop", "save" }, _fx.Calls);
            Assert.AreEqual(VoicePrompts.Saved, _fx.LastSaid);
        }

        [Test]
        public void StopThenCancelDiscards()
        {
            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.StopScanning);
            _session.OnCommand(VoiceCommand.Cancel);

            Assert.AreEqual(SessionState.Idle, _session.State);
            CollectionAssert.AreEqual(new[] { "start", "stop", "discard" }, _fx.Calls);
        }

        [Test]
        public void CancelWhileRecordingAsksBeforeDeleting()
        {
            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.Cancel);

            Assert.AreEqual(SessionState.Reviewing, _session.State);
            CollectionAssert.DoesNotContain(_fx.Calls, "discard");
            Assert.AreEqual(VoicePrompts.CancelQuestion, _fx.LastSaid);

            _session.OnCommand(VoiceCommand.Cancel);
            CollectionAssert.Contains(_fx.Calls, "discard");
        }

        [Test]
        public void RecordingStopsAtTimeLimit()
        {
            _session.OnWakeWord();
            _session.Tick(59f);
            Assert.AreEqual(SessionState.Recording, _session.State);

            _session.Tick(1.5f);
            Assert.AreEqual(SessionState.Reviewing, _session.State);
            StringAssert.StartsWith(VoicePrompts.TimeLimit, _fx.LastSaid);
        }

        [Test]
        public void UnansweredReviewIsSavedNotDeleted()
        {
            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.StopScanning);
            _session.Tick(25f);

            Assert.AreEqual(SessionState.Idle, _session.State);
            CollectionAssert.Contains(_fx.Calls, "save");
            CollectionAssert.DoesNotContain(_fx.Calls, "discard");
            Assert.AreEqual(VoicePrompts.SavedAfterTimeout, _fx.LastSaid);
        }

        [Test]
        public void RepeatSaysLastMessageAgain()
        {
            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.StopScanning);
            var summary = _fx.LastSaid;

            _session.OnCommand(VoiceCommand.Repeat);
            Assert.AreEqual(summary, _fx.LastSaid);

            _session.OnCommand(VoiceCommand.Repeat);
            Assert.AreEqual(summary, _fx.LastSaid, "repeat must not replace the message it repeats");
        }

        [Test]
        public void RepeatBeforeAnythingWasSaid()
        {
            _session.OnCommand(VoiceCommand.Repeat);
            Assert.AreEqual(VoicePrompts.NothingToRepeat, _fx.LastSaid);
        }

        [Test]
        public void HelpDependsOnState()
        {
            _session.OnCommand(VoiceCommand.Help);
            Assert.AreEqual(VoicePrompts.Help(SessionState.Idle), _fx.LastSaid);

            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.Help);
            Assert.AreEqual(VoicePrompts.Help(SessionState.Recording), _fx.LastSaid);
        }

        [Test]
        public void StartCommandAlsoStartsRecording()
        {
            _session.OnCommand(VoiceCommand.StartScanning);
            Assert.AreEqual(SessionState.Recording, _session.State);
        }

        [Test]
        public void CommandsThatDoNotFitTheStateDoNothingHarmful()
        {
            _session.OnCommand(VoiceCommand.StopScanning);
            _session.OnCommand(VoiceCommand.Confirm);
            _session.OnCommand(VoiceCommand.Cancel);

            Assert.AreEqual(SessionState.Idle, _session.State);
            CollectionAssert.IsEmpty(_fx.Calls);
        }

        [Test]
        public void ScansOutsideRecordingAreIgnored()
        {
            _session.OnBarcodeScanned("123");
            _session.OnWakeWord();
            _session.OnBarcodeScanned("456");
            _session.OnBarcodeScanned("");

            CollectionAssert.AreEqual(new[] { "456" }, _session.ScannedCodes);
        }

        [Test]
        public void NotUnderstoodIsSilentWhileRecording()
        {
            _session.OnWakeWord();
            var saidBefore = _fx.Said.Count;
            _session.OnNotUnderstood();
            Assert.AreEqual(saidBefore, _fx.Said.Count);
        }

        [Test]
        public void NewSessionStartsClean()
        {
            _session.OnWakeWord();
            _session.OnBarcodeScanned("1");
            _session.Tick(5f);
            _session.OnCommand(VoiceCommand.StopScanning);
            _session.OnCommand(VoiceCommand.Confirm);
            _session.OnWakeWord();

            CollectionAssert.IsEmpty(_session.ScannedCodes);
            Assert.AreEqual(0f, _session.RecordingSeconds);
        }

        [Test]
        public void StateChangedEventFires()
        {
            var states = new List<SessionState>();
            _session.StateChanged += states.Add;

            _session.OnWakeWord();
            _session.OnCommand(VoiceCommand.StopScanning);
            _session.OnCommand(VoiceCommand.Confirm);

            CollectionAssert.AreEqual(new[] { SessionState.Recording, SessionState.Reviewing, SessionState.Idle }, states);
        }

        [TestCase(0.4f, 0, "Stopped after 0 seconds, no codes scanned.")]
        [TestCase(1f, 1, "Stopped after 1 second, 1 code scanned.")]
        [TestCase(30.6f, 4, "Stopped after 31 seconds, 4 codes scanned.")]
        public void SummaryWording(float seconds, int codes, string expected)
        {
            Assert.AreEqual(expected, VoicePrompts.Summary(seconds, codes));
        }
    }
}
