# ScanditMeta

Hands-free barcode scanning on **Meta Quest 3** with the **Scandit SDK**, built in **Unity**.

You wear the headset, look at a shelf and talk. No controllers, no hand gestures: say **"Hey Scandit"** and the app starts recording and scanning. Everything after that is voice too.

> Status: early. See the [roadmap issue #1](https://github.com/mhajari/ScanditMeta/issues/1) for what works today and what's next.

## Why
Scandit's customers scan with phones and dedicated devices. In warehouses, retail and field service, people often need both hands. A headset that scans what you look at, controlled only by voice, is a natural next form factor. This repo explores that with the same idea as the [ShelfWise Android app](https://github.com/mhajari/scanditAndroid): say your needs, scan the shelf, hear what fits.

## Repository layout
```
ScanditMeta/                      Unity 6 project (open this folder in Unity Hub)
  Assets/ScanditMeta/
    Scripts/Core/                 Plain C#, no UnityEngine: logic that CI tests
    Scripts/Runtime/              Unity code: bootstrap, microphone, voice, feedback
    Resources/ScanditMetaSecrets/ Your keys (git-ignored), see README inside
    Tests/EditMode/               NUnit tests (run in Unity and in CI)
tests/ScanditMeta.Core.Tests/     .NET project that runs the Core tests in CI
docs/                             Setup, architecture, git workflow
```

## Getting started
1. Follow **[docs/setup-quest3.md](docs/setup-quest3.md)**: Unity 6, Meta XR SDK, Quest developer mode, Scandit license key.
2. Open `ScanditMeta/` in Unity Hub.
3. Build and run on the Quest 3.

Run the logic tests without Unity:
```
dotnet test tests/ScanditMeta.Core.Tests
```

## Docs
- [Quest 3 setup](docs/setup-quest3.md)
- [Architecture](docs/architecture.md)
- [Git workflow](docs/git-workflow.md)

## Keys
Never commit keys. The Scandit license key goes in `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/scandit-license.txt`, which git ignores.
