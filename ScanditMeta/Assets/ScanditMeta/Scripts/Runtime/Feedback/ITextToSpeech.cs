namespace ScanditMeta.Feedback
{
    public interface ITextToSpeech
    {
        bool IsReady { get; }
        string Status { get; }
        void Speak(string text);
        void Stop();
        void Shutdown();
    }
}
