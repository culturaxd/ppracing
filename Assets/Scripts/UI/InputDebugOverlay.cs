using PPRacing.Controls;
using UnityEngine;

namespace PPRacing.UI
{
    /// <summary>OnGUI overlay showing current driver input. Toggle with F1 (configurable).</summary>
    public class InputDebugOverlay : MonoBehaviour
    {
        [SerializeField] private VehicleInput input;
        [SerializeField] private bool visible = true;
        [SerializeField] private Vector2 position = new Vector2(10f, 10f);
        [SerializeField] private UnityEngine.InputSystem.Key toggleKey = UnityEngine.InputSystem.Key.F1;
        [Tooltip("Enable only when no vehicle consumes gear shifts (input testing).")]
        [SerializeField] private bool consumeShifts = false;

        private int _shiftUps, _shiftDowns;
        private Texture2D _white;

        private void Awake()
        {
            if (input == null) input = GetComponent<VehicleInput>();
            if (input == null) input = FindFirstObjectByType<VehicleInput>();
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb[toggleKey].wasPressedThisFrame) visible = !visible;

            // This overlay is a standalone tester: consume shifts only when nothing else does.
            if (input != null && consumeShifts)
            {
                while (input.ConsumeShiftUp()) _shiftUps++;
                while (input.ConsumeShiftDown()) _shiftDowns++;
            }
        }

        private void OnDestroy()
        {
            if (_white != null) Destroy(_white);
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }

            var rect = new Rect(position.x, position.y, 280f, 190f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, _white);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, rect.height - 12f));
            GUILayout.Label("<b>PPRacing input</b>  (F1)", RichLabel());
            if (input == null)
            {
                GUILayout.Label("No VehicleInput in scene");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Source: {input.LastSource}");
            Bar("Steer", input.Steer, true, new Color(0.3f, 0.7f, 1f));
            Bar("Throttle", input.Throttle, false, new Color(0.3f, 1f, 0.4f));
            Bar("Brake", input.Brake, false, new Color(1f, 0.3f, 0.3f));
            Bar("Clutch", input.Clutch, false, new Color(1f, 0.85f, 0.3f));
            GUILayout.Label($"Handbrake: {(input.Handbrake ? "ON" : "off")}");
            if (consumeShifts) GUILayout.Label($"Shift up: {_shiftUps}   Shift down: {_shiftDowns}");
            GUILayout.EndArea();
        }

        private void Bar(string label, float value, bool centered, Color color)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(60f));
            Rect r = GUILayoutUtility.GetRect(150f, 14f, GUILayout.ExpandWidth(true));
            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(r, _white);
            GUI.color = color;
            if (centered)
            {
                float half = r.width * 0.5f;
                float w = half * Mathf.Abs(value);
                float x = value >= 0f ? r.x + half : r.x + half - w;
                GUI.DrawTexture(new Rect(x, r.y, w, r.height), _white);
            }
            else
            {
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), _white);
            }
            GUI.color = Color.white;
            GUILayout.Label(value.ToString("+0.00;-0.00;0.00"), GUILayout.Width(44f));
            GUILayout.EndHorizontal();
        }

        private static GUIStyle _rich;
        private static GUIStyle RichLabel()
        {
            if (_rich == null) _rich = new GUIStyle(GUI.skin.label) { richText = true };
            return _rich;
        }
    }
}
