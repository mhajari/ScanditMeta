using System;
using ScanditMeta.Core.Audio;
using UnityEngine;

namespace ScanditMeta.Audio
{
    /// <summary>
    /// The one owner of the microphone. Reads Unity's looping microphone clip every frame and
    /// hands out 16 kHz, 16-bit frames to everyone who needs audio (wake word, commands, recorder),
    /// so they never fight over the device.
    /// </summary>
    public sealed class MicrophoneFrameSource : MonoBehaviour
    {
        public const int TargetSampleRate = 16000;
        public const int DefaultFrameLength = 512;

        private const int ClipLengthSeconds = 2;

        private AudioClip _clip;
        private string _device;
        private int _readPosition;
        private float[] _buffer = new float[0];
        private FrameChunker _chunker;

        public event Action<short[]> FrameReady;

        public bool IsRunning => _clip != null && Microphone.IsRecording(_device);
        public int FrameLength { get; private set; } = DefaultFrameLength;
        public string Status { get; private set; } = "Microphone not started.";

        /// <summary>Starts the default microphone. Call after the microphone permission is granted.</summary>
        public bool Begin(int frameLength = DefaultFrameLength)
        {
            if (IsRunning)
            {
                return true;
            }

            if (Microphone.devices.Length == 0)
            {
                Status = "No microphone found.";
                return false;
            }

            FrameLength = frameLength;
            _device = Microphone.devices[0];
            Microphone.GetDeviceCaps(_device, out var minFreq, out var maxFreq);

            // 0/0 means "any rate". Otherwise ask for 16 kHz if allowed, else the closest; we resample anyway.
            var rate = (minFreq == 0 && maxFreq == 0) ? TargetSampleRate : Mathf.Clamp(TargetSampleRate, minFreq, maxFreq);
            _clip = Microphone.Start(_device, true, ClipLengthSeconds, rate);
            if (_clip == null)
            {
                Status = "Could not start the microphone.";
                return false;
            }

            _chunker = new FrameChunker(_clip.frequency, TargetSampleRate, FrameLength);
            _chunker.FrameReady += frame => FrameReady?.Invoke(frame);
            _readPosition = 0;
            Status = "Microphone on (" + _device + ", " + _clip.frequency + " Hz).";
            Debug.Log("[ScanditMeta] " + Status);
            return true;
        }

        public void End()
        {
            if (_clip != null)
            {
                Microphone.End(_device);
                _clip = null;
            }

            Status = "Microphone off.";
        }

        private void Update()
        {
            if (_clip == null)
            {
                return;
            }

            var position = Microphone.GetPosition(_device);
            if (position < 0 || position == _readPosition)
            {
                return;
            }

            // The clip loops: read up to the end, then from the start.
            if (position > _readPosition)
            {
                Read(_readPosition, position - _readPosition);
            }
            else
            {
                Read(_readPosition, _clip.samples - _readPosition);
                Read(0, position);
            }

            _readPosition = position;
        }

        private void Read(int offset, int count)
        {
            if (count <= 0)
            {
                return;
            }

            if (_buffer.Length != count)
            {
                _buffer = new float[count];
            }

            // Mono clip, so one sample per index.
            _clip.GetData(_buffer, offset);
            _chunker.Push(_buffer, count);
        }

        private void OnApplicationPause(bool paused)
        {
            // Quest pauses the app when the headset is taken off. Restart cleanly on resume.
            if (paused)
            {
                End();
            }
            else if (_chunker != null)
            {
                Begin(FrameLength);
            }
        }

        private void OnDestroy()
        {
            End();
        }
    }
}
