using System.Collections.Generic;

namespace ScanditMeta.Core.Scanning
{
    /// <summary>
    /// Scandit MatrixScan reports every barcode in view on every camera frame (about 30 a second).
    /// This decides which of them are new for the current session, so each code is reported once
    /// however long it stays in view, and re-reported only after <see cref="Reset"/> (a new session).
    /// </summary>
    public sealed class TrackedCodes
    {
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly List<string> _inOrder = new List<string>();

        /// <summary>Every code seen since the last reset, in the order first seen.</summary>
        public IReadOnlyList<string> Seen => _inOrder;

        /// <summary>
        /// Takes the codes tracked in one frame and returns those never seen before this session,
        /// in frame order. Blank entries are ignored and surrounding whitespace is trimmed.
        /// </summary>
        public IReadOnlyList<string> Observe(IEnumerable<string> codesInFrame)
        {
            var fresh = new List<string>();
            if (codesInFrame == null)
            {
                return fresh;
            }

            foreach (var raw in codesInFrame)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                var code = raw.Trim();
                if (_seen.Add(code))
                {
                    _inOrder.Add(code);
                    fresh.Add(code);
                }
            }

            return fresh;
        }

        public void Reset()
        {
            _seen.Clear();
            _inOrder.Clear();
        }
    }
}
