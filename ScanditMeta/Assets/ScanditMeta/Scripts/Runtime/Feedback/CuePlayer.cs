using System.Collections.Generic;
using ScanditMeta.Core.Session;
using UnityEngine;

namespace ScanditMeta.Feedback
{
    /// <summary>
    /// Short generated tones, so the user hears what happened even without text-to-speech.
    /// Rising = started / saved, falling = stopped / discarded, single tick = scanned.
    /// </summary>
    public sealed class CuePlayer : MonoBehaviour
    {
        private const int Rate = 44100;
        private readonly Dictionary<Cue, AudioClip> _clips = new Dictionary<Cue, AudioClip>();
        private AudioSource _source;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f; // head-locked sound

            _clips[Cue.WakeHeard] = Tones("wake", 880f);
            _clips[Cue.RecordingStarted] = Tones("start", 660f, 880f);
            _clips[Cue.RecordingStopped] = Tones("stop", 880f, 660f);
            _clips[Cue.Scanned] = Tones("scan", 1320f);
            _clips[Cue.Saved] = Tones("saved", 660f, 880f, 1100f);
            _clips[Cue.Discarded] = Tones("discarded", 440f, 330f);
            _clips[Cue.NotUnderstood] = Tones("unknown", 300f, 300f);
        }

        public void Play(Cue cue)
        {
            if (_clips.TryGetValue(cue, out var clip))
            {
                _source.PlayOneShot(clip, 0.6f);
            }
        }

        private static AudioClip Tones(string name, params float[] frequencies)
        {
            const float toneSeconds = 0.09f;
            const float gapSeconds = 0.03f;
            var toneSamples = (int)(Rate * toneSeconds);
            var gapSamples = (int)(Rate * gapSeconds);
            var data = new float[frequencies.Length * (toneSamples + gapSamples)];

            for (var t = 0; t < frequencies.Length; t++)
            {
                var offset = t * (toneSamples + gapSamples);
                for (var i = 0; i < toneSamples; i++)
                {
                    var envelope = Mathf.Min(1f, Mathf.Min(i, toneSamples - i) / (Rate * 0.01f)); // 10 ms fade, no clicks
                    data[offset + i] = 0.4f * envelope * Mathf.Sin(2f * Mathf.PI * frequencies[t] * i / Rate);
                }
            }

            var clip = AudioClip.Create("cue-" + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
