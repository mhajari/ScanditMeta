# Setup: Unity + Meta Quest 3 + Scandit

This takes about 30 minutes the first time. Steps marked **(headset)** need the Quest 3 in your hands.

The Unity project in this repo is already configured for the Quest 3 (Meta XR SDK, OpenXR with the Meta feature, URP, Android, passthrough, `Main` scene), so you don't set anything up inside Unity.

## 1. Accounts and keys
1. **Scandit license key**: sign in at https://ssl.scandit.com, open *Licenses*, create a trial (or use your existing) key for **Android**. If the key is tied to an app id, it must be `com.mohsen.scanditmeta`.
2. **Meta developer account**: https://developers.meta.com/horizon/ . Create an organization (needed for developer mode).

## 2. Put the Quest 3 in developer mode (headset)
1. Install the **Meta Horizon** app on your phone and pair the headset.
2. In the app: *Devices > your Quest 3 > Headset settings > Developer mode > On*.
3. Restart the headset.
4. Connect the headset to your PC with a USB-C data cable, put it on and accept **Allow USB debugging** (tick *Always allow*).
5. Check on the PC: `adb devices` should list the headset. (`adb` comes with Unity's Android module, or install *Android platform-tools*.)
6. Update the headset to the latest Horizon OS (*Settings > General > Software update*). Camera access for apps needs Horizon OS v74 or newer, and a **Quest 3 or 3S** (older headsets don't give apps the cameras).

## 3. Install Unity and open the project
1. Install **Unity Hub**, then **Unity 6000.4** with the **Android Build Support** module, including *OpenJDK* and *Android SDK & NDK Tools*.
2. In Unity Hub: *Add > Add project from disk* and pick the `ScanditMeta` folder inside this repo.
3. The first open imports the Meta XR SDK and takes several minutes. The build platform is already **Android** and the package name is `com.mohsen.scanditmeta`.
4. Optional check: *Meta > Tools > Project Setup Tool*, **Android** tab. It should show nothing required; if it lists fixes, click **Fix All**.

## 4. Scandit license key
Create `ScanditMeta/Assets/ScanditMeta/Resources/ScanditMetaSecrets/scandit-license.txt` and paste the key on one line. Git ignores it. On start the log says `Scandit license key loaded.` or explains what's wrong.

The Scandit Android SDK itself is not in the repo: the build downloads it from Maven Central (`com.scandit.datacapture:core` and `:barcode`, see `Editor/ScanditAndroidBuild.cs`).

## 5. Voice (wake word and commands)
In Unity: **ScanditMeta > Download Whisper Model** (once). Speech is then recognised on the headset with Whisper; no account is needed. Details, and the optional Picovoice engine: [voice-commands.md](voice-commands.md).

## 6. Build and run (headset)
1. Headset connected and awake, *File > Build Profiles > Android > Run Device*: pick the Quest 3.
2. **Build And Run**. The app opens on the headset.
3. First install only: grant the microphone and cameras from the PC, so you never have to click a pop-up in the headset:
   ```
   adb shell pm grant com.mohsen.scanditmeta android.permission.RECORD_AUDIO
   adb shell pm grant com.mohsen.scanditmeta android.permission.CAMERA
   adb shell pm grant com.mohsen.scanditmeta horizonos.permission.HEADSET_CAMERA
   ```
4. The app says (and shows) *"Ready. Say Hey Scandit to start."*
5. Read logs on the PC: `adb logcat -s Unity ScanditBridge` (look for lines with `[ScanditMeta]`).

## Troubleshooting
- **Headset not listed by `adb devices`**: try another cable (must carry data), re-accept USB debugging inside the headset.
- **Black screen instead of passthrough**: run the Project Setup Tool, and check the `Main` scene still has the camera rig with its passthrough layer.
- **Nothing happens when you say "Hey Scandit"**: check the log for `Whisper:` (model missing?) and for `Whisper heard "..."` lines, which show what it understood. With the optional Picovoice engine, look for `Picovoice:`.
- **"No Scandit license key"**: the file must be named exactly `scandit-license.txt`, in the folder above.
- **"Scandit scanner needs camera access"**: run the two camera `adb shell pm grant` lines above, then restart the app.
- **No codes are scanned**: `adb logcat -s ScanditBridge` should show `Camera state: ON`, `Frames received` and `License/context status: ... valid=true`. If the license is invalid, check that its app id is `com.mohsen.scanditmeta`. Codes are read best from 30 to 60 cm.
- **App closes right after it starts, or doesn't start**: Quest Link (from the Meta Quest Link app on the PC) takes over the headset, and an open system dialog such as the cast/record picker blocks app launches. Disconnect Link in the headset's Quick Settings (or quit the PC app), close the dialog, and start the app again. Keep the USB cable connected for `adb`.
