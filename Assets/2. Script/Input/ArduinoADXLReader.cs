using System;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

namespace TirtaBorneo.Input
{
    /// <summary>
    /// Thread-safe serial reader for Arduino ADXL accelerometer data (CSV X,Y,Z).
    /// Applies EMA smoothing and runtime zero calibration without blocking Unity's main thread.
    /// </summary>
    public class ArduinoADXLReader : MonoBehaviour
    {
        private struct SerialSample
        {
            public Vector3 Acceleration;
            public float RawPitch;
            public float RawRoll;
            public long Sequence;
        }

        [Header("Serial Port Settings")]
        [SerializeField] private string portName = "COM17";
        [SerializeField] private int baudRate = 115200;
        [SerializeField] private int readTimeoutMs = 50;
        [SerializeField] private bool connectOnStart = true;

        [Header("Filtering & Calibration")]
        [Range(0.01f, 1f)]
        [SerializeField] private float emaAlpha = 0.25f;
        [SerializeField] private bool autoCalibrateOnFirstSample = true;

        private readonly object sampleLock = new object();

        private SerialPort serialPort;
        private Thread readThread;
        private volatile bool isRunning;
        private volatile bool isConnected;

        private SerialSample latestSample;
        private long lastProcessedSequence;
        private string pendingWarning;

        private bool hasData;
        private bool isCalibrated;
        private Vector3 rawAcceleration;
        private float rawPitch;
        private float rawRoll;
        private float smoothedPitch;
        private float smoothedRoll;
        private float zeroPitchOffset;
        private float zeroRollOffset;

        /// <summary>Configured serial COM port name.</summary>
        public string PortName => portName;

        /// <summary>Configured serial baud rate.</summary>
        public int BaudRate => baudRate;

        /// <summary>True while the serial port is open and the reader thread is active.</summary>
        public bool IsConnected => isConnected;

        /// <summary>True once at least one valid ADXL sample has been processed.</summary>
        public bool HasData => hasData;

        /// <summary>True once neutral zero offsets have been captured.</summary>
        public bool IsCalibrated => isCalibrated;

        /// <summary>Latest raw acceleration vector (X, Y, Z) from the sensor.</summary>
        public Vector3 RawAcceleration => rawAcceleration;

        /// <summary>Latest unfiltered pitch angle in degrees.</summary>
        public float RawPitch => rawPitch;

        /// <summary>Latest unfiltered roll angle in degrees.</summary>
        public float RawRoll => rawRoll;

        /// <summary>EMA-smoothed pitch angle in degrees.</summary>
        public float SmoothedPitch => smoothedPitch;

        /// <summary>EMA-smoothed roll angle in degrees.</summary>
        public float SmoothedRoll => smoothedRoll;

        /// <summary>Captured neutral pitch offset in degrees.</summary>
        public float ZeroPitchOffset => zeroPitchOffset;

        /// <summary>Captured neutral roll offset in degrees.</summary>
        public float ZeroRollOffset => zeroRollOffset;

        /// <summary>Zero-calibrated pitch angle relative to neutral posture.</summary>
        public float DeltaPitch => smoothedPitch - zeroPitchOffset;

        /// <summary>Zero-calibrated roll angle relative to neutral posture.</summary>
        public float DeltaRoll => smoothedRoll - zeroRollOffset;

        private void Start()
        {
            if (connectOnStart)
            {
                Connect();
            }
        }

