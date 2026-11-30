using ScanditMeta.Core;
using UnityEngine;

namespace ScanditMeta.Config
{
    /// <summary>
    /// Loads keys from Assets/ScanditMeta/Resources/ScanditMetaSecrets/ (git-ignored).
    /// Each key is a one-line .txt file, so it is packed into the APK but never into git.
    /// </summary>
    public static class Secrets
    {
        public const string Folder = "ScanditMetaSecrets";
        public const string ScanditLicenseFile = "scandit-license";

        public static string Read(string fileNameWithoutExtension)
        {
            var asset = Resources.Load<TextAsset>(Folder + "/" + fileNameWithoutExtension);
            return asset == null ? string.Empty : asset.text;
        }

        public static string ScanditLicenseKey => LicenseKey.Normalize(Read(ScanditLicenseFile));
    }
}
