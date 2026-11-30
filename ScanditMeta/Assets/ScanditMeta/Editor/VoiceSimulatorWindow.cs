using ScanditMeta.App;
using ScanditMeta.Scanning;
using UnityEditor;
using UnityEngine;

namespace ScanditMeta.EditorTools
{
    /// <summary>
    /// Development tool: type what you would say to the headset and the app reacts as if it heard it.
    /// Window > ScanditMeta > Voice Simulator, while in Play mode.
    /// </summary>
    public sealed class VoiceSimulatorWindow : EditorWindow
    {
        private static readonly string[] Examples =
        {
            "Hey Scandit", "Hey Scandit, stop", "confirm", "cancel", "Hey Scandit, cancel", "repeat", "Hey Scandit, help"
        };

        private string _phrase = "Hey Scandit";
        private string _barcode = "4006381333931";

        [MenuItem("Window/ScanditMeta/Voice Simulator")]
        private static void Open()
        {
            GetWindow<VoiceSimulatorWindow>("Voice Simulator");
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void OnGUI()
        {
            var app = ScanditMetaBootstrap.Instance;
            if (!Application.isPlaying || app == null || app.Session == null || app.Simulator == null)
            {
                EditorGUILayout.HelpBox("Press Play, then type what you would say.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("State", app.Session.State.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Last message", app.Session.LastMessage ?? "-", EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Say", EditorStyles.boldLabel);
            _phrase = EditorGUILayout.TextField(_phrase);
            if (GUILayout.Button("Speak") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return))
            {
                app.Simulator.Say(_phrase);
            }

            foreach (var example in Examples)
            {
                if (GUILayout.Button("\"" + example + "\""))
                {
                    app.Simulator.Say(example);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pretend the camera saw a barcode", EditorStyles.boldLabel);
            _barcode = EditorGUILayout.TextField(_barcode);
            if (GUILayout.Button("Scan") && app.Scanner is NoBarcodeScanner simulated)
            {
                simulated.Simulate(_barcode);
            }
        }
    }
}
