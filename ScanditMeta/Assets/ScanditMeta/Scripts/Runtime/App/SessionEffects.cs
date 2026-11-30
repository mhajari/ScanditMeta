using System.Collections.Generic;
using ScanditMeta.Audio;
using ScanditMeta.Core.Session;
using ScanditMeta.Feedback;
using ScanditMeta.Scanning;
using ScanditMeta.Voice;
using UnityEngine;

namespace ScanditMeta.App
{
    /// <summary>Carries out what the <see cref="VoiceSession"/> decides, using Unity and Android.</summary>
    public sealed class SessionEffects : ISessionEffects
    {
        private readonly SessionRecorder _recorder;
        private readonly IBarcodeScanner _scanner;
        private readonly ITextToSpeech _speech;
        private readonly CuePlayer _cues;
        private readonly StatusPanel _panel;
        private readonly List<IVoiceInput> _inputs;

        public SessionEffects(SessionRecorder recorder, IBarcodeScanner scanner, ITextToSpeech speech,
            CuePlayer cues, StatusPanel panel, List<IVoiceInput> inputs)
        {
            _recorder = recorder;
            _scanner = scanner;
            _speech = speech;
            _cues = cues;
            _panel = panel;
            _inputs = inputs;
        }

        /// <summary>Set by the bootstrap so Save can include the scanned codes.</summary>
        public VoiceSession Session { get; set; }

        public void StartRecording()
        {
            _recorder.Start();
            _scanner.StartScanning();
        }

        public void StopRecording()
        {
            _recorder.Stop();
            _scanner.StopScanning();
        }

        public void SaveRecording()
        {
            _recorder.Save(Session != null ? Session.ScannedCodes : null);
        }

        public void DiscardRecording()
        {
            _recorder.Discard();
        }

        public void Say(string text)
        {
            Debug.Log("[ScanditMeta] Say: " + text);
            _panel.ShowMessage(text);
            _speech.Speak(text);
        }

        public void PlayCue(Cue cue)
        {
            _cues.Play(cue);
        }

        public void SetOpenListening(bool open)
        {
            foreach (var input in _inputs)
            {
                input.SetOpenListening(open);
            }
        }
    }
}
