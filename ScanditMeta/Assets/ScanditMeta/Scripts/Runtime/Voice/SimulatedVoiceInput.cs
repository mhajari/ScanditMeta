using System;
using ScanditMeta.Core.Voice;
using UnityEngine;

namespace ScanditMeta.Voice
{
    /// <summary>
    /// Development stand-in for speech, driven from the editor window
    /// (Window > ScanditMeta > Voice Simulator) by typing what you would say.
    /// Not used as an input method on the headset.
    /// </summary>
    public sealed class SimulatedVoiceInput : IVoiceInput
    {
        private bool _open;

        public string Name => "Simulator";
        public bool IsListening => true;
        public string Status => "Simulator ready (type phrases in Window > ScanditMeta > Voice Simulator).";

        public event Action WakeWordDetected;
        public event Action<VoiceCommand> CommandRecognized;
        public event Action NotUnderstood;

        public void Begin(Audio.MicrophoneFrameSource microphone)
        {
        }

        public void SetOpenListening(bool open)
        {
            _open = open;
        }

        /// <summary>Treat <paramref name="phrase"/> as if it had been spoken.</summary>
        public void Say(string phrase)
        {
            var match = PhraseMatcher.Match(phrase);
            Debug.Log("[ScanditMeta] Simulated speech: \"" + phrase + "\"");

            if (match.HasWakeWord)
            {
                WakeWordDetected?.Invoke();
                if (match.Command.HasValue)
                {
                    CommandRecognized?.Invoke(match.Command.Value);
                }

                return;
            }

            if (!_open)
            {
                Debug.Log("[ScanditMeta] Ignored: no \"Hey Scandit\" and not waiting for an answer.");
                return;
            }

            if (match.Command.HasValue)
            {
                CommandRecognized?.Invoke(match.Command.Value);
            }
            else
            {
                NotUnderstood?.Invoke();
            }
        }

        public void Dispose()
        {
        }
    }
}
