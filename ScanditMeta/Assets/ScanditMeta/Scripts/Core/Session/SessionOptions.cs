namespace ScanditMeta.Core.Session
{
    public sealed class SessionOptions
    {
        /// <summary>Recording stops by itself after this long, so a forgotten session can't fill the headset.</summary>
        public float MaxRecordingSeconds { get; set; } = 60f;

        /// <summary>If nobody says confirm or cancel within this time, the recording is saved (never deleted).</summary>
        public float ReviewTimeoutSeconds { get; set; } = 20f;
    }
}
