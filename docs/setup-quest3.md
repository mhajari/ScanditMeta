# Setup: Unity + Meta Quest 3 + Scandit

This takes about an hour the first time. Steps marked **(headset)** need the Quest 3 in your hands.

## 1. Accounts and keys
1. **Scandit license key**: sign in at https://ssl.scandit.com, open *Licenses*, create a trial (or use your existing) key for **Android**. The app id must match the Unity *Package Name* below (`com.mohsen.scanditmeta`), or create the key for that id.
2. **Meta developer account**: https://developers.meta.com/horizon/ . Create an organization (needed for developer mode).

## 2. Put the Quest 3 in developer mode (headset)
1. Install the **Meta Horizon** app on your phone and pair the headset.
2. In the app: *Devices > your Quest 3 > Headset settings > Developer mode > On*.
3. Restart the headset.
4. Connect the headset to your PC with a USB-C data cable, put it on and accept **Allow USB debugging** (tick *Always allow*).
5. Check on the PC: `adb devices` should list the headset. (`adb` comes with Unity's Android module, or install *Android platform-tools*.)
6. Update the headset to the latest Horizon OS (*Settings > General > Software update*). The passthrough camera access we use later needs Horizon OS v74 or newer.

## 3. Install Unity
1. Install **Unity Hub**, then **Unity 6 LTS (6000.0.x)** with the **Android Build Support** module, including *OpenJDK* and *Android SDK & NDK Tools*.
2. In Unity Hub: *Add > Add project from disk* and pick the `ScanditMeta` folder inside this repo. If Hub says the editor version differs, choose your installed 6000.0.x version.

## 4. Add the Meta XR SDK
1. In Unity: *Window > Package Manager*, *My Assets* (or the Asset Store page), add **Meta XR Core SDK** (or *Meta XR All-in-One SDK*).
2. When asked, let it enable the **OpenXR / Oculus** XR plug-in and restart the editor.
3. Open *Meta > Tools > Project Setup Tool*, select the **Android** tab and click **Fix All**, then **Apply All**.

## 5. Project settings
*File > Build Profiles* (or *Build Settings*): switch the platform to **Android**. Then in *Player Settings > Android*:
- *Package Name*: `com.mohsen.scanditmeta`
- *Minimum API Level*: Android 10 (API 29) or higher (Meta's tool may set 32)
- *Scripting Backend*: IL2CPP, *Target Architectures*: ARM64 only
- *Microphone Usage Description*: "Listens for 'Hey Scandit' and voice commands."

## 6. Scene
1. *File > New Scene*, save it as `Assets/Scenes/Main.unity`, add it to the build list.
2. *Meta > Tools > Building Blocks*: add **Camera Rig** and **Passthrough**.
3. That's all. The app's own objects are created at startup by `ScanditMetaBootstrap`, so you never wire buttons or controllers.

## 7. Scandit license key
Create `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/scandit-license.txt` and paste the key on one line. Git ignores it. On start the log says `Scandit license key loaded.` or explains what's wrong.

## 8. Voice (wake word and commands)
Follow [voice-commands.md](voice-commands.md) > *One-time setup*: Picovoice AccessKey, train "Hey Scandit" and the commands, import the Picovoice package, add the `SCANDITMETA_PICOVOICE` define.

## 9. Build and run (headset)
1. Headset connected and awake, *Build Profiles > Run Device*: pick the Quest 3.
2. **Build And Run**. The app opens on the headset.
3. First install only: grant the microphone from the PC so you never have to click the pop-up:
   `adb shell pm grant com.mohsen.scanditmeta android.permission.RECORD_AUDIO`
4. The app says (and shows) *"Ready. Say Hey Scandit to start."*
5. Read logs on the PC: `adb logcat -s Unity` (look for lines with `[ScanditMeta]`).

## Troubleshooting
- **Headset not listed by `adb devices`**: try another cable (must carry data), re-accept USB debugging inside the headset.
- **Black screen instead of passthrough**: run Project Setup Tool again, and check the Passthrough building block is in the scene.
- **Nothing happens when you say "Hey Scandit"**: check the log for `Picovoice:`; it names the missing key, model file or define.
- **"No Scandit license key"**: the file must be named exactly `scandit-license.txt`, in the folder above.
