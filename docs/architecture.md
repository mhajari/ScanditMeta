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

## Planned shape
```
 Microphone (16 kHz) ──► Wake word "Hey Scandit" ──► Session state machine ──► Feedback (speech, earcons, panel)
                    └──► Voice commands ─────────┘        │
                    └──► Recorder (WAV)  ◄────────────────┤
 Passthrough camera ──► Scandit decoder ──► scanned codes ┘
```
Each arrow on the left is an interface, so the editor can swap in simulations.
