# Picovoice models

Put the trained model files here, named exactly like this (rename the downloads):

| File | From | Platform |
|---|---|---|
| `hey-scandit_android.ppn` | Porcupine wake word "Hey Scandit", platform **Android** | Quest 3 |
| `scandit-commands_android.rhn` | Rhino context from `voice/scandit-commands.yml`, platform **Android** | Quest 3 |
| `hey-scandit_windows.ppn` / `scandit-commands_windows.rhn` | same, platform **Windows** (or `_mac`, `_linux`) | Unity Editor (optional) |

How to make them: see `docs/voice-commands.md`. Model files are tied to your Picovoice account, so git ignores them here.
