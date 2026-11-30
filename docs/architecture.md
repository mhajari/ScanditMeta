# Architecture

## Principles
- **Voice is the only input.** No controller, hand-tracking or gaze-and-pinch code paths. Every feature is reachable with a spoken command, and every result is spoken back, with a head-following text panel as backup.
- **Core is plain C#.** Anything that is logic (state machines, matching, file formats, rules) lives in `Scripts/Core` with `noEngineReferences: true`. It is unit-tested by CI with plain .NET, so most bugs are caught without a headset.
- **Runtime is thin.** `Scripts/Runtime` adapts Unity and Android (microphone, text-to-speech, Scandit, passthrough) to interfaces the Core logic calls.
- **No scene wiring.** `ScanditMetaBootstrap` creates everything at startup, so the scene only holds Meta's camera rig and passthrough.
- **Keys stay local.** Loaded from `Resources/ScanditMetaSecrets/` (git-ignored).

## Current components
| Component | Where | What |
|---|---|---|
| `LicenseKey` | Core | Validates the Scandit key and explains problems in plain words |
| `Secrets` | Runtime/Config | Reads local key files |
| `ScanditMetaBootstrap` | Runtime/App | Composition root, created automatically on scene load |
| `VoiceSession` | Core/Session | State machine Idle → Recording → Reviewing → Idle; decides everything |
| `VoicePrompts` | Core/Session | Every sentence the app speaks |
| `PhraseMatcher`, `VoiceIntents` | Core/Voice | Text or Rhino intent → `VoiceCommand` |
| `FrameChunker`, `WavEncoder`, `SessionRecord` | Core/Audio, Core/Session | Resample to 16 kHz frames, write WAV and JSON |
| `MicrophoneFrameSource` | Runtime/Audio | Single owner of the microphone, fans frames out |
| `SessionRecorder` | Runtime/Audio | Keeps frames while recording, saves WAV + JSON |
| `IVoiceInput`, `VoiceInputRegistry` | Runtime/Voice | Pluggable voice engines |
| `SpeechSegmenter` | Core/Audio | Voice activity detection: cuts the microphone stream into utterances |
| `UtteranceInterpreter` | Core/Voice | Transcript → wake word / command / ignored, for every speech-to-text engine |
| `WhisperVoiceInput` | Integrations/Whisper | Default engine: Whisper `base.en` on the headset, no account |
| `PicovoiceVoiceInput` | Integrations/Picovoice | Optional engine (`SCANDITMETA_PICOVOICE`): Porcupine wake word + Rhino commands |
| `WhisperModel` | Editor | Downloads the Whisper model; stops Android builds without it |
| `SimulatedVoiceInput` + Voice Simulator window | Runtime/Voice, Editor | Type phrases instead of speaking (editor only) |
| `AndroidTextToSpeech`, `CuePlayer`, `StatusPanel` | Runtime/Feedback | Speech, tones, head-following text |
| `IBarcodeScanner` | Runtime/Scanning | What the session needs from a scanner: start, stop, one event per code |
| `ScanditBarcodeScanner` | Runtime/Scanning | Scandit MatrixScan on the passthrough camera (headset only) |
| `ScanditBridge.java` | Plugins/Android | Runs Scandit's Android SDK; sends tracked barcodes and camera calibration to Unity |
| `TrackedCodes` | Core/Scanning | Turns "every code in view, every frame" into "each code once per session" |
| `NoBarcodeScanner` | Runtime/Scanning | Editor stand-in; the Voice Simulator window fakes scans through it |
| `ScanditAndroidBuild` | Editor | Adds the Scandit SDK (Maven) and camera permissions to the generated Android project |
| `SessionEffects` | Runtime/App | Carries out what `VoiceSession` decides |

Voice engines live in `Integrations/` and register themselves with `VoiceInputRegistry` before the first scene loads, so the Runtime never references them. `WhisperVoiceInput` has its own assembly (`ScanditMeta.Whisper`, referencing the `whisper.unity` package) and is registered unless `SCANDITMETA_PICOVOICE` is set.

Why `PicovoiceVoiceInput` is outside the Runtime assembly: the Picovoice Unity package has no assembly definition, so code that uses it must compile in `Assembly-CSharp`. It registers itself with `VoiceInputRegistry` before the first scene loads, and the Runtime never references it directly.

## Scanning with Scandit
Scandit has no Unity SDK, so the app uses its **Android SDK** through a small Java plugin.

```
 Quest 3 passthrough camera 50 (left, 1280×1280, ~30 fps)
   └─► Scandit Camera (WORLD_FACING) ─► MatrixScan / BarcodeBatch ─► ScanditBridge.java
          ─► JSON per frame (codes, corners, capture time) ─► ScanditBarcodeScanner (main thread)
          ─► TrackedCodes: new codes only ─► BarcodeScanned ─► VoiceSession
```
- Scandit opens the passthrough camera itself through Android's camera API; Meta's Passthrough Camera API is not needed. Tested on a Quest 3: 14 different EAN-13 codes on one shelf tracked, 13 within a second.
- The camera runs only while a session is recording, and is released when the app is paused (Scandit is not lifecycle-aware).
- Each frame also carries the barcode corners and capture time, and the bridge reports the camera's intrinsics and lens pose. Nothing uses them yet; they are what places feedback on the shelf in the spatial feedback milestone.

## Planned shape
```
 Microphone (16 kHz) ──► Wake word "Hey Scandit" ──► Session state machine ──► Feedback (speech, earcons, panel)
                    └──► Voice commands ─────────┘        │
                    └──► Recorder (WAV)  ◄────────────────┤
 Passthrough camera ──► Scandit decoder ──► scanned codes ┘
```
Each arrow on the left is an interface, so the editor can swap in simulations.
