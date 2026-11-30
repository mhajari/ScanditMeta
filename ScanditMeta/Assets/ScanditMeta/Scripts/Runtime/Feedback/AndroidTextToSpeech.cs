using UnityEngine;

namespace ScanditMeta.Feedback
{
    /// <summary>
    /// Speaks through Android's built-in text-to-speech (android.speech.tts.TextToSpeech).
    /// Not verified on Quest 3 yet: if Horizon OS has no TTS engine, init fails, Status says so and
    /// the app falls back to earcons + the text panel. A Meta Voice SDK TTS option is a later step.
    /// </summary>
    public sealed class AndroidTextToSpeech : ITextToSpeech
    {
        private const int Success = 0;
        private const int QueueFlush = 0;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _tts;
#endif
        private volatile int _initStatus = int.MinValue;

        public AndroidTextToSpeech()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new InitListener(this));
                }
            }
            catch (System.Exception e)
            {
                _initStatus = -1;
                Debug.LogWarning("[ScanditMeta] Text-to-speech unavailable: " + e.Message);
            }
#else
            _initStatus = -1;
#endif
        }

        public bool IsReady => _initStatus == Success;

        public string Status
        {
            get
            {
                if (_initStatus == int.MinValue) return "Text-to-speech starting...";
                return IsReady ? "Text-to-speech ready." : "No text-to-speech on this device; using sounds and the text panel.";
            }
        }

        public void Speak(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsReady || string.IsNullOrEmpty(text)) return;
            using (var parameters = new AndroidJavaObject("java.util.HashMap"))
            {
                // speak(String, int, HashMap) exists on every Android version and has an exact JNI signature.
                _tts.Call<int>("speak", text, QueueFlush, parameters);
            }
#endif
        }

        public void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsReady) _tts.Call<int>("stop");
#endif
        }

        public void Shutdown()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null)
            {
                _tts.Call("shutdown");
                _tts.Dispose();
                _tts = null;
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class InitListener : AndroidJavaProxy
        {
            private readonly AndroidTextToSpeech _owner;

            public InitListener(AndroidTextToSpeech owner) : base("android.speech.tts.TextToSpeech$OnInitListener")
            {
                _owner = owner;
            }

            // Called by Android on its own thread; only sets a flag.
            public void onInit(int status)
            {
                _owner._initStatus = status;
            }
        }
#endif
    }
}
