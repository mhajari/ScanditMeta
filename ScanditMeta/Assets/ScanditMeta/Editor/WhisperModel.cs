using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Networking;

namespace ScanditMeta.EditorTools
{
    /// <summary>
    /// The Whisper speech model is too big for git (~148 MB), so it is downloaded once into
    /// StreamingAssets/Whisper/ (git-ignored) from whisper.cpp's official model repository,
    /// and Android builds stop with a clear message when it's missing.
    /// </summary>
    public sealed class WhisperModel : IPreprocessBuildWithReport
    {
        public const string FileName = "ggml-base.en.bin";
        public const string Url = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/" + FileName;

        public static string LocalPath => Path.Combine(Application.streamingAssetsPath, "Whisper", FileName);

        public int callbackOrder => 0;

        [MenuItem("ScanditMeta/Download Whisper Model")]
        public static void Download()
        {
            if (File.Exists(LocalPath) && new FileInfo(LocalPath).Length > 100_000_000)
            {
                Debug.Log("[ScanditMeta] Whisper model already present: " + LocalPath);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(LocalPath));
            var partial = LocalPath + ".part";
            var request = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerFile(partial) { removeFileOnAbort = true },
            };
            var operation = request.SendWebRequest();
            Debug.Log("[ScanditMeta] Downloading Whisper model (~148 MB) from " + Url);

            EditorApplication.CallbackFunction poll = null;
            poll = () =>
            {
                if (!operation.isDone)
                {
                    var cancelled = EditorUtility.DisplayCancelableProgressBar("Whisper model",
                        $"Downloading {FileName}... {request.downloadedBytes / 1_000_000} MB", operation.progress);
                    if (cancelled)
                    {
                        request.Abort();
                    }

                    return;
                }

                EditorApplication.update -= poll;
                EditorUtility.ClearProgressBar();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    if (File.Exists(LocalPath))
                    {
                        File.Delete(LocalPath);
                    }

                    File.Move(partial, LocalPath);
                    AssetDatabase.Refresh();
                    Debug.Log("[ScanditMeta] Whisper model saved to " + LocalPath);
                }
                else
                {
                    Debug.LogError("[ScanditMeta] Whisper model download failed: " + request.error);
                }

                request.Dispose();
            };
            EditorApplication.update += poll;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
#if !SCANDITMETA_PICOVOICE
            if (report.summary.platform == BuildTarget.Android && !File.Exists(LocalPath))
            {
                throw new BuildFailedException(
                    "The Whisper speech model is missing (StreamingAssets/Whisper/" + FileName + "). " +
                    "Use ScanditMeta > Download Whisper Model, then build again.");
            }
#endif
        }
    }
}
