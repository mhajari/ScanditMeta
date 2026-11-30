using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace ScanditMeta.EditorTools
{
    /// <summary>
    /// Prepares the generated Android (Gradle) project for the Scandit bridge, so no Gradle template or
    /// hand-edited manifest has to be kept in sync (Meta's Project Setup Tool regenerates the main manifest):
    /// adds the Scandit Android SDK from Maven Central and the camera permissions the bridge needs.
    /// </summary>
    public sealed class ScanditAndroidBuild : IPostGenerateGradleAndroidProject
    {
        public const string ScanditVersion = "8.7.2";

        private static readonly string[] Permissions =
        {
            "android.permission.CAMERA",
            "horizonos.permission.HEADSET_CAMERA",
            "android.permission.INTERNET",
        };

        private const string Marker = "// Scandit SDK (added by ScanditAndroidBuild)";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            AddDependencies(Path.Combine(unityLibraryPath, "build.gradle"));
            AddPermissions(Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml"));
        }

        private static void AddDependencies(string gradlePath)
        {
            if (!File.Exists(gradlePath))
            {
                Debug.LogError("[ScanditMeta] build.gradle not found at " + gradlePath);
                return;
            }

            if (File.ReadAllText(gradlePath).Contains(Marker))
            {
                return;
            }

            File.AppendAllText(gradlePath,
                "\n" + Marker + "\ndependencies {\n" +
                "    implementation 'com.scandit.datacapture:core:" + ScanditVersion + "'\n" +
                "    implementation 'com.scandit.datacapture:barcode:" + ScanditVersion + "'\n" +
                "}\n");
            Debug.Log("[ScanditMeta] Added Scandit " + ScanditVersion + " to " + gradlePath);
        }

        private static void AddPermissions(string manifestPath)
        {
            if (!File.Exists(manifestPath))
            {
                Debug.LogError("[ScanditMeta] AndroidManifest.xml not found at " + manifestPath);
                return;
            }

            var xml = File.ReadAllText(manifestPath);
            var changed = false;
            foreach (var permission in Permissions)
            {
                if (Regex.IsMatch(xml, "android:name=\"" + Regex.Escape(permission) + "\""))
                {
                    continue;
                }

                var element = "  <uses-permission android:name=\"" + permission + "\" />\n";
                var applicationStart = xml.IndexOf("<application", System.StringComparison.Ordinal);
                xml = applicationStart >= 0
                    ? xml.Insert(applicationStart, element)
                    : xml.Replace("</manifest>", element + "</manifest>");
                changed = true;
            }

            if (changed)
            {
                File.WriteAllText(manifestPath, xml);
            }
        }
    }
}