        private void Update()
        {
            FlushPendingWarning();

            SerialSample snapshot;
            bool hasNewSample;

            lock (sampleLock)
            {
                hasNewSample = latestSample.Sequence != lastProcessedSequence;
                snapshot = latestSample;
            }

            if (!hasNewSample)
            {
                return;
            }

            lastProcessedSequence = snapshot.Sequence;
            rawAcceleration = snapshot.Acceleration;
            rawPitch = snapshot.RawPitch;
            rawRoll = snapshot.RawRoll;

            if (!hasData)
            {
                smoothedPitch = rawPitch;
                smoothedRoll = rawRoll;
                hasData = true;
            }
            else
            {
                float alpha = Mathf.Clamp(emaAlpha, 0.01f, 1f);
                smoothedPitch = Mathf.Lerp(smoothedPitch, rawPitch, alpha);
                smoothedRoll = Mathf.Lerp(smoothedRoll, rawRoll, alpha);
            }

            if (autoCalibrateOnFirstSample && !isCalibrated)
            {
                CalibrateZero();
            }
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        private void OnApplicationQuit()
        {
            Disconnect();
        }

        /// <summary>
        /// Opens the configured serial port and starts the background reader thread.
        /// Logs a single non-blocking warning on failure so Keyboard Mode can operate seamlessly.
        /// </summary>
        public void Connect()
        {
            if (isConnected && isRunning)
            {
                return;
            }

            Disconnect();

            if (string.IsNullOrWhiteSpace(portName))
            {
                Debug.LogWarning("[ArduinoADXLReader] Serial port name is empty; operating in Keyboard Mode.");
                return;
            }

            lock (sampleLock)
            {
                latestSample = default;
                lastProcessedSequence = 0;
                pendingWarning = null;
            }

            hasData = false;

            try
            {
                SerialPort port = new SerialPort(portName, baudRate)
                {
                    ReadTimeout = Mathf.Max(1, readTimeoutMs),
                    NewLine = "\n"
                };

                port.Open();
                port.DiscardInBuffer();

                serialPort = port;
                isRunning = true;
                isConnected = true;

                readThread = new Thread(() => ReadLoop(port))
                {
                    IsBackground = true,
                    Name = "ArduinoADXLReaderThread"
                };
                readThread.Start();

                Debug.Log($"[ArduinoADXLReader] Connected to {portName} at {baudRate} baud.");
            }
            catch (Exception ex)
            {
                isRunning = false;
                isConnected = false;
                ClosePortSafely(serialPort);
                serialPort = null;

                Debug.LogWarning($"[ArduinoADXLReader] Failed to open {portName} ({ex.Message}). Operating in Keyboard Mode.");
            }
        }

        /// <summary>
        /// Stops the background reader thread and closes the serial port safely.
        /// </summary>
        public void Disconnect()
        {
            isRunning = false;
            isConnected = false;

            SerialPort portToClose = serialPort;
            serialPort = null;
            ClosePortSafely(portToClose);

            Thread threadToJoin = readThread;
            readThread = null;

            if (threadToJoin != null && threadToJoin.IsAlive && threadToJoin != Thread.CurrentThread)
            {
                threadToJoin.Join(250);
            }
        }

        /// <summary>
        /// Updates the target COM port name and optionally reconnects immediately.
        /// </summary>
        public void SetPortName(string newPortName, bool reconnect = false)
        {
            if (string.IsNullOrWhiteSpace(newPortName))
            {
                return;
            }

            portName = newPortName.Trim();
            if (reconnect)
            {
                Connect();
            }
        }

        /// <summary>
        /// Captures the current smoothed pitch and roll angles as neutral zero (0 deg).
        /// </summary>
        public void CalibrateZero()
        {
            zeroPitchOffset = smoothedPitch;
            zeroRollOffset = smoothedRoll;
            isCalibrated = true;
        }

        /// <summary>
        /// Clears the stored neutral zero offsets back to 0 degrees.
        /// </summary>
        public void ResetCalibration()
        {
            zeroPitchOffset = 0f;
            zeroRollOffset = 0f;
            isCalibrated = false;
        }

        private void ReadLoop(SerialPort activePort)
        {
            while (isRunning && activePort != null)
            {
                try
                {
                    string rawLine = activePort.ReadLine();
                    if (string.IsNullOrWhiteSpace(rawLine))
                    {
                        continue;
                    }

                    if (!TryParseSample(rawLine, out Vector3 acceleration, out float pitch, out float roll))
                    {
                        continue;
                    }

                    lock (sampleLock)
                    {
                        latestSample = new SerialSample
                        {
                            Acceleration = acceleration,
                            RawPitch = pitch,
                            RawRoll = roll,
                            Sequence = latestSample.Sequence + 1
                        };
                    }
                }
                catch (TimeoutException)
                {
                    // Expected when no complete line arrives within ReadTimeout.
                }
                catch (IOException ex)
                {
                    HandleBackgroundDisconnect(ex.Message);
                    break;
                }
                catch (InvalidOperationException ex)
                {
                    HandleBackgroundDisconnect(ex.Message);
                    break;
                }
                catch (Exception ex)
                {
                    HandleBackgroundDisconnect(ex.Message);
                    break;
                }
            }

            isConnected = false;
        }

        private void HandleBackgroundDisconnect(string reason)
        {
            if (!isRunning)
            {
                return;
            }

            isRunning = false;
            isConnected = false;

            lock (sampleLock)
            {
                if (pendingWarning == null)
                {
                    pendingWarning = $"[ArduinoADXLReader] Serial connection on {portName} closed ({reason}). Falling back to Keyboard Mode.";
                }
            }
        }

        private void FlushPendingWarning()
        {
            string warning = null;
            lock (sampleLock)
            {
                if (pendingWarning != null)
                {
                    warning = pendingWarning;
                    pendingWarning = null;
                }
            }

            if (warning != null)
            {
                Debug.LogWarning(warning);
            }
        }

        private static bool TryParseSample(string rawLine, out Vector3 acceleration, out float pitch, out float roll)
        {
            acceleration = Vector3.zero;
            pitch = 0f;
            roll = 0f;

            string[] parts = rawLine.Split(',');
            if (parts.Length != 3)
            {
                return false;
            }

            const NumberStyles style = NumberStyles.Float;
            CultureInfo culture = CultureInfo.InvariantCulture;

            if (!float.TryParse(parts[0].Trim(), style, culture, out float accelX) ||
                !float.TryParse(parts[1].Trim(), style, culture, out float accelY) ||
                !float.TryParse(parts[2].Trim(), style, culture, out float accelZ))
            {
                return false;
            }

            if (float.IsNaN(accelX) || float.IsInfinity(accelX) ||
                float.IsNaN(accelY) || float.IsInfinity(accelY) ||
                float.IsNaN(accelZ) || float.IsInfinity(accelZ))
            {
                return false;
            }

            float computedPitch = Mathf.Atan2(accelY, Mathf.Sqrt(accelX * accelX + accelZ * accelZ)) * Mathf.Rad2Deg;
            float computedRoll = Mathf.Atan2(-accelX, accelZ) * Mathf.Rad2Deg;

            if (float.IsNaN(computedPitch) || float.IsInfinity(computedPitch) ||
                float.IsNaN(computedRoll) || float.IsInfinity(computedRoll))
            {
                return false;
            }

            acceleration = new Vector3(accelX, accelY, accelZ);
            pitch = computedPitch;
            roll = computedRoll;
            return true;
        }

        private static void ClosePortSafely(SerialPort port)
        {
            if (port == null)
            {
                return;
            }

            try
            {
                if (port.IsOpen)
                {
                    port.Close();
                }
            }
            catch
            {
                // Ignore errors while tearing down a disconnected port.
            }

            try
            {
                port.Dispose();
            }
            catch
            {
                // Ignore dispose errors during shutdown.
            }
        }
    }
}
