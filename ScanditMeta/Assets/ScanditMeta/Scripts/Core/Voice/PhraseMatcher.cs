using System;
using System.Collections.Generic;
using System.Text;

namespace ScanditMeta.Core.Voice
{
    /// <summary>What a piece of transcribed speech contains.</summary>
    public readonly struct PhraseMatch
    {
        public PhraseMatch(bool hasWakeWord, VoiceCommand? command)
        {
            HasWakeWord = hasWakeWord;
            Command = command;
        }

        public bool HasWakeWord { get; }
        public VoiceCommand? Command { get; }
        public bool IsEmpty => !HasWakeWord && Command == null;
    }

    /// <summary>
    /// Finds "Hey Scandit" and a command in plain text. Used by the editor simulator and by any
    /// speech-to-text engine (for example Meta Voice SDK). Picovoice does not need it: it returns intents.
    /// </summary>
    public static class PhraseMatcher
    {
        // Common ways speech-to-text spells "Hey Scandit".
        private static readonly string[] WakePhrases =
        {
            "hey scandit", "hey scan it", "hey scandid", "hey scandi", "hey skandit", "hey scanned it",
            "hi scandit", "hi scan it", "a scandit", "ok scandit", "okay scandit"
        };

        private static readonly Dictionary<VoiceCommand, string[]> CommandPhrases =
            new Dictionary<VoiceCommand, string[]>
            {
                { VoiceCommand.StartScanning, new[] { "start scanning", "start recording", "begin scanning", "start", "begin", "scan" } },
                { VoiceCommand.StopScanning, new[] { "stop scanning", "stop recording", "i am done", "im done", "that is it", "thats it", "stop", "done", "finish" } },
                { VoiceCommand.Confirm, new[] { "keep it", "save it", "confirm", "save", "keep", "yes", "okay", "ok" } },
                { VoiceCommand.Cancel, new[] { "throw it away", "discard it", "delete it", "cancel", "discard", "delete", "no" } },
                { VoiceCommand.Repeat, new[] { "say that again", "say again", "what did you say", "repeat that", "repeat", "again" } },
                { VoiceCommand.Help, new[] { "what can i say", "commands", "help" } }
            };

        public static PhraseMatch Match(string transcript)
        {
            var text = Normalize(transcript);
            if (text.Length == 0)
            {
                return new PhraseMatch(false, null);
            }

            var hasWake = false;
            foreach (var wake in WakePhrases)
            {
                var index = IndexOfWords(text, wake);
                if (index >= 0)
                {
                    hasWake = true;
                    text = text.Substring(index + wake.Length).Trim();
                    break;
                }
            }

            return new PhraseMatch(hasWake, FindCommand(text));
        }

        /// <summary>Lowercase, letters/digits/spaces only, single spaces. "Hey, Scandit!" becomes "hey scandit".</summary>
        public static string Normalize(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(input.Length);
            var lastWasSpace = true;
            foreach (var raw in input.ToLowerInvariant())
            {
                if (raw == '\'' || raw == '’')
                {
                    continue; // "I'm" becomes "im", "that's" becomes "thats"
                }

                if (char.IsLetterOrDigit(raw))
                {
                    sb.Append(raw);
                    lastWasSpace = false;
                }
                else if (!lastWasSpace)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }
            }

            return sb.ToString().Trim();
        }

        private static VoiceCommand? FindCommand(string text)
        {
            if (text.Length == 0)
            {
                return null;
            }

            // Earliest phrase in the sentence wins; on a tie, the longer phrase wins ("stop scanning" over "scan").
            VoiceCommand? best = null;
            var bestIndex = int.MaxValue;
            var bestLength = 0;
            foreach (var pair in CommandPhrases)
            {
                foreach (var phrase in pair.Value)
                {
                    var index = IndexOfWords(text, phrase);
                    if (index < 0)
                    {
                        continue;
                    }

                    if (index < bestIndex || (index == bestIndex && phrase.Length > bestLength))
                    {
                        best = pair.Key;
                        bestIndex = index;
                        bestLength = phrase.Length;
                    }
                }
            }

            return best;
        }

        /// <summary>Index of <paramref name="phrase"/> in <paramref name="text"/> on word boundaries, or -1.</summary>
        private static int IndexOfWords(string text, string phrase)
        {
            var start = 0;
            while (start <= text.Length - phrase.Length)
            {
                var index = text.IndexOf(phrase, start, StringComparison.Ordinal);
                if (index < 0)
                {
                    return -1;
                }

                var end = index + phrase.Length;
                var leftOk = index == 0 || text[index - 1] == ' ';
                var rightOk = end == text.Length || text[end] == ' ';
                if (leftOk && rightOk)
                {
                    return index;
                }

                start = index + 1;
            }

            return -1;
        }
    }
}
