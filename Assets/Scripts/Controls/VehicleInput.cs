using UnityEngine;
using UnityEngine.InputSystem;

namespace PPRacing.Controls
{
    public enum InputSource { None, Keyboard, Gamepad, Wheel }

    /// <summary>
    /// Reads driver input (keyboard / gamepad / steering wheel) and exposes normalized values.
    /// Values are updated in Update; physics code reads them in FixedUpdate.
    /// Gear shift presses are buffered and must be consumed with ConsumeShiftUp/ConsumeShiftDown.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class VehicleInput : MonoBehaviour
    {
        [Tooltip("Optional. Defaults are used when empty.")]
        [SerializeField] private InputConfig config;

        /// <summary>-1 (left) .. 1 (right).</summary>
        public float Steer { get; private set; }
        /// <summary>0..1</summary>
        public float Throttle { get; private set; }
        /// <summary>0..1</summary>
        public float Brake { get; private set; }
        /// <summary>0..1, 1 = pedal fully pressed (clutch disengaged).</summary>
        public float Clutch { get; private set; }
        public bool Handbrake { get; private set; }
        public InputSource LastSource { get; private set; }
        public InputConfig Config => config;
        public RacingInputActions Actions => _actions;

        private RacingInputActions _actions;
        private InputConfig _runtimeDefault;
        private InputAction[] _sourceProbe;
        private int _shiftUpCount;
        private int _shiftDownCount;

        private float _kbSteer, _kbThrottle, _kbBrake, _kbClutch;
        private readonly PedalChannel _wheelThrottle = new PedalChannel();
        private readonly PedalChannel _wheelBrake = new PedalChannel();
        private readonly PedalChannel _wheelClutch = new PedalChannel();
        private readonly PedalChannel _wheelSteer = new PedalChannel();

        private void OnEnable()
        {
            if (config == null)
            {
                if (_runtimeDefault == null) _runtimeDefault = InputConfig.CreateDefault();
                config = _runtimeDefault;
            }

            _actions = new RacingInputActions(config);
            _actions.ShiftUp.performed += OnShiftUp;
            _actions.ShiftDown.performed += OnShiftDown;
            _actions.Enable();
        }

        private void OnDisable()
        {
            if (_actions == null) return;
            _actions.ShiftUp.performed -= OnShiftUp;
            _actions.ShiftDown.performed -= OnShiftDown;
            _actions.Dispose();
            _actions = null;
            _sourceProbe = null;
            Steer = Throttle = Brake = Clutch = 0f;
            Handbrake = false;
        }

        private void OnDestroy()
        {
            if (_runtimeDefault != null) Destroy(_runtimeDefault);
        }

        /// <summary>Returns true once per buffered shift-up press.</summary>
        public bool ConsumeShiftUp()
        {
            if (_shiftUpCount <= 0) return false;
            _shiftUpCount--;
            return true;
        }

        /// <summary>Returns true once per buffered shift-down press.</summary>
        public bool ConsumeShiftDown()
        {
            if (_shiftDownCount <= 0) return false;
            _shiftDownCount--;
            return true;
        }

        private void OnShiftUp(InputAction.CallbackContext ctx)
        {
            _shiftUpCount = Mathf.Min(_shiftUpCount + 1, 3);
            LastSource = SourceOf(ctx.control);
        }

        private void OnShiftDown(InputAction.CallbackContext ctx)
        {
            _shiftDownCount = Mathf.Min(_shiftDownCount + 1, 3);
            LastSource = SourceOf(ctx.control);
        }

        private void Update()
        {
            if (_actions == null) return;
            float dt = Time.unscaledDeltaTime;
            var c = config;

            // --- Keyboard / gamepad ---
            float steer = ReadAxis(_actions.Steer, out bool steerKb);
            if (steerKb)
            {
                float speed = (Mathf.Abs(steer) < 0.01f || Mathf.Sign(steer) != Mathf.Sign(_kbSteer))
                    ? c.keyboardSteerReturnSpeed
                    : c.keyboardSteerSpeed;
                _kbSteer = Mathf.MoveTowards(_kbSteer, steer, speed * dt);
                steer = _kbSteer;
            }
            else
            {
                _kbSteer = Mathf.MoveTowards(_kbSteer, 0f, c.keyboardSteerReturnSpeed * dt);
                steer = Mathf.Sign(steer) * Mathf.Pow(Mathf.Abs(steer), c.gamepadSteerLinearity);
                if (Mathf.Abs(_kbSteer) > Mathf.Abs(steer)) steer = _kbSteer;
            }

            float throttle = SmoothPedal(_actions.Throttle, ref _kbThrottle, dt);
            float brake = SmoothPedal(_actions.Brake, ref _kbBrake, dt);
            float clutch = SmoothPedal(_actions.Clutch, ref _kbClutch, dt);

            // --- Steering wheel ---
            if (c.enableWheel)
            {
                if (_wheelSteer.Update(_actions.WheelSteer, false, false, 0f, out float ws))
                {
                    ws = Mathf.Clamp(ws * c.wheelSteerScale * (c.invertWheelSteer ? -1f : 1f), -1f, 1f);
                    if (Mathf.Abs(ws) > Mathf.Abs(steer)) steer = ws;
                }
                if (_wheelThrottle.Update(_actions.WheelThrottle, c.wheelPedalsFullRange, c.invertWheelPedals, c.wheelPedalDeadzone, out float wt))
                    throttle = Mathf.Max(throttle, wt);
                if (_wheelBrake.Update(_actions.WheelBrake, c.wheelPedalsFullRange, c.invertWheelPedals, c.wheelPedalDeadzone, out float wb))
                    brake = Mathf.Max(brake, wb);
                if (_wheelClutch.Update(_actions.WheelClutch, c.wheelPedalsFullRange, c.invertWheelPedals, c.wheelPedalDeadzone, out float wc))
                    clutch = Mathf.Max(clutch, wc);
            }

            Steer = Mathf.Clamp(steer, -1f, 1f);
            Throttle = Mathf.Clamp01(throttle);
            Brake = Mathf.Clamp01(brake);
            Clutch = Mathf.Clamp01(clutch);
            Handbrake = _actions.Handbrake.IsPressed();

            UpdateLastSource();
        }

        private float ReadAxis(InputAction action, out bool fromKeyboard)
        {
            float v = action.ReadValue<float>();
            fromKeyboard = action.activeControl != null && action.activeControl.device is Keyboard;
            return v;
        }

        private float SmoothPedal(InputAction action, ref float kbState, float dt)
        {
            float raw = ReadAxis(action, out bool kb);
            float target = kb ? raw : 0f;
            float rate = target > kbState ? config.keyboardPedalRiseSpeed : config.keyboardPedalFallSpeed;
            kbState = Mathf.MoveTowards(kbState, target, rate * dt);
            return kb ? kbState : Mathf.Max(raw, kbState);
        }

        private void UpdateLastSource()
        {
            if (_sourceProbe == null)
                _sourceProbe = new[] { _actions.Steer, _actions.Throttle, _actions.Brake, _actions.WheelSteer, _actions.WheelThrottle };
            foreach (var a in _sourceProbe)
            {
                var ctrl = a.activeControl;
                if (ctrl == null) continue;
                if (a == _actions.WheelSteer && !_wheelSteer.Active) continue;
                if (a == _actions.WheelThrottle && !_wheelThrottle.Active) continue;
                LastSource = SourceOf(ctrl);
                return;
            }
        }

        private static InputSource SourceOf(InputControl control)
        {
            if (control == null) return InputSource.None;
            var d = control.device;
            if (d is Keyboard) return InputSource.Keyboard;
            if (d is Gamepad) return InputSource.Gamepad;
            if (d is Joystick) return InputSource.Wheel;
            return InputSource.None;
        }

        /// <summary>
        /// Maps a raw wheel axis. The channel stays inactive until the axis moves away from its
        /// first reading: many HID wheels report 0 until the pedal is touched, which would
        /// otherwise read as half-pressed throttle and brake.
        /// </summary>
        private sealed class PedalChannel
        {
            public bool Active { get; private set; }
            private bool _hasInitial;
            private float _initial;
            private InputDevice _device;

            public bool Update(InputAction action, bool fullRange, bool invert, float deadzone, out float value)
            {
                value = 0f;
                var ctrl = action.controls.Count > 0 ? action.controls[0] : null;
                if (ctrl == null || !ctrl.device.added)
                {
                    Active = false;
                    _hasInitial = false;
                    _device = null;
                    return false;
                }

                if (ctrl.device != _device)
                {
                    _device = ctrl.device;
                    Active = false;
                    _hasInitial = false;
                }

                float raw = ctrl is InputControl<float> axis ? axis.ReadValue() : 0f;
                if (!_hasInitial)
                {
                    _initial = raw;
                    _hasInitial = true;
                }
                if (!Active && Mathf.Abs(raw - _initial) > 0.05f) Active = true;
                if (!Active) return false;

                if (fullRange) raw = (raw + 1f) * 0.5f;
                if (invert) raw = 1f - raw;
                if (fullRange || invert) raw = Mathf.Clamp01(raw);
                if (Mathf.Abs(raw) < deadzone) raw = 0f;
                value = raw;
                return true;
            }
        }
    }
}
