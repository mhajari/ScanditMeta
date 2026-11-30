using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using ScanditMeta.Core.Audio;
using ScanditMeta.Core.Session;

namespace ScanditMeta.Tests
{
    public class AudioTests
    {
        [Test]
        public void ChunkerSplitsIntoFixedFrames()
        {
            var frames = new List<short[]>();
            var chunker = new FrameChunker(16000, 16000, 4);
            chunker.FrameReady += frames.Add;

            chunker.Push(new[] { 0f, 0.5f, -0.5f, 1f, 2f, -2f }, 6);
            Assert.AreEqual(1, frames.Count);
            CollectionAssert.AreEqual(new short[] { 0, 16384, -16384, short.MaxValue }, frames[0]);

            chunker.Push(new[] { 0f, 0f }, 2);
            Assert.AreEqual(2, frames.Count);
            CollectionAssert.AreEqual(new short[] { short.MaxValue, -short.MaxValue, 0, 0 }, frames[1]);
        }

        [Test]
        public void ChunkerDownsamples48kTo16k()
        {
            var total = 0;
            var chunker = new FrameChunker(48000, 16000, 512);
            chunker.FrameReady += f => total += f.Length;

            // One second of 48 kHz audio in uneven blocks, as Unity's microphone delivers it.
            var rng = new Random(1);
            var remaining = 48000;
            while (remaining > 0)
            {
                var n = Math.Min(remaining, rng.Next(100, 2000));
                chunker.Push(new float[n], n);
                remaining -= n;
            }

            // 16000 samples out (+/- one for rounding), delivered as whole 512-sample frames.
            Assert.That(total, Is.InRange(16000 - 512, 16000));
            Assert.AreEqual(0, total % 512);
        }

        [Test]
        public void ChunkerInterpolatesWhenUpsampling()
        {
            var frames = new List<short[]>();
            var chunker = new FrameChunker(8000, 16000, 4);
            chunker.FrameReady += frames.Add;

            chunker.Push(new[] { 0f, 0.5f, 1f }, 3);
            Assert.AreEqual(1, frames.Count);
            CollectionAssert.AreEqual(new short[] { 0, 8192, 16384, 24575 }, frames[0]);
        }

        [Test]
        public void WavHeaderIsValid()
        {
            var samples = new short[] { 1, -1, 300 };
            var bytes = WavEncoder.Encode(samples, 16000);

            Assert.AreEqual(WavEncoder.HeaderSize + 6, bytes.Length);
            Assert.AreEqual("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual("WAVE", Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.AreEqual(36 + 6, BitConverter.ToInt32(bytes, 4));
            Assert.AreEqual(1, BitConverter.ToInt16(bytes, 20), "PCM");
            Assert.AreEqual(1, BitConverter.ToInt16(bytes, 22), "mono");
            Assert.AreEqual(16000, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(32000, BitConverter.ToInt32(bytes, 28), "byte rate");
            Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34), "bits");
            Assert.AreEqual(6, BitConverter.ToInt32(bytes, 40), "data size");
            Assert.AreEqual(300, BitConverter.ToInt16(bytes, 48));
        }

        [Test]
        public void DurationFromSamples()
        {
            Assert.AreEqual(2.5f, WavEncoder.DurationSeconds(40000, 16000), 1e-6);
            Assert.AreEqual(0f, WavEncoder.DurationSeconds(100, 0));
        }

        [Test]
        public void SessionRecordJson()
        {
            var started = new DateTime(2026, 11, 30, 15, 17, 0, DateTimeKind.Utc);
            var record = new SessionRecord(started, 12.5f, new[] { "4006381333931", "quote\"d" }, "session-20261130-151700.wav");

            Assert.AreEqual("session-20261130-151700", SessionRecord.FileStem(started));
            var json = record.ToJson();
            StringAssert.Contains("\"durationSeconds\": 12.5", json);
            StringAssert.Contains("\"scannedCodes\": [\"4006381333931\", \"quote\\\"d\"]", json);
            StringAssert.Contains("\"startedUtc\": \"2026-11-30T15:17:00.0000000Z\"", json);
        }
    }
}
