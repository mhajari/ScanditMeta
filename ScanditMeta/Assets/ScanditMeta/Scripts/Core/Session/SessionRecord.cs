using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScanditMeta.Core.Session
{
    /// <summary>What is saved next to each recording, as JSON (written by hand so Core needs no Unity).</summary>
    public sealed class SessionRecord
    {
        public SessionRecord(DateTime startedUtc, float durationSeconds, IEnumerable<string> scannedCodes, string audioFile)
        {
            StartedUtc = startedUtc;
            DurationSeconds = durationSeconds;
            ScannedCodes = new List<string>(scannedCodes ?? Array.Empty<string>());
            AudioFile = audioFile ?? string.Empty;
        }

        public DateTime StartedUtc { get; }
        public float DurationSeconds { get; }
        public IReadOnlyList<string> ScannedCodes { get; }
        public string AudioFile { get; }

        /// <summary>File name stem such as "session-20261130-151700".</summary>
        public static string FileStem(DateTime startedUtc)
        {
            return "session-" + startedUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        }

        public string ToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"startedUtc\": \"").Append(StartedUtc.ToString("o", CultureInfo.InvariantCulture)).Append("\",\n");
            sb.Append("  \"durationSeconds\": ").Append(DurationSeconds.ToString("0.###", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"audioFile\": \"").Append(Escape(AudioFile)).Append("\",\n");
            sb.Append("  \"scannedCodes\": [");
            for (var i = 0; i < ScannedCodes.Count; i++)
            {
                sb.Append(i == 0 ? "" : ", ").Append('"').Append(Escape(ScannedCodes[i])).Append('"');
            }

            sb.Append("]\n}\n");
            return sb.ToString();
        }

        private static string Escape(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            return sb.ToString();
        }
    }
}
