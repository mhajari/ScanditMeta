using System;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Voice
{
    /// <summary>
    /// A source of voice events. The session listens to all registered inputs at once
    /// (on the headset: Picovoice; in the editor: the simulator window as well).
    /// </summary>
    public interface IVoiceInput : IDisposable
    {
        string Name { get; }

        /// <summary>True once the engine is loaded and listening.</summary>
        bool IsListening { get; }

        /// <summary>
        /// Plain-language status for the panel and log, such as a missing key. Starts with "Loading" while a
        /// model is still loading, so the app waits for it before announcing whether voice works.
        /// </summary>
        string Status { get; }

        event Action WakeWordDetected;
        event Action<VoiceCommand> CommandRecognized;

        /// <summary>Speech was heard where a command was expected, but it matched none.</summary>
        event Action NotUnderstood;

        /// <summary>The text of every utterance (speech-to-text engines only), for the panel.</summary>
        event Action<string> TranscriptHeard;

        /// <summary>"Hey Scandit, I need something gluten-free under 3 euros" (speech-to-text engines only).</summary>
        event Action<Core.Shopping.ShoppingRequest> SearchRequested;

        /// <summary>"Hey Scandit, clear".</summary>
        event Action SearchCleared;

        /// <summary>Called once with the shared microphone. Inputs that don't need audio can ignore it.</summary>
        void Begin(Audio.MicrophoneFrameSource microphone);

        /// <summary>true: also accept commands without the wake word (while waiting for confirm/cancel).</summary>
        void SetOpenListening(bool open);
    }
}
