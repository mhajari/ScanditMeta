using System;
using System.Collections.Generic;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Core.Session
{
    /// <summary>
    /// The hands-free session: Idle (listening for "Hey Scandit") → Recording → Reviewing → Idle.
    /// Pure logic. Feed it events (wake word, commands, scans, time) and it calls <see cref="ISessionEffects"/>.
    /// Rules: the wake word alone starts recording; nothing is deleted without an explicit "cancel";
    /// timeouts keep data.
    /// </summary>
    public sealed class VoiceSession
    {
        private readonly ISessionEffects _effects;
        private readonly SessionOptions _options;
        private readonly List<string> _scannedCodes = new List<string>();
        private float _reviewSeconds;
        private bool _cancelAsked;

        public VoiceSession(ISessionEffects effects, SessionOptions options = null)
        {
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
            _options = options ?? new SessionOptions();
        }

        public event Action<SessionState> StateChanged;

        public SessionState State { get; private set; } = SessionState.Idle;

        /// <summary>The last sentence spoken, for "repeat".</summary>
        public string LastMessage { get; private set; }

        public float RecordingSeconds { get; private set; }

        public IReadOnlyList<string> ScannedCodes => _scannedCodes;

        /// <summary>Call once when the voice engine is ready.</summary>
        public void Announce(string message)
        {
            Say(message);
        }

        public void OnWakeWord()
        {
            if (State == SessionState.Idle)
            {
                StartRecording();
            }
            else
            {
                // A command should follow; the voice engine is now listening for it.
                _effects.PlayCue(Cue.WakeHeard);
            }
        }

        public void OnCommand(VoiceCommand command)
        {
            switch (command)
            {
                case VoiceCommand.Help:
                    Say(VoicePrompts.Help(State));
                    return;
                case VoiceCommand.Repeat:
                    _effects.Say(string.IsNullOrEmpty(LastMessage) ? VoicePrompts.NothingToRepeat : LastMessage);
                    return;
            }

            switch (State)
            {
                case SessionState.Idle:
                    OnCommandWhileIdle(command);
                    break;
                case SessionState.Recording:
                    OnCommandWhileRecording(command);
                    break;
                case SessionState.Reviewing:
                    OnCommandWhileReviewing(command);
                    break;
            }
        }

        /// <summary>The engine heard speech after the wake word but it matched no command.</summary>
        public void OnNotUnderstood()
        {
            _effects.PlayCue(Cue.NotUnderstood);
            if (State == SessionState.Reviewing)
            {
                Say(VoicePrompts.ReviewQuestion);
            }
            else if (State == SessionState.Idle)
            {
                Say(VoicePrompts.NotUnderstood);
            }

            // While recording, stay quiet: the speech is probably not meant for us.
        }

        public void OnBarcodeScanned(string data)
        {
            if (State != SessionState.Recording || string.IsNullOrEmpty(data))
            {
                return;
            }

            _scannedCodes.Add(data);
            _effects.PlayCue(Cue.Scanned);
        }

        /// <summary>Advance timers. Call every frame with the frame time in seconds.</summary>
        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            if (State == SessionState.Recording)
            {
                RecordingSeconds += deltaSeconds;
                if (RecordingSeconds >= _options.MaxRecordingSeconds)
                {
                    StopAndReview(VoicePrompts.TimeLimit + " ");
                }
            }
            else if (State == SessionState.Reviewing)
            {
                _reviewSeconds += deltaSeconds;
                if (_reviewSeconds >= _options.ReviewTimeoutSeconds)
                {
                    Save(VoicePrompts.SavedAfterTimeout);
                }
            }
        }

        private void OnCommandWhileIdle(VoiceCommand command)
        {
            switch (command)
            {
                case VoiceCommand.StartScanning:
                    StartRecording();
                    break;
                case VoiceCommand.StopScanning:
                case VoiceCommand.Cancel:
                    Say(VoicePrompts.NothingRecording);
                    break;
                case VoiceCommand.Confirm:
                    Say(VoicePrompts.NothingToConfirm);
                    break;
            }
        }

        private void OnCommandWhileRecording(VoiceCommand command)
        {
            switch (command)
            {
                case VoiceCommand.StartScanning:
                    Say(VoicePrompts.AlreadyRecording);
                    break;
                case VoiceCommand.StopScanning:
                case VoiceCommand.Confirm:
                    StopAndReview(string.Empty);
                    break;
                case VoiceCommand.Cancel:
                    // Two-step cancel: a misheard "cancel" must never delete a recording.
                    StopRecordingOnly();
                    _cancelAsked = true;
                    Say(VoicePrompts.CancelQuestion);
                    break;
            }
        }

        private void OnCommandWhileReviewing(VoiceCommand command)
        {
            switch (command)
            {
                case VoiceCommand.Confirm:
                    Save(VoicePrompts.Saved);
                    break;
                case VoiceCommand.Cancel:
                    Discard();
                    break;
                case VoiceCommand.StartScanning:
                case VoiceCommand.StopScanning:
                    Say(_cancelAsked ? VoicePrompts.CancelQuestion : VoicePrompts.AnswerReviewFirst);
                    break;
            }
        }

        private void StartRecording()
        {
            _scannedCodes.Clear();
            RecordingSeconds = 0f;
            _cancelAsked = false;
            _effects.StartRecording();
            _effects.PlayCue(Cue.RecordingStarted);
            SetState(SessionState.Recording);
            Say(VoicePrompts.RecordingStarted);
        }

        private void StopRecordingOnly()
        {
            _effects.StopRecording();
            _effects.PlayCue(Cue.RecordingStopped);
            _reviewSeconds = 0f;
            SetState(SessionState.Reviewing);
            _effects.SetOpenListening(true);
        }

        private void StopAndReview(string prefix)
        {
            StopRecordingOnly();
            Say(prefix + VoicePrompts.Summary(RecordingSeconds, _scannedCodes.Count) + " " + VoicePrompts.ReviewQuestion);
        }

        private void Save(string message)
        {
            _effects.SaveRecording();
            _effects.PlayCue(Cue.Saved);
            BackToIdle();
            Say(message);
        }

        private void Discard()
        {
            _effects.DiscardRecording();
            _effects.PlayCue(Cue.Discarded);
            BackToIdle();
            Say(VoicePrompts.Discarded);
        }

        private void BackToIdle()
        {
            _effects.SetOpenListening(false);
            _cancelAsked = false;
            SetState(SessionState.Idle);
        }

        private void SetState(SessionState next)
        {
            if (State == next)
            {
                return;
            }

            State = next;
            StateChanged?.Invoke(next);
        }

        private void Say(string text)
        {
            LastMessage = text;
            _effects.Say(text);
        }
    }
}
