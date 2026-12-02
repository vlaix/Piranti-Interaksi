using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TirtaBorneo.Input
{
    /// <summary>
    /// Combines Arduino ADXL hysteresis edge triggers with New Input System keyboard fallback.
    /// </summary>
    public class PlayerInputRouter : MonoBehaviour
    {
        public const float RollTriggerDeg = 22f;
        public const float RollResetDeg = 10f;
        public const float PitchTriggerDeg = 20f;
        public const float PitchResetDeg = 8f;
        public const float AxisCooldownSeconds = 0.22f;

        [Header("References")]
        [SerializeField] private ArduinoADXLReader reader;
        [SerializeField] private TiltCalibrator calibrator;

        [Header("Keyboard Visual Feedback")]
        [SerializeField] private float keyboardVisualDecayRate = 90f;

        private bool leftArmed = true;
        private bool rightArmed = true;
        private bool jumpArmed = true;
        private bool slideArmed = true;

        private float lastRollTriggerTime = -10f;
        private float lastPitchTriggerTime = -10f;

        private float visualKeyboardRoll;
        private float visualKeyboardPitch;

        /// <summary>Raised when the player triggers a lane shift left.</summary>
        public event Action OnMoveLeft;

        /// <summary>Raised when the player triggers a lane shift right.</summary>
        public event Action OnMoveRight;

        /// <summary>Raised when the player triggers a jump.</summary>
        public event Action OnJump;

        /// <summary>Raised when the player triggers a slide or fast-fall.</summary>
        public event Action OnSlide;

        /// <summary>Raised when calibration is requested.</summary>
        public event Action OnCalibrate;

        /// <summary>Raised when pause toggle is requested.</summary>
        public event Action OnPauseToggle;

        /// <summary>True while serial data from the ADXL sensor is actively streaming.</summary>
        public bool IsSerialActive => reader != null && reader.IsConnected && reader.HasData;

        /// <summary>Configured COM port name of the attached reader.</summary>
        public string ActivePortName => reader != null ? reader.PortName : "COM17";

        /// <summary>Current roll angle (live ADXL delta roll, or decaying keyboard preview).</summary>
        public float CurrentDeltaRoll => IsSerialActive ? reader.DeltaRoll : visualKeyboardRoll;

        /// <summary>Current pitch angle (live ADXL delta pitch, or decaying keyboard preview).</summary>
        public float CurrentDeltaPitch => IsSerialActive ? reader.DeltaPitch : visualKeyboardPitch;

        private void Update()
        {
            DecayKeyboardVisualTilt(Time.unscaledDeltaTime);

            bool typingInInputField = IsTypingInInputField();
            if (!typingInInputField)
            {
                PollKeyboardInput();
            }

            PollSerialHysteresis();
        }

        private void PollKeyboardInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                visualKeyboardRoll = -RollTriggerDeg - 3f;
                OnMoveLeft?.Invoke();
            }

            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                visualKeyboardRoll = RollTriggerDeg + 3f;
                OnMoveRight?.Invoke();
            }

            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                visualKeyboardPitch = PitchTriggerDeg + 3f;
                OnJump?.Invoke();
            }

            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                visualKeyboardPitch = -PitchTriggerDeg - 3f;
                OnSlide?.Invoke();
            }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                TriggerCalibration();
            }

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                OnPauseToggle?.Invoke();
            }
        }

        private void PollSerialHysteresis()
        {
            if (!IsSerialActive)
            {
                leftArmed = true;
                rightArmed = true;
                jumpArmed = true;
                slideArmed = true;
                return;
            }

            float now = Time.unscaledTime;
            float deltaRoll = reader.DeltaRoll;
            float deltaPitch = reader.DeltaPitch;

            if (deltaRoll >= -RollResetDeg)
            {
                leftArmed = true;
            }

            if (deltaRoll <= RollResetDeg)
            {
                rightArmed = true;
            }

            if (deltaPitch <= PitchResetDeg)
            {
                jumpArmed = true;
            }

            if (deltaPitch >= -PitchResetDeg)
            {
                slideArmed = true;
            }

            if (now - lastRollTriggerTime >= AxisCooldownSeconds)
            {
                if (leftArmed && deltaRoll <= -RollTriggerDeg)
                {
                    leftArmed = false;
                    lastRollTriggerTime = now;
                    OnMoveLeft?.Invoke();
                }
                else if (rightArmed && deltaRoll >= RollTriggerDeg)
                {
                    rightArmed = false;
                    lastRollTriggerTime = now;
                    OnMoveRight?.Invoke();
                }
            }

            if (now - lastPitchTriggerTime >= AxisCooldownSeconds)
            {
                if (jumpArmed && deltaPitch >= PitchTriggerDeg)
                {
                    jumpArmed = false;
                    lastPitchTriggerTime = now;
                    OnJump?.Invoke();
                }
                else if (slideArmed && deltaPitch <= -PitchTriggerDeg)
                {
                    slideArmed = false;
                    lastPitchTriggerTime = now;
                    OnSlide?.Invoke();
                }
            }
        }

        /// <summary>
        /// Triggers zero calibration through the attached TiltCalibrator and notifies listeners.
        /// </summary>
        public void TriggerCalibration()
        {
            if (calibrator != null)
            {
                calibrator.CalibrateNow();
            }
            else if (reader != null)
            {
                reader.CalibrateZero();
            }

            OnCalibrate?.Invoke();
        }

        private void DecayKeyboardVisualTilt(float unscaledDt)
        {
            visualKeyboardRoll = Mathf.MoveTowards(visualKeyboardRoll, 0f, keyboardVisualDecayRate * unscaledDt);
            visualKeyboardPitch = Mathf.MoveTowards(visualKeyboardPitch, 0f, keyboardVisualDecayRate * unscaledDt);
        }

        private static bool IsTypingInInputField()
        {
            if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null)
            {
                return false;
            }

            return EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>() != null;
        }
    }
}
