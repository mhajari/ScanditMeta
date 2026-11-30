using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace ScanditMeta.Platform
{
    /// <summary>
    /// Android asks for microphone access with a system dialog, which needs a click.
    /// To stay hands-free, grant it once from the PC instead (docs/voice-commands.md):
    ///   adb shell pm grant com.mohsen.scanditmeta android.permission.RECORD_AUDIO
    /// The dialog is still shown as a fallback, and we wait until access is granted.
    /// </summary>
    public static class MicrophonePermission
    {
        public static bool IsGranted
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return Permission.HasUserAuthorizedPermission(Permission.Microphone);
#else
                return true;
#endif
            }
        }

        public static IEnumerator WaitUntilGranted(Action onWaiting)
        {
            if (IsGranted)
            {
                yield break;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            Permission.RequestUserPermission(Permission.Microphone);
#endif
            onWaiting?.Invoke();
            while (!IsGranted)
            {
                yield return new WaitForSeconds(1f);
            }
        }
    }
}
