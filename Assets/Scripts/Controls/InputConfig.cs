using UnityEngine;

namespace PPRacing.Controls
{
    /// <summary>
    /// Driver input settings: keyboard smoothing, gamepad curves and steering wheel axis mapping.
    /// Create via Assets > Create > PPRacing > Input Config.
    /// </summary>
    [CreateAssetMenu(fileName = "InputConfig", menuName = "PPRacing/Input Config")]
    public class InputConfig : ScriptableObject
    {
        [Header("Keyboard (digital -> analog smoothing, units per second)")]
        [Min(0.1f)] public float keyboardSteerSpeed = 2.5f;
        [Min(0.1f)] public float keyboardSteerReturnSpeed = 4f;
        [Min(0.1f)] public float keyboardPedalRiseSpeed = 5f;
        [Min(0.1f)] public float keyboardPedalFallSpeed = 8f;

        [Header("Gamepad")]
        [Range(0f, 0.5f)] public float gamepadSteerDeadzone = 0.08f;
        [Tooltip("1 = linear, >1 = less sensitive around center.")]
        [Range(1f, 3f)] public float gamepadSteerLinearity = 1.6f;
        [Range(0f, 0.3f)] public float gamepadPedalDeadzone = 0.03f;

        [Header("Steering wheel (HID joystick). Check axes in Window > Analysis > Input Debugger")]
        public bool enableWheel = true;
        public string wheelSteerPath = "<Joystick>/stick/x";
        public bool invertWheelSteer = false;
        [Range(0.1f, 3f)] public float wheelSteerScale = 1f;

        [Tooltip("Leave empty to disable the binding.")]
        public string wheelThrottlePath = "<Joystick>/stick/y";
        public string wheelBrakePath = "<Joystick>/rz";
        public string wheelClutchPath = "<Joystick>/slider";
        [Tooltip("Pedal axis reports -1..1 (true) or 0..1 (false).")]
        public bool wheelPedalsFullRange = true;
        [Tooltip("Pedal reports max value when released (common for Logitech/Thrustmaster on Windows).")]
        public bool invertWheelPedals = true;
        [Range(0f, 0.2f)] public float wheelPedalDeadzone = 0.02f;

        public string wheelShiftUpPath = "<Joystick>/button5";
        public string wheelShiftDownPath = "<Joystick>/button6";
        public string wheelHandbrakePath = "";

        /// <summary>Defaults used when no config asset is assigned.</summary>
        public static InputConfig CreateDefault()
        {
            var cfg = CreateInstance<InputConfig>();
            cfg.name = "InputConfig (default)";
            cfg.hideFlags = HideFlags.DontSave;
            return cfg;
        }
    }
}
