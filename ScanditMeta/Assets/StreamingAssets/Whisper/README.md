# Whisper speech model

The headset transcribes speech on device with OpenAI Whisper (`whisper.unity`, whisper.cpp). It needs one model file here:

- `ggml-base.en.bin` (~148 MB, English)

It is too big for git, so it's ignored. Get it once from Unity: **ScanditMeta > Download Whisper Model** (downloads from https://huggingface.co/ggerganov/whisper.cpp). An Android build stops with a message if it's missing.

See [docs/voice-commands.md](../../../../docs/voice-commands.md).
