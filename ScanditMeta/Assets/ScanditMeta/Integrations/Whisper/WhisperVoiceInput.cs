using System;
using System.Diagnostics;
using ScanditMeta.Audio;
using ScanditMeta.Core.Audio;
using ScanditMeta.Core.Voice;
using ScanditMeta.Voice;
using UnityEngine;
using Whisper;
using Debug = UnityEngine.Debug;

namespace ScanditMeta.Integrations.Whisper
{
    /// <summary>
    /// Always-on voice with no account: OpenAI Whisper (whisper.cpp via the whisper.unity package) running on
    /// the headset's CPU. <see cref="SpeechSegmenter"/> cuts the shared microphone stream into utterances;
    /// each one is transcribed and interpreted like any other transcript (<see cref="UtteranceInterpreter"/>),
    /// so "Hey Scandit", "Hey Scandit, stop", "confirm"... behave exactly as with the other engines.
    /// The full text of every utterance is also available (<see cref="TranscriptHeard"/>) for free speech.
    /// </summary>
    public sealed class WhisperVoiceInput : IVoiceInput
    {
        /// <summary>Model file under StreamingAssets (downloaded with ScanditMeta > Download Whisper Model).</summary>
        public const string ModelPath = "Whisper/ggml-base.en.bin";

        // Biases spelling and vocabulary towards what the app listens for.
        private const string Prompt = "Hey Scandit. Hey Scandit, stop. Confirm. Cancel. Repeat. Help.";

        private readonly SpeechSegmenter _segmenter = new SpeechSegmenter();
        private GameObject _host;
        private WhisperManager _whisper;
        private MicrophoneFrameSource _microphone;
        private bool _open;
        private bool _busy;
        private short[] _pending;

        public string Name => "Whisper";

        public bool IsListening => _whisper != null && _whisper.IsLoaded && _microphone != null;

        public string Status
        {
            get
            {
                if (_whisper == null) return "Whisper not started.";
                if (_whisper.IsLoading) return "Loading the Whisper speech model...";
                if (!_whisper.IsLoaded)
                    return "Whisper model missing or unreadable: StreamingAssets/" + ModelPath +
                           ". In Unity use ScanditMeta > Download Whisper Model, then rebuild.";
                return "Whisper (base.en) listening on the headset, no account needed.";
            }
        }

        public event Action WakeWordDetected;
        public event Action<VoiceCommand> CommandRecognized;
        public event Action NotUnderstood;

        /// <summary>The cleaned transcript of every utterance, addressed to the app or not.</summary>
        public event Action<string> TranscriptHeard;

#if !SCANDITMETA_PICOVOICE
        // Default engine. With the SCANDITMETA_PICOVOICE define, Picovoice is used instead.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWithApp()
        {
            VoiceInputRegistry.Register(() => new WhisperVoiceInput());
        }
#endif

        public void Begin(MicrophoneFrameSource microphone)
        {
            _microphone = microphone;

            // WhisperManager loads its model in Awake: configure it while its object is inactive.
            _host = new GameObject("Whisper");
            _host.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _whisper = _host.AddComponent<WhisperManager>();
            _whisper.ModelPath = ModelPath;
            _whisper.IsModelPathInStreamingAssets = true;
            _whisper.language = "en";
            _whisper.initialPrompt = Prompt;
            _whisper.noContext = true;
            _host.SetActive(true);

#if UNITY_ANDROID && !UNITY_EDITOR
            // Quest apps run at a low CPU clock by default; Whisper needs the cores to answer within a second or two.
            OVRManager.suggestedCpuPerfLevel = OVRManager.ProcessorPerformanceLevel.SustainedHigh;
#endif

            _segmenter.UtteranceReady += OnUtterance;
            if (_microphone != null)
            {
                _microphone.FrameReady += _segmenter.Push;
            }
        }

        public void SetOpenListening(bool open)
        {
            _open = open;
        }

        private void OnUtterance(short[] samples)
        {
            if (!IsListening)
            {
                return;
            }

            if (_busy)
            {
                // Keep only the newest utterance while one is being transcribed.
                if (_pending != null)
                {
                    Debug.LogWarning("[ScanditMeta] Whisper is still busy: an earlier phrase was skipped.");
                }

                _pending = samples;
                return;
            }

            Transcribe(samples);
        }

        private async void Transcribe(short[] samples)
        {
            _busy = true;
            try
            {
                var audio = new float[samples.Length];
                for (var i = 0; i < samples.Length; i++)
                {
                    audio[i] = samples[i] / 32768f;
                }

                // Whisper encodes a fixed 30 s window by default (1500 positions, 50 per second of audio).
                // Utterances are at most 8 s, so encode only what they need: several times faster.
                var seconds = samples.Length / (double)MicrophoneFrameSource.TargetSampleRate;
                _whisper.audioCtx = AudioContextFor(seconds);

                var timer = Stopwatch.StartNew();
                var result = await _whisper.GetTextAsync(audio, MicrophoneFrameSource.TargetSampleRate, 1);
                timer.Stop();
                if (result != null)
                {
                    Handle(result.Result, samples.Length / (double)MicrophoneFrameSource.TargetSampleRate, timer.Elapsed.TotalSeconds);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ScanditMeta] Whisper failed: " + e.Message);
            }
            finally
            {
                _busy = false;
            }

            if (_pending != null)
            {
                var next = _pending;
                _pending = null;
                Transcribe(next);
            }
        }

        /// <summary>
        /// Encoder positions for <paramref name="seconds"/> of audio (50 per second) plus a margin, never below 384:
        /// much smaller contexts make Whisper repeat or invent words.
        /// </summary>
        public static int AudioContextFor(double seconds)
        {
            var needed = (int)Math.Ceiling(seconds * 50) + 64;
            return Math.Min(1500, Math.Max(384, needed));
        }

        private void Handle(string transcript, double audioSeconds, double tookSeconds)
        {
            var meaning = UtteranceInterpreter.Interpret(transcript, _open);
            Debug.Log($"[ScanditMeta] Whisper heard \"{meaning.Text}\" ({audioSeconds:0.0} s of audio, transcribed in {tookSeconds:0.00} s)");
            if (meaning.Text.Length > 0)
            {
                TranscriptHeard?.Invoke(meaning.Text);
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

        public void Dispose()
        {
            if (_microphone != null)
            {
                _microphone.FrameReady -= _segmenter.Push;
            }

            _segmenter.UtteranceReady -= OnUtterance;
            if (_host != null)
            {
                UnityEngine.Object.Destroy(_host);
            }
        }
    }
}
