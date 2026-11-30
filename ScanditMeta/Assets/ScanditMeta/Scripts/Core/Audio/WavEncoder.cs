using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ScanditMeta.Core.Audio
{
    /// <summary>Writes 16-bit mono PCM as a standard .wav file (playable anywhere).</summary>
    public static class WavEncoder
    {
        public const int HeaderSize = 44;

        public static byte[] Encode(IReadOnlyList<short> samples, int sampleRate)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));

            const short channels = 1;
            const short bitsPerSample = 16;
            var blockAlign = (short)(channels * bitsPerSample / 8);
            var dataSize = samples.Count * blockAlign;

            using (var stream = new MemoryStream(HeaderSize + dataSize))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);                          // fmt chunk size
                writer.Write((short)1);                    // PCM
                writer.Write(channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * blockAlign);     // byte rate
                writer.Write(blockAlign);
                writer.Write(bitsPerSample);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                for (var i = 0; i < samples.Count; i++)
                {
                    writer.Write(samples[i]); // BinaryWriter is little-endian, as WAV requires
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        public static float DurationSeconds(int sampleCount, int sampleRate)
        {
            return sampleRate <= 0 ? 0f : (float)sampleCount / sampleRate;
        }
    }
}
