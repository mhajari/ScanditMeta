# Voice commands (hands-free)

The app has **no buttons**. You never touch a controller or use your hands: everything is said out loud, and everything the app does is said back (with a floating text panel and short sounds as backup).

## What you can say

| When | Say | What happens |
|---|---|---|
| Any time it's idle | **"Hey Scandit"** | Starts recording right away (audio + scanning). Rising tone. |
| While recording | **"Hey Scandit, stop"** (or "...I'm done", "...finish") | Stops and reads a summary: *"Stopped after 12 seconds, 3 codes scanned. Say confirm to save, or cancel to discard."* |
| While recording | **"Hey Scandit, cancel"** | Stops and asks *"Say cancel again to discard, or confirm to keep it."* A single misheard "cancel" never deletes anything. |
| After stopping | **"Confirm"** / "save" / "yes" | Saves the recording. No wake word needed here. |
| After stopping | **"Cancel"** / "discard" / "no" | Throws the recording away. |
| Any time | **"Hey Scandit, repeat"** (just "repeat" after stopping) | Says the last message again. |
| Any time | **"Hey Scandit, help"** | Lists the commands that fit what you're doing. |

Safety rules:
- Recording stops by itself after **60 s**.
- If you don't answer after stopping, it **saves** after 20 s ("No answer, so I saved it."). Timeouts never delete.
- While recording, the app ignores speech it doesn't understand (you may be talking to someone).

## How it works
Two speech engines can drive the same app. **Whisper is the default**: it needs no account. Picovoice is an optional alternative.

```
Microphone ─► MicrophoneFrameSource (16 kHz frames) ─┬─► SpeechSegmenter (voice activity) ─► Whisper (on device) ─► text ─┐
                                                       │                                                                    ├─► UtteranceInterpreter ─► VoiceSession ─► recorder, scanner, speech
                                                       └─► SessionRecorder (WAV)                                             │
                                          (or, with SCANDITMETA_PICOVOICE: Porcupine "Hey Scandit" + Rhino commands) ───────┘
```
- **Whisper** (OpenAI, via whisper.cpp and the `whisper.unity` package, model `base.en`) transcribes speech **on the headset**. No audio leaves the device and no account or key is needed.
- `SpeechSegmenter` (Core) listens for speech above the room's background level and hands Whisper one utterance at a time (from just before you start until about 0.7 s after you stop), so the model only runs when someone speaks.
- `UtteranceInterpreter` (Core) decides what the text means: "Hey Scandit" is needed, except for a bare "confirm"/"cancel" while the app waits for an answer. Anything else is ignored, so talking to someone nearby does nothing. Whisper's noise markers (`[BLANK_AUDIO]`, `(music)`) are dropped.
- The log shows every transcript and how long it took: `Whisper heard "hey scandit stop" (1.6 s of audio, transcribed in 0.9 s)`.
- `VoiceSession` (Core) decides what happens. It has no Unity code and is unit-tested in CI.
- Saved sessions: `Recordings/session-YYYYMMDD-HHMMSS.wav` + `.json` (duration, scanned codes) in the app's files folder. Copy them to the PC with:
  ```
  adb pull /sdcard/Android/data/com.mohsen.scanditmeta/files/Recordings
  ```

## One-time setup (2 minutes)

### 1. Download the Whisper model
In Unity: **ScanditMeta > Download Whisper Model**. It saves `ggml-base.en.bin` (~148 MB) from whisper.cpp's model repository (https://huggingface.co/ggerganov/whisper.cpp) into `ScanditMeta/Assets/StreamingAssets/Whisper/`. The file is git-ignored; an Android build stops with a clear message if it's missing.

### 2. Microphone permission without touching anything
Android asks with a pop-up that needs a click. Grant it once from your PC instead (after the first install):
```
adb shell pm grant com.mohsen.scanditmeta android.permission.RECORD_AUDIO
```
The app loads the model (a few seconds), then says *"Ready. Say Hey Scandit to start."*

Tips: speak at a normal pace and pause briefly after each phrase. Each phrase is handled after you stop talking; see the measured delays below.

## Optional: Picovoice instead of Whisper
Picovoice's dedicated wake word engine reacts faster and uses less battery than transcribing every phrase, but needs an account and trained models. With the `SCANDITMETA_PICOVOICE` define, the app uses Picovoice and Whisper is not loaded.

1. **Account and AccessKey**: sign up at https://console.picovoice.ai (free tier for personal projects) and copy your **AccessKey** into `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/picovoice-access-key.txt` (one line, git-ignored).
2. **Train "Hey Scandit" (Porcupine)**: Console > **Porcupine** > type `Hey Scandit`, language English, **Train** for **Android** (and Windows/macOS for the editor). Rename the download to `hey-scandit_android.ppn` and put it in `ScanditMeta/Assets/StreamingAssets/Picovoice/`.
3. **Train the commands (Rhino)**: Console > **Rhino** > *Create context* > import [`voice/scandit-commands.yml`](../voice/scandit-commands.yml), **Train** for **Android**, rename to `scandit-commands_android.rhn`, same folder.
4. **Add the Picovoice Unity package**: download the latest **Picovoice** `.unitypackage` from https://github.com/Picovoice/picovoice/tree/master/sdk/unity (it contains Porcupine and Rhino; don't import those separately as well), then *Assets > Import Package > Custom Package...*.
5. *Player Settings > Other Settings > Scripting Define Symbols* (Android, and Windows/Mac for the editor): add `SCANDITMETA_PICOVOICE`.

## Developing without the headset
Press Play in Unity, open **Window > ScanditMeta > Voice Simulator** and type what you would say ("Hey Scandit, stop", "confirm"...). It goes through the same interpretation and state machine as the real thing. You can also pretend a barcode was scanned. With the model downloaded, Whisper also listens to your PC's microphone in Play mode. This is a developer tool only; the app on the headset is voice-only.

## Measured on a Quest 3
- Transcription is accurate: "Hey Scandit", "Hey Scandit, stop", "Confirm" and full sentences ("I need to find something gluten-free under 3 euros") came through word for word.
- **It is slow**: about **5–6 s** from the end of a short phrase to the reaction, and about **15 s** while the Scandit camera is scanning (both share the CPU). A phrase said while Whisper is still busy with an earlier one can be skipped (the log says so). The app requests a higher CPU level and sizes Whisper's audio window to the phrase; a quantized or smaller model is the next step to make it faster.
- Model loading takes about 0.2 s.

## Not verified yet
- The Quest 3 has **no text-to-speech engine**: the log says so, and you get sounds and the text panel instead of spoken replies. A Meta Voice SDK voice is a possible follow-up.
- Picovoice API names match the v3 Unity SDK docs; if a newer package renamed something, the compiler will point at `PicovoiceVoiceInput.cs` (it is only compiled with the define).
