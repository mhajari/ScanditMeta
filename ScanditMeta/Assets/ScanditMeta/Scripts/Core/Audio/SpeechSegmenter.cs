using System;
using System.Collections.Generic;

namespace ScanditMeta.Core.Audio
{
    /// <summary>
    /// Energy-based voice activity detection: turns the continuous 16 kHz microphone stream into separate
    /// utterances, so a speech recogniser only runs when someone actually spoke.
    /// It follows the room's background level (noise floor) and treats frames clearly above it as speech.
    /// An utterance starts after a few speech frames (keeping a little audio from just before, so the
    /// first syllable isn't cut), ends after a short silence, and is cut at a maximum length.
    /// </summary>
    public sealed class SpeechSegmenter
    {
        public sealed class Settings
        {
            public int SampleRate = 16000;

            /// <summary>Speech must be this many dB above the noise floor.</summary>
            public double SpeechAboveFloorDb = 12;

            /// <summary>Anything quieter than this is never speech, however quiet the room.</summary>
            public double MinSpeechDbfs = -50;

            /// <summary>Consecutive speech audio needed to start an utterance.</summary>
            public double StartAfterSeconds = 0.1;

            /// <summary>Silence that ends an utterance.</summary>
            public double EndAfterSilenceSeconds = 0.7;

            /// <summary>Audio kept from before the start, so the first syllable is included.</summary>
            public double PreRollSeconds = 0.3;

            /// <summary>Utterances shorter than this (clicks, coughs) are dropped.</summary>
            public double MinUtteranceSeconds = 0.35;

            /// <summary>Longer speech is cut here and delivered, so a recogniser never waits forever.</summary>
            public double MaxUtteranceSeconds = 8;

            /// <summary>How fast the noise floor follows a quieter or louder room (0..1 per frame).</summary>
            public double FloorAdaptRate = 0.05;
        }

        private readonly Settings _settings;
        private readonly Queue<short[]> _preRoll = new Queue<short[]>();
        private readonly List<short[]> _utterance = new List<short[]>();
        private int _preRollSamples;
        private int _utteranceSamples;
        private int _speechSamples;
        private int _speechRunSamples;
        private int _silenceRunSamples;
        private bool _inUtterance;
        private double _noiseFloorDb = double.NaN;

        public SpeechSegmenter(Settings settings = null)
        {
            _settings = settings ?? new Settings();
        }

        /// <summary>A finished utterance: all its samples at <see cref="Settings.SampleRate"/>.</summary>
        public event Action<short[]> UtteranceReady;

        public bool IsInUtterance => _inUtterance;

        /// <summary>Current estimate of the background level, in dBFS.</summary>
        public double NoiseFloorDb => _noiseFloorDb;

        public void Push(short[] frame)
        {
            if (frame == null || frame.Length == 0)
            {
                return;
            }

            var level = LevelDbfs(frame);
            if (double.IsNaN(_noiseFloorDb))
            {
                _noiseFloorDb = level;
            }

            var isSpeech = level >= _settings.MinSpeechDbfs && level >= _noiseFloorDb + _settings.SpeechAboveFloorDb;

            // Learn the floor from non-speech only, so talking doesn't raise it.
            if (!isSpeech)
            {
                _noiseFloorDb += (level - _noiseFloorDb) * _settings.FloorAdaptRate;
            }

            if (!_inUtterance)
            {
                KeepPreRoll(frame);
                _speechRunSamples = isSpeech ? _speechRunSamples + frame.Length : 0;
                if (_speechRunSamples >= Samples(_settings.StartAfterSeconds))
                {
                    StartUtterance();
                }

                return;
            }

            _utterance.Add(frame);
            _utteranceSamples += frame.Length;
            _silenceRunSamples = isSpeech ? 0 : _silenceRunSamples + frame.Length;
            if (isSpeech)
            {
                _speechSamples += frame.Length;
            }

            if (_silenceRunSamples >= Samples(_settings.EndAfterSilenceSeconds)
                || _utteranceSamples >= Samples(_settings.MaxUtteranceSeconds))
            {
                FinishUtterance();
            }
        }

        /// <summary>Forget any partial utterance (e.g. while the app is paused).</summary>
        public void Reset()
        {
            _preRoll.Clear();
            _preRollSamples = 0;
            _utterance.Clear();
            _utteranceSamples = 0;
            _speechSamples = 0;
            _speechRunSamples = 0;
            _silenceRunSamples = 0;
            _inUtterance = false;
        }

        /// <summary>Root-mean-square level of a 16-bit frame, in dB relative to full scale (silence is -120).</summary>
        public static double LevelDbfs(short[] frame)
        {
            double sum = 0;
            foreach (var s in frame)
            {
                double v = s / 32768.0;
                sum += v * v;
            }

            var rms = Math.Sqrt(sum / frame.Length);
            return rms <= 1e-6 ? -120 : 20 * Math.Log10(rms);
        }

        private void KeepPreRoll(short[] frame)
        {
            _preRoll.Enqueue(frame);
            _preRollSamples += frame.Length;
            var keep = Samples(_settings.PreRollSeconds) + Samples(_settings.StartAfterSeconds);
            while (_preRoll.Count > 1 && _preRollSamples - _preRoll.Peek().Length >= keep)
            {
                _preRollSamples -= _preRoll.Dequeue().Length;
            }
        }

        private void StartUtterance()
        {
            _inUtterance = true;
            _utterance.Clear();
            _utterance.AddRange(_preRoll);
            _utteranceSamples = _preRollSamples;
            _speechSamples = _speechRunSamples;
            _preRoll.Clear();
            _preRollSamples = 0;
            _silenceRunSamples = 0;
        }

        private void FinishUtterance()
        {
            var total = _utteranceSamples;
            var speech = _speechSamples;
            var frames = new List<short[]>(_utterance);
            Reset();

            // Only speech counts towards the minimum (not pre-roll or trailing silence): a click is not speech.
            if (speech < Samples(_settings.MinUtteranceSeconds))
            {
                return;
            }

            var samples = new short[total];
            var offset = 0;
            foreach (var f in frames)
            {
                Array.Copy(f, 0, samples, offset, f.Length);
                offset += f.Length;
            }

            UtteranceReady?.Invoke(samples);
        }

        private int Samples(double seconds)
        {
            return (int)Math.Round(seconds * _settings.SampleRate);
        }
    }
}
