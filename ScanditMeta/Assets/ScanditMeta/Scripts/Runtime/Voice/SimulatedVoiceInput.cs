using UnityEngine;

namespace ScanditMeta.Voice
{
    /// <summary>
    /// Development stand-in for speech, driven from the editor window
    /// (Window > ScanditMeta > Voice Simulator) by typing what you would say.
    /// Not used as an input method on the headset.
    /// </summary>
    public sealed class SimulatedVoiceInput : TranscriptVoiceInput
    {
        public override string Name => "Simulator";
        public override bool IsListening => true;
        public override string Status => "Simulator ready (type phrases in Window > ScanditMeta > Voice Simulator).";

        public override void Begin(Audio.MicrophoneFrameSource microphone)
        {
        }

        /// <summary>Treat <paramref name="phrase"/> as if it had been spoken.</summary>
        public void Say(string phrase)
        {
            Debug.Log("[ScanditMeta] Simulated speech: \"" + phrase + "\"");
            Dispatch(phrase);
        }

        public override void Dispose()
        {
        }
    }
}
