using System;

namespace ScanditMeta.Core.Session
{
    /// <summary>Every sentence the app speaks, in one place so wording stays short and consistent.</summary>
    public static class VoicePrompts
    {
        public const string Ready = "Ready. Say Hey Scandit to start.";
        public const string RecordingStarted = "Recording. Say Hey Scandit, stop, when you are done.";
        public const string AlreadyRecording = "Already recording. Say Hey Scandit, stop, to finish.";
        public const string NothingRecording = "Nothing is recording. Say Hey Scandit to start.";
        public const string NothingToConfirm = "There is nothing to save right now.";
        public const string AnswerReviewFirst = "First say confirm to save, or cancel to discard.";
        public const string ReviewQuestion = "Say confirm to save, or cancel to discard.";
        public const string CancelQuestion = "Stopped. Say cancel again to discard, or confirm to keep it.";
        public const string Saved = "Saved.";
        public const string Discarded = "Discarded.";
        public const string SavedAfterTimeout = "No answer, so I saved it.";
        public const string TimeLimit = "Time limit reached.";
        public const string NotUnderstood = "Sorry, I did not catch that. Say help to hear the commands.";
        public const string NothingToRepeat = "I have not said anything yet.";

        public static string Help(SessionState state)
        {
            switch (state)
            {
                case SessionState.Recording:
                    return "You are recording. Say Hey Scandit, stop, to finish, or Hey Scandit, cancel, to throw it away.";
                case SessionState.Reviewing:
                    return "Say confirm to save, cancel to discard, or repeat to hear the summary again.";
                default:
                    return "Say Hey Scandit to start recording. While recording, say Hey Scandit, stop. Say repeat to hear my last message.";
            }
        }

        public static string Summary(float seconds, int scannedCount)
        {
            var whole = Math.Max(0, (int)Math.Round(seconds));
            var time = whole == 1 ? "1 second" : whole + " seconds";
            string codes;
            switch (scannedCount)
            {
                case 0:
                    codes = "no codes scanned";
                    break;
                case 1:
                    codes = "1 code scanned";
                    break;
                default:
                    codes = scannedCount + " codes scanned";
                    break;
            }

            return "Stopped after " + time + ", " + codes + ".";
        }
    }
}
