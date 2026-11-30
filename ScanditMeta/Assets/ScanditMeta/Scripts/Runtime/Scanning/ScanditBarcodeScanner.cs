using System;
using System.Collections.Concurrent;
using System.Linq;
using ScanditMeta.Core.Scanning;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace ScanditMeta.Scanning
{
    /// <summary>
    /// Scans barcodes with Scandit MatrixScan through the Quest 3 passthrough camera
    /// (ScanditBridge.java, Scandit Android SDK added at build time). Scandit tracks every code in view on every
    /// frame; <see cref="TrackedCodes"/> turns that into one <see cref="BarcodeScanned"/> per code per session.
    /// Camera access is granted once from the PC, like the microphone, so no dialog needs a click:
    ///   adb shell pm grant com.mohsen.scanditmeta android.permission.CAMERA
    ///   adb shell pm grant com.mohsen.scanditmeta horizonos.permission.HEADSET_CAMERA
    /// </summary>
    public sealed class ScanditBarcodeScanner : MonoBehaviour, IBarcodeScanner
    {
        public const string CameraPermission = "android.permission.CAMERA";
        public const string HeadsetCameraPermission = "horizonos.permission.HEADSET_CAMERA";

        private readonly TrackedCodes _codes = new TrackedCodes();
        private readonly ConcurrentQueue<string> _bridgeStatus = new ConcurrentQueue<string>();
        private volatile string _latestFrameJson;
        private string _licenseKey;
        private bool _scanning;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _bridge;

        private sealed class BridgeListener : AndroidJavaProxy
        {
            private readonly ScanditBarcodeScanner _owner;

            public BridgeListener(ScanditBarcodeScanner owner)
                : base("com.mohsen.scanditmeta.scandit.ScanditBridge$Listener")
            {
                _owner = owner;
            }

            // Called on Scandit's threads: only hand the data over.
            public void onStatus(string message) => _owner._bridgeStatus.Enqueue(message);
            public void onBarcodes(string json) => _owner._latestFrameJson = json;
        }
#endif

        public string Status { get; private set; } = "Scandit scanner not started.";

        /// <summary>Calibration of the camera Scandit uses, once known (for placing things on the shelf).</summary>
        public CameraCalibration Calibration { get; private set; }

        /// <summary>Every processed frame with all tracked barcodes, on the main thread.</summary>
        public event Action<ScanditFrame> FrameTracked;

        /// <summary>data, symbology. Once per code per session.</summary>
        public event Action<string, string> BarcodeScanned;

        public void Initialize(string licenseKey)
        {
            _licenseKey = licenseKey;
            if (string.IsNullOrEmpty(licenseKey))
            {
                Status = "Scandit scanner off: no license key (see docs/setup-quest3.md).";
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            _bridge = new AndroidJavaClass("com.mohsen.scanditmeta.scandit.ScanditBridge");
            Status = HasCameraAccess()
                ? "Scandit scanner ready (MatrixScan, passthrough camera)."
                : "Scandit scanner needs camera access. Grant it once from the PC, see docs/setup-quest3.md.";
#else
            Status = "Scandit scanner only runs on the Quest 3; the editor uses the simulator.";
#endif
        }

        public void StartScanning()
        {
            _codes.Reset();
            _scanning = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_bridge == null)
            {
                return;
            }

            if (!HasCameraAccess())
            {
                Permission.RequestUserPermission(CameraPermission);
                Permission.RequestUserPermission(HeadsetCameraPermission);
                Debug.LogWarning("[ScanditMeta] " + Status);
                return;
            }

            if (Calibration == null)
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    var json = _bridge.CallStatic<string>("getCalibration", activity);
                    if (json.StartsWith("FAIL"))
                    {
                        Debug.LogWarning("[ScanditMeta] " + json);
                    }
                    else
                    {
                        Calibration = JsonUtility.FromJson<CameraCalibration>(json);
                    }
                }
            }

            _bridge.CallStatic<string>("start", _licenseKey, new BridgeListener(this));
#endif
        }

        public void StopScanning()
        {
            _scanning = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            _bridge?.CallStatic("stop");
#endif
        }

        private void Update()
        {
            while (_bridgeStatus.TryDequeue(out var message))
            {
                var problem = message.StartsWith("FAIL") || message.Contains("valid=false");
                if (problem)
                {
                    Status = "Scandit: " + message;
                    Debug.LogWarning("[ScanditMeta] Scandit: " + message);
                }
                else
                {
                    Debug.Log("[ScanditMeta] Scandit: " + message);
                }
            }

            var json = _latestFrameJson;
            if (json == null)
            {
                return;
            }

            _latestFrameJson = null;
            var frame = JsonUtility.FromJson<ScanditFrame>(json);
            FrameTracked?.Invoke(frame);

            if (!_scanning || frame.barcodes == null)
            {
                return;
            }

            var symbologies = frame.barcodes.Where(b => !string.IsNullOrEmpty(b.data))
                .GroupBy(b => b.data.Trim()).ToDictionary(g => g.Key, g => g.First().symbology);
            foreach (var code in _codes.Observe(frame.barcodes.Select(b => b.data)))
            {
                BarcodeScanned?.Invoke(code, symbologies.TryGetValue(code, out var s) ? s : "unknown");
            }
        }

        private void OnApplicationPause(bool paused)
        {
            // Scandit is not lifecycle-aware: release the camera in the background, resume a running session after.
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_bridge == null || !_scanning)
            {
                return;
            }

            if (paused)
            {
                _bridge.CallStatic("stop");
            }
            else
            {
                _bridge.CallStatic<string>("start", _licenseKey, new BridgeListener(this));
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool HasCameraAccess()
        {
            return Permission.HasUserAuthorizedPermission(CameraPermission)
                   && Permission.HasUserAuthorizedPermission(HeadsetCameraPermission);
        }
#endif
    }
}
