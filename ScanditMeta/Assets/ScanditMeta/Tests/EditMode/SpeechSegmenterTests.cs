using System;
using System.Collections.Generic;
using NUnit.Framework;
using ScanditMeta.Core.Audio;

namespace ScanditMeta.Tests
{
    public class SpeechSegmenterTests
    {
        private const int Rate = 16000;
        private const int FrameLength = 512; // 32 ms

        private static short[] Tone(double amplitude, int length = FrameLength)
        {
            var frame = new short[length];
            for (var i = 0; i < length; i++)
            {
                frame[i] = (short)(amplitude * 32767 * Math.Sin(2 * Math.PI * 220 * i / Rate));
            }

            return frame;
        }

        private static short[] Quiet() => Tone(0.001);  // about -63 dBFS, room noise
        private static short[] Loud() => Tone(0.2);     // about -17 dBFS, speech

        private static List<short[]> Run(SpeechSegmenter segmenter, double quietSeconds, double speechSeconds, double trailingQuietSeconds)
        {
            var utterances = new List<short[]>();
            segmenter.UtteranceReady += u => utterances.Add(u);
            Feed(segmenter, Quiet, quietSeconds);
            Feed(segmenter, Loud, speechSeconds);
            Feed(segmenter, Quiet, trailingQuietSeconds);
            return utterances;
        }

        private static void Feed(SpeechSegmenter segmenter, Func<short[]> frame, double seconds)
        {
            var frames = (int)Math.Ceiling(seconds * Rate / FrameLength);
            for (var i = 0; i < frames; i++)
            {
                segmenter.Push(frame());
            }
        }

        [Test]
        public void SilenceAloneProducesNothing()
        {
            var segmenter = new SpeechSegmenter();
            var utterances = Run(segmenter, 3, 0, 0);
            Assert.IsEmpty(utterances);
            Assert.IsFalse(segmenter.IsInUtterance);
        }

        [Test]
        public void SpeechFollowedBySilenceIsOneUtterance()
        {
            var utterances = Run(new SpeechSegmenter(), 1, 1.0, 1.0);
            Assert.AreEqual(1, utterances.Count);

            // About 1 s of speech plus pre-roll and the end-of-speech silence.
            var seconds = utterances[0].Length / (double)Rate;
            Assert.That(seconds, Is.InRange(1.5, 2.3));
        }

        [Test]
        public void UtteranceIsNotDeliveredWhileStillSpeaking()
        {
            var utterances = Run(new SpeechSegmenter(), 1, 2.0, 0.2);
            Assert.IsEmpty(utterances);
        }

        [Test]
        public void ShortClickIsDropped()
        {
            var utterances = Run(new SpeechSegmenter(), 1, 0.15, 1.0);
            Assert.AreEqual(0, utterances.Count);
        }

        [Test]
        public void LongSpeechIsCutAtTheMaximum()
        {
            var settings = new SpeechSegmenter.Settings { MaxUtteranceSeconds = 3 };
            var utterances = Run(new SpeechSegmenter(settings), 1, 7, 1);
            Assert.That(utterances.Count, Is.GreaterThanOrEqualTo(2));
            foreach (var u in utterances)
            {
                Assert.That(u.Length / (double)Rate, Is.LessThanOrEqualTo(3.1));
            }
        }

        [Test]
        public void TwoPhrasesWithAPauseAreTwoUtterances()
        {
            var segmenter = new SpeechSegmenter();
            var utterances = new List<short[]>();
            segmenter.UtteranceReady += u => utterances.Add(u);
            Feed(segmenter, Quiet, 1);
            Feed(segmenter, Loud, 0.8);
            Feed(segmenter, Quiet, 1);
            Feed(segmenter, Loud, 0.8);
            Feed(segmenter, Quiet, 1);
            Assert.AreEqual(2, utterances.Count);
        }

        [Test]
        public void PreRollKeepsAudioFromBeforeTheStart()
        {
            var utterances = Run(new SpeechSegmenter(), 1, 1.0, 1.0);
            var first = new short[FrameLength];
            Array.Copy(utterances[0], first, FrameLength);
            Assert.That(SpeechSegmenter.LevelDbfs(first), Is.LessThan(-40), "the utterance should begin with the quiet audio before the speech");
        }

        [Test]
        public void LoudRoomRaisesTheFloor()
        {
            var segmenter = new SpeechSegmenter();
            var utterances = new List<short[]>();
            segmenter.UtteranceReady += u => utterances.Add(u);

            // A steady hum at -35 dBFS is background, not speech; speech must stand out from it.
            Feed(segmenter, () => Tone(0.025), 4);
            Assert.IsFalse(segmenter.IsInUtterance);
            Assert.That(segmenter.NoiseFloorDb, Is.GreaterThan(-40));
            Feed(segmenter, Loud, 1);
            Feed(segmenter, () => Tone(0.025), 1);
            Assert.AreEqual(1, utterances.Count);
        }

        [Test]
        public void ResetForgetsAPartialUtterance()
        {
            var segmenter = new SpeechSegmenter();
            var utterances = new List<short[]>();
            segmenter.UtteranceReady += u => utterances.Add(u);
            Feed(segmenter, Quiet, 1);
            Feed(segmenter, Loud, 1);
            segmenter.Reset();
            Feed(segmenter, Quiet, 1);
            Assert.IsEmpty(utterances);
        }

        [Test]
        public void LevelOfSilenceIsVeryLow()
        {
            Assert.AreEqual(-120, SpeechSegmenter.LevelDbfs(new short[FrameLength]));
            Assert.That(SpeechSegmenter.LevelDbfs(Loud()), Is.InRange(-20, -15));
        }
    }
}
