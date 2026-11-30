using ScanditMeta.Config;
using ScanditMeta.Core;
using UnityEngine;

namespace ScanditMeta.App
{
    /// <summary>
    /// Starts the app in whatever scene is loaded, so the scene only needs the Meta camera rig and passthrough.
    /// Nothing here needs a controller or a hand: the app is driven by voice (see docs/voice-commands.md).
    /// </summary>
    public sealed class ScanditMetaBootstrap : MonoBehaviour
    {
        public static ScanditMetaBootstrap Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStartup()
        {
            if (Instance != null)
            {
                return;
            }

            var go = new GameObject("ScanditMeta");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ScanditMetaBootstrap>();
        }

        private void Start()
        {
            var status = LicenseKey.Validate(Secrets.ScanditLicenseKey);
            var message = LicenseKey.Describe(status);
            if (status == LicenseKeyStatus.Ok)
            {
                Debug.Log("[ScanditMeta] " + message);
            }
            else
            {
                Debug.LogWarning("[ScanditMeta] " + message);
            }
        }
    }
}
