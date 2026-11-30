using System;

namespace ScanditMeta.Core.Audio
{
    /// <summary>
    /// Turns microphone samples (float -1..1, any sample rate) into fixed-size 16-bit frames at the
    /// target rate, which is what wake word and command engines expect (Picovoice: 512 samples at 16 kHz).
    /// Uses linear resampling, which is fine for speech.
    /// </summary>
    public sealed class FrameChunker
    {
        private readonly int _inputRate;
        private readonly int _targetRate;
        private readonly int _frameLength;
        private readonly double _step;
        private short[] _frame;
        private int _filled;
        private double _position; // fractional read position into the current input stream
        private float _previous;
        private bool _hasPrevious;

        public FrameChunker(int inputRate, int targetRate, int frameLength)
        {
            if (inputRate <= 0) throw new ArgumentOutOfRangeException(nameof(inputRate));
            if (targetRate <= 0) throw new ArgumentOutOfRangeException(nameof(targetRate));
            if (frameLength <= 0) throw new ArgumentOutOfRangeException(nameof(frameLength));

            _inputRate = inputRate;
            _targetRate = targetRate;
            _frameLength = frameLength;
            _step = (double)inputRate / targetRate;
            _frame = new short[frameLength];
        }

        public int FrameLength => _frameLength;
        public int TargetRate => _targetRate;

        /// <summary>Raised for every completed frame. The array is new each time, so it can be kept.</summary>
        public event Action<short[]> FrameReady;

        public void Push(float[] samples, int count)
        {
            if (samples == null || count <= 0)
            {
                return;
            }

            count = Math.Min(count, samples.Length);

            if (_inputRate == _targetRate)
            {
                for (var i = 0; i < count; i++)
                {
                    Emit(samples[i]);
                }

                return;
            }

            // Position is measured from the start of this block; index -1 is the previous block's last sample.
            while (_position <= count - 1)
            {
                var i0 = (int)Math.Floor(_position);
                var frac = (float)(_position - i0);
                var a = i0 < 0 ? (_hasPrevious ? _previous : samples[0]) : samples[i0];
                var b = i0 + 1 < count ? samples[i0 + 1] : samples[count - 1];
                Emit(a + (b - a) * frac);
                _position += _step;
            }

            _previous = samples[count - 1];
            _hasPrevious = true;
            _position -= count;
        }

        public void Reset()
        {
            _filled = 0;
            _position = 0;
            _hasPrevious = false;
        }

        public static short ToPcm16(float sample)
        {
            if (sample >= 1f) return short.MaxValue;
            if (sample <= -1f) return -short.MaxValue;
            return (short)Math.Round(sample * short.MaxValue);
        }

        private void Emit(float sample)
        {
            _frame[_filled++] = ToPcm16(sample);
            if (_filled == _frameLength)
            {
                var done = _frame;
                _frame = new short[_frameLength];
                _filled = 0;
                FrameReady?.Invoke(done);
            }
        }
    }
}
