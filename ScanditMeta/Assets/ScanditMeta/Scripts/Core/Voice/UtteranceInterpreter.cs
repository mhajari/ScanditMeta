using System.Text.RegularExpressions;
using ScanditMeta.Core.Shopping;

namespace ScanditMeta.Core.Voice
{
    /// <summary>What one transcribed utterance means for the app.</summary>
    public readonly struct UtteranceMeaning
    {
        public UtteranceMeaning(bool wakeWord, VoiceCommand? command, bool notUnderstood, string text,
            ShoppingRequest search = null, bool clearSearch = false)
        {
            WakeWord = wakeWord;
            Command = command;
            NotUnderstood = notUnderstood;
            Text = text;
            Search = search;
            ClearSearch = clearSearch;
        }

        /// <summary>"Hey Scandit" was said.</summary>
        public bool WakeWord { get; }

        /// <summary>The command, with or without the wake word before it.</summary>
        public VoiceCommand? Command { get; }

        /// <summary>A command was expected (open listening) but the speech matched none.</summary>
        public bool NotUnderstood { get; }

        /// <summary>The cleaned transcript ("" for silence or noise).</summary>
        public string Text { get; }

        /// <summary>"Hey Scandit, I need something gluten-free under 3 euros": what to look for on the shelf.</summary>
        public ShoppingRequest Search { get; }

        /// <summary>"Hey Scandit, clear": stop showing search results.</summary>
        public bool ClearSearch { get; }

        /// <summary>Nothing for the app: not addressed to it, or only noise.</summary>
        public bool IsIgnored => !WakeWord && Command == null && !NotUnderstood;
    }

    /// <summary>
    /// Decides what a transcript means, for every speech-to-text engine (Whisper on the headset, the
    /// editor simulator): the wake word is always needed, except while the session waits for an answer
    /// (open listening), when a bare "confirm" or "cancel" counts. Speech without the wake word is
    /// otherwise ignored, because the user may be talking to someone else.
    /// After the wake word, a shopping request ("I need something gluten-free under 3 euros") is a search,
    /// and wins over command words it may contain ("no gluten" is not "no").
    /// </summary>
    public static class UtteranceInterpreter
    {
        // Whisper writes non-speech as [BLANK_AUDIO], (music), *coughs* and similar.
        private static readonly Regex NonSpeech = new Regex(@"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*", RegexOptions.Compiled);

        private static readonly Regex ClearWords = new Regex(
            @"\b(clear|reset|hide (it|them|that)|stop searching|stop the search|cancel (the )?search|new search)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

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
                var request = ShoppingRequest.Parse(text);
                if (request.HasConstraints)
                {
                    return new UtteranceMeaning(true, null, false, text, request);
                }

                if (ClearWords.IsMatch(text))
                {
                    return new UtteranceMeaning(true, null, false, text, clearSearch: true);
                }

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
