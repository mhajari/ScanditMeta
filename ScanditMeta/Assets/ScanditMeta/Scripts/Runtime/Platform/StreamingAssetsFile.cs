using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace ScanditMeta.Platform
{
    /// <summary>
    /// On Android, StreamingAssets live inside the APK and native libraries (Picovoice) can't open them
    /// by path. This copies a file to persistentDataPath once and returns a normal file path.
    /// </summary>
    public static class StreamingAssetsFile
    {
        public static IEnumerator CopyToPersistent(string relativePath, Action<string> onDone)
        {
            var target = Path.Combine(Application.persistentDataPath, relativePath);
            var source = Path.Combine(Application.streamingAssetsPath, relativePath);

#if UNITY_ANDROID && !UNITY_EDITOR
            using (var request = UnityWebRequest.Get(source))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("[ScanditMeta] Missing StreamingAssets/" + relativePath + ": " + request.error);
                    onDone?.Invoke(null);
                    yield break;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, request.downloadHandler.data);
            }

            onDone?.Invoke(target);
#else
            yield return null;
            onDone?.Invoke(File.Exists(source) ? source : null);
#endif
        }
    }
}
