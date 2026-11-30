namespace ScanditMeta.Core.Session
{
    public enum SessionState
    {
        /// <summary>Listening for "Hey Scandit". Nothing is recorded.</summary>
        Idle,

        /// <summary>Microphone audio is recorded and the scanner is on.</summary>
        Recording,

        /// <summary>Stopped; waiting for "confirm" or "cancel" (no wake word needed).</summary>
        Reviewing
    }

    /// <summary>Short sounds that tell the user what happened without words.</summary>
    public enum Cue
    {
        WakeHeard,
        RecordingStarted,
        RecordingStopped,
        Scanned,
        Saved,
        Discarded,
        NotUnderstood
    }
}
