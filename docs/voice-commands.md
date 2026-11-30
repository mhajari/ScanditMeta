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
```
Microphone ─► MicrophoneFrameSource (16 kHz frames) ─┬─► Porcupine: "Hey Scandit"? ─┐
                                                       ├─► Rhino: which command?  ─────┼─► VoiceSession (state machine) ─► recorder, scanner, speech
                                                       └─► SessionRecorder (WAV)       ┘
```
- **Porcupine** (wake word) and **Rhino** (speech-to-intent) are from Picovoice. They run **offline on the headset**, so always-on listening sends no audio anywhere.
- `VoiceSession` (Core) decides what happens. It has no Unity code and is unit-tested in CI.
- Saved sessions: `Recordings/session-YYYYMMDD-HHMMSS.wav` + `.json` (duration, scanned codes) in the app's files folder. Copy them to the PC with:
  ```
  adb pull /sdcard/Android/data/com.mohsen.scanditmeta/files/Recordings
  ```

## One-time setup (about 20 minutes)

### 1. Picovoice account and AccessKey
1. Sign up at https://console.picovoice.ai (free tier for personal projects).
2. Copy your **AccessKey** into `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/picovoice-access-key.txt` (one line, git-ignored).

### 2. Train "Hey Scandit" (Porcupine)
1. Console > **Porcupine** > type `Hey Scandit`, language English. Test it in the browser with your voice.
2. **Train** for platform **Android** (and also **Windows**/macOS if you want it in the Unity Editor).
3. Rename the download to `hey-scandit_android.ppn` and put it in `ScanditMeta/Assets/StreamingAssets/Picovoice/`.

### 3. Train the commands (Rhino)
1. Console > **Rhino** > *Create context* > import [`voice/scandit-commands.yml`](../voice/scandit-commands.yml).
2. Try the phrases in the browser test, then **Train** for **Android**.
3. Rename to `scandit-commands_android.rhn`, same folder as above.

### 4. Add the Picovoice Unity package
1. Download the latest **Picovoice** `.unitypackage` from https://github.com/Picovoice/picovoice/tree/master/sdk/unity (it contains Porcupine and Rhino; don't import the separate Porcupine and Rhino packages as well, they duplicate files).
2. Unity: *Assets > Import Package > Custom Package...*, import everything.
3. *Player Settings > Other Settings > Scripting Define Symbols* (Android, and Windows/Mac for the editor): add `SCANDITMETA_PICOVOICE`. This switches on `Integrations/Picovoice/PicovoiceVoiceInput.cs`.

### 5. Microphone permission without touching anything
Android asks with a pop-up that needs a click. Grant it once from your PC instead (after the first install):
```
adb shell pm grant com.mohsen.scanditmeta android.permission.RECORD_AUDIO
```
The app waits until access is granted, then says *"Ready. Say Hey Scandit to start."*

## Developing without the headset
Press Play in Unity, open **Window > ScanditMeta > Voice Simulator** and type what you would say ("Hey Scandit, stop", "confirm"...). It goes through the same phrase matching and state machine as the real thing. You can also pretend a barcode was scanned. This is a developer tool only; the app on the headset is voice-only.

## Not verified yet
- Written without a Quest 3 or Unity in the loop. The state machine, phrase matching, resampling and WAV writing are tested in CI; the Unity and Android code is not.
- Android text-to-speech on Horizon OS: if the headset has no TTS engine, the log says so and you get sounds + the text panel. A Meta Voice SDK voice is a possible follow-up.
- Picovoice API names match the v3 Unity SDK docs; if a newer package renamed something, the compiler will point at `PicovoiceVoiceInput.cs`.
