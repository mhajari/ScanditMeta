# ScanditMeta

Hands-free barcode scanning on **Meta Quest 3** with the **Scandit SDK**, built in **Unity**.

You wear the headset, look at a shelf and talk. No controllers, no hand gestures: say **"Hey Scandit"** and the app starts recording and scanning. Everything after that is voice too.

| Say | What happens |
|---|---|
| "Hey Scandit" | Starts recording and scanning |
| "Hey Scandit, stop" | Stops and reads back what was captured |
| "Confirm" / "Cancel" | Saves or discards it |
| "Repeat" / "Hey Scandit, help" | Says the last message again / lists commands |

Full list and setup: [docs/voice-commands.md](docs/voice-commands.md).

While a session records, **Scandit MatrixScan** reads every barcode in view through the headset's passthrough camera, and each code is added once.

> Status: early. See the [roadmap issue #1](https://github.com/mhajari/ScanditMeta/issues/1) for what works today and what's next.

## Why
Scandit's customers scan with phones and dedicated devices. In warehouses, retail and field service, people often need both hands. A headset that scans what you look at, controlled only by voice, is a natural next form factor. This repo explores that with the same idea as the [ShelfWise Android app](https://github.com/mhajari/scanditAndroid): say your needs, scan the shelf, hear what fits.

## Repository layout
```
ScanditMeta/                      Unity 6000.4 project, set up for Quest 3 (open this folder in Unity Hub)
  Assets/ScanditMeta/
    Scripts/Core/                 Plain C#, no UnityEngine: logic that CI tests
    Scripts/Runtime/              Unity code: bootstrap, microphone, voice, recorder, scanner, feedback
    Plugins/Android/              Scandit bridge (Java): MatrixScan on the passthrough camera
    Integrations/Whisper/         Default voice engine: on-device Whisper (no account)
    Integrations/Picovoice/       Optional voice engine (needs the Picovoice package and a define)
    Editor/                       Voice Simulator window, Android build step that adds the Scandit SDK
    Resources/ScanditMetaSecrets/ Your keys (git-ignored), see README inside
    Tests/EditMode/               NUnit tests (run in Unity and in CI)
  Assets/StreamingAssets/Whisper/    Whisper speech model (downloaded from Unity, git-ignored)
  Assets/StreamingAssets/Picovoice/  Optional: your trained Picovoice models
tests/ScanditMeta.Core.Tests/     .NET project that runs the Core tests in CI
voice/scandit-commands.yml        Rhino context: the command phrases
docs/                             Setup, architecture, git workflow
```

## Getting started
1. Follow **[docs/setup-quest3.md](docs/setup-quest3.md)**: Unity 6000.4, Quest developer mode, Scandit license key, camera and microphone access.
2. In Unity: **ScanditMeta > Download Whisper Model** (once, ~148 MB). Details in [docs/voice-commands.md](docs/voice-commands.md).
3. Open `ScanditMeta/` in Unity Hub, build and run on the Quest 3, say "Hey Scandit" and look at some barcodes.

Run the logic tests without Unity:
```
dotnet test tests/ScanditMeta.Core.Tests
```

## Docs
- [Quest 3 setup](docs/setup-quest3.md)
- [Voice commands](docs/voice-commands.md)
- [Architecture](docs/architecture.md)
- [Git workflow](docs/git-workflow.md)

## Keys
Never commit keys. They go in `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/` (git-ignored): `scandit-license.txt`, and `picovoice-access-key.txt` if you use the optional Picovoice engine. Voice with Whisper needs no key.
