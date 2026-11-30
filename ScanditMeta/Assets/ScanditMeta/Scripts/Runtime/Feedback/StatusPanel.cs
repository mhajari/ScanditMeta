using ScanditMeta.Core.Session;
using UnityEngine;

namespace ScanditMeta.Feedback
{
    /// <summary>
    /// A small text panel that floats in front of the user and lazily follows the head.
    /// Backup for spoken feedback; nothing on it is clickable.
    /// </summary>
    public sealed class StatusPanel : MonoBehaviour
    {
        private const float Distance = 1.2f;
        private const float BelowEyes = 0.25f;
        private const float FollowSpeed = 2.5f;

        private TextMesh _state;
        private TextMesh _message;
        private TextMesh _hint;
        private Transform _head;

        public static StatusPanel Create()
        {
            var go = new GameObject("ScanditMeta Status Panel");
            DontDestroyOnLoad(go);
            return go.AddComponent<StatusPanel>();
        }

        private void Awake()
        {
            // Sizes are a first guess; tune them on the headset if the text is too big or small.
            _state = Line("State", 0.07f, 0.006f, new Color(0.35f, 0.85f, 1f));
            _message = Line("Message", 0f, 0.0045f, Color.white);
            _hint = Line("Hint", -0.08f, 0.0038f, new Color(1f, 1f, 1f, 0.6f));
            ShowState(SessionState.Idle);
        }

        public void ShowState(SessionState state)
        {
            switch (state)
            {
                case SessionState.Recording:
                    _state.text = "RECORDING";
                    _state.color = new Color(1f, 0.35f, 0.35f);
                    _hint.text = "Say \"Hey Scandit, stop\"";
                    break;
                case SessionState.Reviewing:
                    _state.text = "Save this recording?";
                    _state.color = new Color(1f, 0.8f, 0.3f);
                    _hint.text = "Say \"confirm\" or \"cancel\"";
                    break;
                default:
                    _state.text = "Listening";
                    _state.color = new Color(0.35f, 0.85f, 1f);
                    _hint.text = "Say \"Hey Scandit\" to start, or \"Hey Scandit, help\"";
                    break;
            }
        }

        public void ShowMessage(string text)
        {
            _message.text = Wrap(text, 42);
        }

        private void LateUpdate()
        {
            if (_head == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                _head = cam.transform;
                SnapToHead();
            }

            var forward = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = _head.forward;
            forward.Normalize();

            var target = _head.position + forward * Distance + Vector3.down * BelowEyes;
            var t = 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, target, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(transform.position - _head.position), t);
        }

        private void SnapToHead()
        {
            var forward = Vector3.ProjectOnPlane(_head.forward, Vector3.up).normalized;
            transform.position = _head.position + forward * Distance + Vector3.down * BelowEyes;
            transform.rotation = Quaternion.LookRotation(transform.position - _head.position);
        }

        private TextMesh Line(string name, float y, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);

            var text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            text.fontSize = 100;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            return text;
        }

        private static string Wrap(string text, int width)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= width) return text ?? string.Empty;

            var sb = new System.Text.StringBuilder();
            var lineLength = 0;
            foreach (var word in text.Split(' '))
            {
                if (lineLength > 0 && lineLength + word.Length + 1 > width)
                {
                    sb.Append('\n');
                    lineLength = 0;
                }
                else if (lineLength > 0)
                {
                    sb.Append(' ');
                    lineLength++;
                }

                sb.Append(word);
                lineLength += word.Length;
            }

            return sb.ToString();
        }
    }
}
