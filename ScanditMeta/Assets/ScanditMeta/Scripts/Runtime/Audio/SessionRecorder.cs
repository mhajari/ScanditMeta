using System;
using System.Collections.Generic;
using System.IO;
using ScanditMeta.Core.Audio;
using ScanditMeta.Core.Session;
using UnityEngine;

namespace ScanditMeta.Audio
{
    /// <summary>
    /// Keeps microphone frames while a session records, and writes them as WAV + JSON on save.
    /// Files go to Application.persistentDataPath/Recordings
    /// (on Quest: /sdcard/Android/data/com.mohsen.scanditmeta/files/Recordings).
    /// </summary>
    public sealed class SessionRecorder
    {
        private readonly List<short> _samples = new List<short>();
        private bool _recording;
        private DateTime _startedUtc;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Recordings");

        public string LastSavedPath { get; private set; }

        public void OnFrame(short[] frame)
        {
            if (_recording)
            {
                _samples.AddRange(frame);
            }
        }

        public void Start()
        {
            _samples.Clear();
            _startedUtc = DateTime.UtcNow;
            _recording = true;
        }

        public void Stop()
        {
            _recording = false;
        }

        public void Save(IEnumerable<string> scannedCodes)
        {
            _recording = false;
            try
            {
                Directory.CreateDirectory(Folder);
                var stem = SessionRecord.FileStem(_startedUtc);
                var wavName = stem + ".wav";
                var seconds = WavEncoder.DurationSeconds(_samples.Count, MicrophoneFrameSource.TargetSampleRate);

                File.WriteAllBytes(Path.Combine(Folder, wavName), WavEncoder.Encode(_samples, MicrophoneFrameSource.TargetSampleRate));
                File.WriteAllText(Path.Combine(Folder, stem + ".json"), new SessionRecord(_startedUtc, seconds, scannedCodes, wavName).ToJson());

                LastSavedPath = Path.Combine(Folder, wavName);
                Debug.Log("[ScanditMeta] Saved " + LastSavedPath + " (" + seconds.ToString("0.0") + " s)");
            }
            catch (Exception e)
            {
                Debug.LogError("[ScanditMeta] Could not save recording: " + e.Message);
            }
            finally
            {
                _samples.Clear();
            }
        }

        public void Discard()
        {
            _recording = false;
            _samples.Clear();
            Debug.Log("[ScanditMeta] Recording discarded.");
        }
    }
}
