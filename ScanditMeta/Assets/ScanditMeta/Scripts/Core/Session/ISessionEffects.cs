namespace ScanditMeta.Core.Session
{
    /// <summary>
    /// What the session asks the outside world to do. Unity implements it (microphone, scanner, speech);
    /// tests implement it with a fake that records calls.
    /// </summary>
    public interface ISessionEffects
    {
        void StartRecording();
        void StopRecording();
        void SaveRecording();
        void DiscardRecording();

        /// <summary>Speak and show a message.</summary>
        void Say(string text);

        void PlayCue(Cue cue);

        /// <summary>true: accept commands without "Hey Scandit" (used while waiting for confirm/cancel).</summary>
        void SetOpenListening(bool open);
    }
}
