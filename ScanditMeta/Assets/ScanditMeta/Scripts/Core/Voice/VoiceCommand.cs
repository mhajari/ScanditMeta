using System;
using System.Collections.Generic;

namespace ScanditMeta.Core.Voice
{
    /// <summary>Everything the user can ask for. The app has no other input.</summary>
    public enum VoiceCommand
    {
        StartScanning,
        StopScanning,
        Confirm,
        Cancel,
        Repeat,
        Help
    }

    /// <summary>Maps Picovoice Rhino intent names (see voice/scandit-commands.yml) to commands.</summary>
    public static class VoiceIntents
    {
        private static readonly Dictionary<string, VoiceCommand> ByIntent =
            new Dictionary<string, VoiceCommand>(StringComparer.OrdinalIgnoreCase)
            {
                { "startScanning", VoiceCommand.StartScanning },
                { "stopScanning", VoiceCommand.StopScanning },
                { "confirm", VoiceCommand.Confirm },
                { "cancel", VoiceCommand.Cancel },
                { "repeat", VoiceCommand.Repeat },
                { "help", VoiceCommand.Help }
            };

        /// <summary>All intent names the Rhino context must define.</summary>
        public static IEnumerable<string> IntentNames => ByIntent.Keys;

        public static bool TryFromIntent(string intent, out VoiceCommand command)
        {
            command = default;
            return !string.IsNullOrWhiteSpace(intent) && ByIntent.TryGetValue(intent.Trim(), out command);
        }
    }
}
