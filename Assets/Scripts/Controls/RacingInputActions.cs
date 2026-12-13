using UnityEngine;
using UnityEngine.InputSystem;

namespace PPRacing.Controls
{
    /// <summary>
    /// Builds the driving InputActionAsset in code (keyboard + gamepad + steering wheel),
    /// so no generated .inputactions asset is needed. Binding overrides (rebinding UI)
    /// can be applied to <see cref="Asset"/> later.
    /// </summary>
    public sealed class RacingInputActions : System.IDisposable
    {
        public const string MapName = "Driving";
        public const string KeyboardGroup = "Keyboard";
        public const string GamepadGroup = "Gamepad";
        public const string WheelGroup = "Wheel";

        public InputActionAsset Asset { get; }
        public InputActionMap Map { get; }

        // Keyboard + gamepad
        public InputAction Steer { get; }
        public InputAction Throttle { get; }
        public InputAction Brake { get; }
        public InputAction Clutch { get; }
        public InputAction Handbrake { get; }
        public InputAction ShiftUp { get; }
        public InputAction ShiftDown { get; }

        // Steering wheel raw axes (PassThrough, mapped in VehicleInput)
        public InputAction WheelSteer { get; }
        public InputAction WheelThrottle { get; }
        public InputAction WheelBrake { get; }
        public InputAction WheelClutch { get; }

        public RacingInputActions(InputConfig cfg)
        {
            Asset = ScriptableObject.CreateInstance<InputActionAsset>();
            Asset.name = "PPRacingInput";
            Asset.hideFlags = HideFlags.DontSave;
            Map = Asset.AddActionMap(MapName);

            string stickDz = $"axisDeadzone(min={F(cfg.gamepadSteerDeadzone)},max=1)";
            string pedalDz = $"axisDeadzone(min={F(cfg.gamepadPedalDeadzone)},max=1)";

            // --- Steering ---
            Steer = Map.AddAction("Steer", InputActionType.Value, expectedControlLayout: "Axis");
            Steer.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a", KeyboardGroup)
                .With("Positive", "<Keyboard>/d", KeyboardGroup);
            Steer.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow", KeyboardGroup)
                .With("Positive", "<Keyboard>/rightArrow", KeyboardGroup);
            Steer.AddBinding("<Gamepad>/leftStick/x", processors: stickDz, groups: GamepadGroup);

            // --- Pedals ---
            Throttle = Map.AddAction("Throttle", InputActionType.Value, expectedControlLayout: "Axis");
            Throttle.AddBinding("<Keyboard>/w", groups: KeyboardGroup);
            Throttle.AddBinding("<Keyboard>/upArrow", groups: KeyboardGroup);
            Throttle.AddBinding("<Gamepad>/rightTrigger", processors: pedalDz, groups: GamepadGroup);

            Brake = Map.AddAction("Brake", InputActionType.Value, expectedControlLayout: "Axis");
            Brake.AddBinding("<Keyboard>/s", groups: KeyboardGroup);
            Brake.AddBinding("<Keyboard>/downArrow", groups: KeyboardGroup);
            Brake.AddBinding("<Gamepad>/leftTrigger", processors: pedalDz, groups: GamepadGroup);

            Clutch = Map.AddAction("Clutch", InputActionType.Value, expectedControlLayout: "Axis");
            Clutch.AddBinding("<Keyboard>/c", groups: KeyboardGroup);
            Clutch.AddBinding("<Gamepad>/buttonWest", groups: GamepadGroup);

            // --- Buttons ---
            Handbrake = Map.AddAction("Handbrake", InputActionType.Button);
            Handbrake.AddBinding("<Keyboard>/space", groups: KeyboardGroup);
            Handbrake.AddBinding("<Gamepad>/buttonSouth", groups: GamepadGroup);

            ShiftUp = Map.AddAction("ShiftUp", InputActionType.Button);
            ShiftUp.AddBinding("<Keyboard>/e", groups: KeyboardGroup);
            ShiftUp.AddBinding("<Keyboard>/leftShift", groups: KeyboardGroup);
            ShiftUp.AddBinding("<Gamepad>/rightShoulder", groups: GamepadGroup);

            ShiftDown = Map.AddAction("ShiftDown", InputActionType.Button);
            ShiftDown.AddBinding("<Keyboard>/q", groups: KeyboardGroup);
            ShiftDown.AddBinding("<Keyboard>/leftCtrl", groups: KeyboardGroup);
            ShiftDown.AddBinding("<Gamepad>/leftShoulder", groups: GamepadGroup);

            // --- Steering wheel ---
            WheelSteer = Map.AddAction("WheelSteer", InputActionType.PassThrough, expectedControlLayout: "Axis");
            WheelThrottle = Map.AddAction("WheelThrottle", InputActionType.PassThrough, expectedControlLayout: "Axis");
            WheelBrake = Map.AddAction("WheelBrake", InputActionType.PassThrough, expectedControlLayout: "Axis");
            WheelClutch = Map.AddAction("WheelClutch", InputActionType.PassThrough, expectedControlLayout: "Axis");

            if (cfg.enableWheel)
            {
                Bind(WheelSteer, cfg.wheelSteerPath);
                Bind(WheelThrottle, cfg.wheelThrottlePath);
                Bind(WheelBrake, cfg.wheelBrakePath);
                Bind(WheelClutch, cfg.wheelClutchPath);
                Bind(ShiftUp, cfg.wheelShiftUpPath);
                Bind(ShiftDown, cfg.wheelShiftDownPath);
                Bind(Handbrake, cfg.wheelHandbrakePath);
            }
        }

        public void Enable() => Map.Enable();
        public void Disable() => Map.Disable();

        public void Dispose()
        {
            Map.Disable();
            if (Asset != null) Object.Destroy(Asset);
        }

        private static void Bind(InputAction action, string path)
        {
            if (!string.IsNullOrWhiteSpace(path))
                action.AddBinding(path.Trim(), groups: WheelGroup);
        }

        private static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
