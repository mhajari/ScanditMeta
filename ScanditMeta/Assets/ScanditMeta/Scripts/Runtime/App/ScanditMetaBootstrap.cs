using System.Collections;
using System.Collections.Generic;
using ScanditMeta.Audio;
using ScanditMeta.Config;
using ScanditMeta.Core;
using ScanditMeta.Core.Session;
using ScanditMeta.Feedback;
using ScanditMeta.Platform;
using ScanditMeta.Scanning;
using ScanditMeta.Voice;
using UnityEngine;

namespace ScanditMeta.App
{
    /// <summary>
    /// Starts the app in whatever scene is loaded, so the scene only needs the Meta camera rig and passthrough.
    /// Composition root: microphone → voice inputs → <see cref="VoiceSession"/> → recorder, scanner, feedback.
    /// Nothing here needs a controller or a hand: the app is driven by voice (see docs/voice-commands.md).
    /// </summary>
    public sealed class ScanditMetaBootstrap : MonoBehaviour
    {
        private readonly List<IVoiceInput> _inputs = new List<IVoiceInput>();
        private MicrophoneFrameSource _microphone;
        private SessionRecorder _recorder;
        private ITextToSpeech _speech;
        private StatusPanel _panel;

        public static ScanditMetaBootstrap Instance { get; private set; }

        public VoiceSession Session { get; private set; }
        public SimulatedVoiceInput Simulator { get; private set; }
        /// <summary>Scandit on the headset; <see cref="NoBarcodeScanner"/> (simulated scans) in the editor.</summary>
        public IBarcodeScanner Scanner { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStartup()
        {
            if (Instance != null)
            {
                return;
            }

            var go = new GameObject("ScanditMeta");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ScanditMetaBootstrap>();
        }

        private IEnumerator Start()
        {
            var licenseStatus = LicenseKey.Validate(Secrets.ScanditLicenseKey);
            Log(LicenseKey.Describe(licenseStatus), licenseStatus != LicenseKeyStatus.Ok);

            _panel = StatusPanel.Create();
            var cues = gameObject.AddComponent<CuePlayer>();
            _speech = new AndroidTextToSpeech();
            _recorder = new SessionRecorder();
#if UNITY_ANDROID && !UNITY_EDITOR
            var scandit = gameObject.AddComponent<ScanditBarcodeScanner>();
            scandit.Initialize(licenseStatus == LicenseKeyStatus.Ok ? Secrets.ScanditLicenseKey : null);
            Scanner = scandit;
#else
            Scanner = new NoBarcodeScanner();
#endif

            _inputs.AddRange(VoiceInputRegistry.CreateAll());
#if UNITY_EDITOR
            Simulator = new SimulatedVoiceInput();
            _inputs.Add(Simulator);
#endif

            var effects = new SessionEffects(_recorder, Scanner, _speech, cues, _panel, _inputs);
            Session = new VoiceSession(effects);
            effects.Session = Session;
            Session.StateChanged += _panel.ShowState;
            Scanner.BarcodeScanned += (data, symbology) => Session.OnBarcodeScanned(data);

            foreach (var input in _inputs)
            {
                input.WakeWordDetected += Session.OnWakeWord;
                input.CommandRecognized += Session.OnCommand;
                input.NotUnderstood += Session.OnNotUnderstood;
            }

            yield return MicrophonePermission.WaitUntilGranted(() =>
                effects.Say("Microphone access is needed. Grant it once from your computer, see the setup guide."));

            _microphone = gameObject.AddComponent<MicrophoneFrameSource>();
            if (_microphone.Begin())
            {
                _microphone.FrameReady += _recorder.OnFrame;
            }
            else
            {
                Log(_microphone.Status, true);
            }

            foreach (var input in _inputs)
            {
                input.Begin(_microphone);
            }

            // Voice engines load models asynchronously (Whisper's takes several seconds on the headset):
            // wait while any engine still reports "Loading...", up to 30 s, before saying whether voice works.
            var waited = 0f;
            do
            {
                yield return new WaitForSeconds(0.5f);
                waited += 0.5f;
            }
            while (waited < 30f && _inputs.Exists(i => !i.IsListening && i.Status.StartsWith("Loading")));

            var anyListening = false;
            foreach (var input in _inputs)
            {
                Log(input.Name + ": " + input.Status, !input.IsListening);
                anyListening |= input.IsListening;
            }

            Log(_speech.Status, !_speech.IsReady);
            Log(Scanner.Status, false);

            Session.Announce(anyListening
                ? VoicePrompts.Ready
                : "Voice engine is not set up. See docs/voice-commands.md.");
        }

        private void Update()
        {
            Session?.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            foreach (var input in _inputs)
            {
                input.Dispose();
            }

            _speech?.Shutdown();
        }

        private static void Log(string message, bool warning)
        {
            if (warning)
            {
                Debug.LogWarning("[ScanditMeta] " + message);
            }
            else
            {
                Debug.Log("[ScanditMeta] " + message);
            }
        }
    }
}
