using System;
using UnityEngine;

namespace TirtaBorneo.Input
{
    /// <summary>
    /// Coordinates runtime zero-point calibration for the Arduino ADXL sensor.
    /// </summary>
    public class TiltCalibrator : MonoBehaviour
    {
        [SerializeField] private ArduinoADXLReader reader;

        /// <summary>Raised whenever a calibration action finishes with a localized status message.</summary>
        public event Action<string> OnCalibrationFeedback;

        /// <summary>True when an ADXL reader is assigned and actively receiving serial samples.</summary>
        public bool IsSensorReady => reader != null && reader.IsConnected && reader.HasData;

        /// <summary>
        /// Captures the current smoothed sensor tilt as neutral 0 degrees, or confirms Keyboard Mode.
        /// </summary>
        public void CalibrateNow()
        {
            if (reader != null)
            {
                reader.CalibrateZero();
            }

            string message = IsSensorReady
                ? "Kalibrasi ADXL berhasil (0°)"
                : "Kalibrasi tersimpan (Keyboard Mode)";

            OnCalibrationFeedback?.Invoke(message);
        }

        /// <summary>
        /// Resets stored neutral pitch and roll offsets back to 0 degrees.
        /// </summary>
        public void ResetCalibration()
        {
            if (reader != null)
            {
                reader.ResetCalibration();
            }
        }
    }
}
