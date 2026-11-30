namespace ScanditMeta.Core
{
    /// <summary>Result of checking a Scandit license key before handing it to the SDK.</summary>
    public enum LicenseKeyStatus
    {
        Ok,
        Missing,
        TooShort,
        ContainsWhitespace
    }

    /// <summary>
    /// Checks a Scandit license key read from a local, git-ignored file.
    /// The SDK only says "No license key provided" for a bad key, so we give a clearer message first.
    /// </summary>
    public static class LicenseKey
    {
        /// <summary>Real Scandit keys are long base64 strings; anything shorter is a copy-paste mistake.</summary>
        public const int MinimumLength = 64;

        /// <summary>Removes surrounding whitespace, a UTF-8 byte order mark and wrapping quotes.</summary>
        public static string Normalize(string raw)
        {
            if (raw == null)
            {
                return string.Empty;
            }

            var key = raw.Trim().TrimStart('﻿').Trim();
            if (key.Length >= 2 && key[0] == '"' && key[key.Length - 1] == '"')
            {
                key = key.Substring(1, key.Length - 2).Trim();
            }

            return key;
        }

        public static LicenseKeyStatus Validate(string raw)
        {
            var key = Normalize(raw);
            if (key.Length == 0)
            {
                return LicenseKeyStatus.Missing;
            }

            foreach (var c in key)
            {
                if (char.IsWhiteSpace(c))
                {
                    return LicenseKeyStatus.ContainsWhitespace;
                }
            }

            return key.Length < MinimumLength ? LicenseKeyStatus.TooShort : LicenseKeyStatus.Ok;
        }

        /// <summary>A sentence the app can show and speak when the key is not usable.</summary>
        public static string Describe(LicenseKeyStatus status)
        {
            switch (status)
            {
                case LicenseKeyStatus.Ok:
                    return "Scandit license key loaded.";
                case LicenseKeyStatus.Missing:
                    return "No Scandit license key. Add it to the secrets file, see the setup guide.";
                case LicenseKeyStatus.TooShort:
                    return "The Scandit license key looks cut off. Copy the whole key again.";
                case LicenseKeyStatus.ContainsWhitespace:
                    return "The Scandit license key contains spaces or line breaks. Paste it on one line.";
                default:
                    return "Unknown license key state.";
            }
        }
    }
}
