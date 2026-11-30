// Compiled only after you import the Picovoice Unity package and add the scripting define
// SCANDITMETA_PICOVOICE (Player Settings > Other Settings > Scripting Define Symbols).
// See docs/voice-commands.md. This file sits outside the ScanditMeta.Runtime assembly on purpose:
// it must compile in Assembly-CSharp, where the Picovoice package's scripts live.
#if SCANDITMETA_PICOVOICE
using System;
using System.Collections;
using System.Collections.Generic;
using Pv.Unity;
using ScanditMeta.Audio;
using ScanditMeta.Config;
using ScanditMeta.Core.Voice;
using ScanditMeta.Platform;
using ScanditMeta.Voice;
using UnityEngine;

namespace ScanditMeta.Integrations.Picovoice
{
    /// <summary>
    /// Offline, always-on voice on the headset:
    /// Porcupine listens for "Hey Scandit" all the time; Rhino understands the command after it
    /// (or without it while the session waits for confirm/cancel).
    /// </summary>
    public sealed class PicovoiceVoiceInput : IVoiceInput
    {
        public const string AccessKeyFile = "picovoice-access-key";
        public const string Folder = "Picovoice";

        // After "Hey Scandit", how long we wait for a command before going back to wake word only.
        private const float CommandWindowSeconds = 4f;

        private Porcupine _porcupine;
        private Rhino _rhino;
        private MicrophoneFrameSource _microphone;
        private bool _open;
        private bool _commandWindow;
        private int _windowFramesLeft;
        private int _windowFrames;

        public string Name => "Picovoice";
        public bool IsListening { get; private set; }
        public string Status { get; private set; } = "Loading wake word and command models...";

        public event Action WakeWordDetected;
        public event Action<VoiceCommand> CommandRecognized;
        public event Action NotUnderstood;

        // Rhino maps speech to fixed commands and produces no transcript, so these never fire.
#pragma warning disable 67
        public event Action<string> TranscriptHeard;
        public event Action<ScanditMeta.Core.Shopping.ShoppingRequest> SearchRequested;
        public event Action SearchCleared;
#pragma warning restore 67

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWithApp()
        {
            VoiceInputRegistry.Register(() => new PicovoiceVoiceInput());
        }

        /// <summary>Model files differ per platform: _android on the Quest, _windows/_mac/_linux in the editor.</summary>
        public static string PlatformSuffix
        {
            get
            {
                switch (Application.platform)
                {
                    case RuntimePlatform.WindowsEditor:
                    case RuntimePlatform.WindowsPlayer:
                        return "windows";
                    case RuntimePlatform.OSXEditor:
                    case RuntimePlatform.OSXPlayer:
                        return "mac";
                    case RuntimePlatform.LinuxEditor:
                    case RuntimePlatform.LinuxPlayer:
                        return "linux";
                    default:
                        return "android";
                }
            }
        }

        public void Begin(MicrophoneFrameSource microphone)
        {
            _microphone = microphone;
            if (microphone == null || !microphone.IsRunning)
            {
                Status = "No microphone, so no voice input.";
                return;
            }

            microphone.StartCoroutine(Load());
        }

        public void SetOpenListening(bool open)
        {
            _open = open;
        }

        private IEnumerator Load()
        {
            var accessKey = Secrets.Read(AccessKeyFile).Trim();
            if (accessKey.Length == 0)
            {
                Status = "No Picovoice AccessKey. Add Resources/ScanditMetaSecrets/" + AccessKeyFile + ".txt.";
                yield break;
            }

            string keywordPath = null;
            string contextPath = null;
            yield return StreamingAssetsFile.CopyToPersistent(Folder + "/hey-scandit_" + PlatformSuffix + ".ppn", p => keywordPath = p);
            yield return StreamingAssetsFile.CopyToPersistent(Folder + "/scandit-commands_" + PlatformSuffix + ".rhn", p => contextPath = p);

            if (keywordPath == null || contextPath == null)
            {
                Status = "Missing model files in StreamingAssets/Picovoice (hey-scandit_" + PlatformSuffix +
                         ".ppn, scandit-commands_" + PlatformSuffix + ".rhn).";
                yield break;
            }

            try
            {
                _porcupine = Porcupine.FromKeywordPaths(accessKey, new List<string> { keywordPath });
                _rhino = Rhino.Create(accessKey, contextPath);
            }
            catch (Exception e)
            {
                Status = "Picovoice failed to start: " + e.Message;
                Dispose();
                yield break;
            }

            if (_porcupine.FrameLength != _microphone.FrameLength || _rhino.FrameLength != _microphone.FrameLength ||
                _porcupine.SampleRate != MicrophoneFrameSource.TargetSampleRate)
            {
                Status = "Picovoice expects " + _porcupine.FrameLength + " samples at " + _porcupine.SampleRate +
                         " Hz, microphone gives " + _microphone.FrameLength + " at " + MicrophoneFrameSource.TargetSampleRate + ".";
                Dispose();
                yield break;
            }

            _windowFrames = Mathf.CeilToInt(CommandWindowSeconds * _porcupine.SampleRate / _porcupine.FrameLength);
            _microphone.FrameReady += OnFrame;
            IsListening = true;
            Status = "Listening for \"Hey Scandit\".";
        }

        private void OnFrame(short[] frame)
        {
            if (_porcupine == null)
            {
                return;
            }

            try
            {
                if (_porcupine.Process(frame) >= 0)
                {
                    _commandWindow = true;
                    _windowFramesLeft = _windowFrames;
                    WakeWordDetected?.Invoke();
                    return;
                }

                if (!_commandWindow && !_open)
                {
                    return;
                }

                if (_rhino.Process(frame))
                {
                    _commandWindow = false;
                    var inference = _rhino.GetInference();
                    if (inference.IsUnderstood && VoiceIntents.TryFromIntent(inference.Intent, out var command))
                    {
                        CommandRecognized?.Invoke(command);
                    }
                    else
                    {
                        NotUnderstood?.Invoke();
                    }
                }
                else if (_commandWindow && --_windowFramesLeft <= 0)
                {
                    // "Hey Scandit" on its own: nothing more to understand.
                    _commandWindow = false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[ScanditMeta] Picovoice error: " + e.Message);
            }
        }

        public void Dispose()
        {
            if (_microphone != null)
            {
                _microphone.FrameReady -= OnFrame;
            }

            IsListening = false;
            _porcupine?.Dispose();
            _porcupine = null;
            _rhino?.Dispose();
            _rhino = null;
        }
    }
}
#endif
