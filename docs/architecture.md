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
| `PicovoiceVoiceInput` | Integrations/Picovoice | Porcupine wake word + Rhino commands, offline |
| `SimulatedVoiceInput` + Voice Simulator window | Runtime/Voice, Editor | Type phrases instead of speaking (editor only) |
| `AndroidTextToSpeech`, `CuePlayer`, `StatusPanel` | Runtime/Feedback | Speech, tones, head-following text |
| `IBarcodeScanner`, `NoBarcodeScanner` | Runtime/Scanning | Placeholder until the Scandit bridge |
| `SessionEffects` | Runtime/App | Carries out what `VoiceSession` decides |

Why `PicovoiceVoiceInput` is outside the Runtime assembly: the Picovoice Unity package has no assembly definition, so code that uses it must compile in `Assembly-CSharp`. It registers itself with `VoiceInputRegistry` before the first scene loads, and the Runtime never references it directly.

## Planned shape
```
 Microphone (16 kHz) ──► Wake word "Hey Scandit" ──► Session state machine ──► Feedback (speech, earcons, panel)
                    └──► Voice commands ─────────┘        │
                    └──► Recorder (WAV)  ◄────────────────┤
 Passthrough camera ──► Scandit decoder ──► scanned codes ┘
```
Each arrow on the left is an interface, so the editor can swap in simulations.
