using System.Text.RegularExpressions;

namespace ScanditMeta.Core.Voice
{
    /// <summary>What one transcribed utterance means for the session.</summary>
    public readonly struct UtteranceMeaning
    {
        public UtteranceMeaning(bool wakeWord, VoiceCommand? command, bool notUnderstood, string text)
        {
            WakeWord = wakeWord;
            Command = command;
            NotUnderstood = notUnderstood;
            Text = text;
        }

        /// <summary>"Hey Scandit" was said.</summary>
        public bool WakeWord { get; }

        /// <summary>The command, with or without the wake word before it.</summary>
        public VoiceCommand? Command { get; }

        /// <summary>A command was expected (open listening) but the speech matched none.</summary>
        public bool NotUnderstood { get; }

        /// <summary>The cleaned transcript ("" for silence or noise).</summary>
        public string Text { get; }

        /// <summary>Nothing for the session: not addressed to the app, or only noise.</summary>
        public bool IsIgnored => !WakeWord && Command == null && !NotUnderstood;
    }

    /// <summary>
    /// Decides what a transcript means, for every speech-to-text engine (Whisper on the headset, the
    /// editor simulator): the wake word is always needed, except while the session waits for an answer
    /// (open listening), when a bare "confirm" or "cancel" counts. Speech without the wake word is
    /// otherwise ignored, because the user may be talking to someone else.
    /// </summary>
    public static class UtteranceInterpreter
    {
        // Whisper writes non-speech as [BLANK_AUDIO], (music), *coughs* and similar.
        private static readonly Regex NonSpeech = new Regex(@"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*", RegexOptions.Compiled);

        public static UtteranceMeaning Interpret(string transcript, bool openListening)
        {
            var text = Clean(transcript);
            if (text.Length == 0)
            {
                return new UtteranceMeaning(false, null, false, text);
            }

            var match = PhraseMatcher.Match(text);
            if (match.HasWakeWord)
            {
                return new UtteranceMeaning(true, match.Command, false, text);
            }

            if (!openListening)
            {
                return new UtteranceMeaning(false, null, false, text);
            }

            return match.Command.HasValue
                ? new UtteranceMeaning(false, match.Command, false, text)
                : new UtteranceMeaning(false, null, true, text);
        }

        /// <summary>Removes non-speech markers and extra whitespace.</summary>
        public static string Clean(string transcript)
        {
            if (string.IsNullOrWhiteSpace(transcript))
            {
                return string.Empty;
            }

            var text = NonSpeech.Replace(transcript, " ");
            return Regex.Replace(text, @"\s+", " ").Trim();
        }
    }
}
