using System;
using ScanditMeta.Core.Shopping;
using ScanditMeta.Core.Voice;
using UnityEngine;

namespace ScanditMeta.Voice
{
    /// <summary>
    /// Base for voice inputs that produce text (Whisper on the headset, the editor simulator): every transcript
    /// goes through <see cref="UtteranceInterpreter"/> and becomes the same events, so all such engines behave
    /// identically. A search ("Hey Scandit, I need ...") is not a wake word: it must not start a recording.
    /// </summary>
    public abstract class TranscriptVoiceInput : IVoiceInput
    {
        private bool _open;

        public abstract string Name { get; }
        public abstract bool IsListening { get; }
        public abstract string Status { get; }

        public event Action WakeWordDetected;
        public event Action<VoiceCommand> CommandRecognized;
        public event Action NotUnderstood;
        public event Action<string> TranscriptHeard;
        public event Action<ShoppingRequest> SearchRequested;
        public event Action SearchCleared;

        public abstract void Begin(Audio.MicrophoneFrameSource microphone);

        public void SetOpenListening(bool open)
        {
            _open = open;
        }

        public abstract void Dispose();

        /// <summary>Interpret one utterance and raise the matching events.</summary>
        protected void Dispatch(string transcript)
        {
            var meaning = UtteranceInterpreter.Interpret(transcript, _open);
            if (meaning.Text.Length > 0)
            {
                TranscriptHeard?.Invoke(meaning.Text);
            }

            if (meaning.Search != null)
            {
                SearchRequested?.Invoke(meaning.Search);
                return;
            }

            if (meaning.ClearSearch)
            {
                SearchCleared?.Invoke();
                return;
            }

            if (meaning.IsIgnored)
            {
                Debug.Log("[ScanditMeta] Ignored \"" + meaning.Text + "\": no \"Hey Scandit\" and not waiting for an answer.");
                return;
            }

            if (meaning.WakeWord)
            {
                WakeWordDetected?.Invoke();
            }

            if (meaning.Command.HasValue)
            {
                CommandRecognized?.Invoke(meaning.Command.Value);
            }
            else if (meaning.NotUnderstood)
            {
                NotUnderstood?.Invoke();
            }
        }
    }
}
