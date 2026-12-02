using UnityEngine;
using UnityEngine.UI;
using TirtaBorneo.Input;
using TirtaBorneo.Managers;

namespace TirtaBorneo.UI
{
    /// <summary>
    /// Controls the Main Menu overlay: Start Run, ADXL Calibration, COM Port selection, and High Score display.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ScoreComboManager scoreComboManager;
        [SerializeField] private ArduinoADXLReader adxlReader;
        [SerializeField] private TiltCalibrator tiltCalibrator;
        [SerializeField] private AudioManager audioManager;

        [Header("UI Widgets")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private UnityEngine.UI.Button calibrateButton;
        [SerializeField] private UnityEngine.UI.InputField comPortInputField;
        [SerializeField] private UnityEngine.UI.Button connectPortButton;
        [SerializeField] private UnityEngine.UI.Text sensorStatusText;
        [SerializeField] private UnityEngine.UI.Text highScoreText;
        [SerializeField] private UnityEngine.UI.Text calibrationMessageText;

        private void Awake()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(HandleStartClicked);
            }

            if (calibrateButton != null)
            {
                calibrateButton.onClick.AddListener(HandleCalibrateClicked);
            }

            if (connectPortButton != null)
            {
                connectPortButton.onClick.AddListener(HandleConnectPortClicked);
            }
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleStateChanged;
            }

            if (tiltCalibrator != null)
            {
                tiltCalibrator.OnCalibrationFeedback += HandleCalibrationFeedback;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
            }

            if (tiltCalibrator != null)
            {
                tiltCalibrator.OnCalibrationFeedback -= HandleCalibrationFeedback;
            }
        }

        private void Start()
        {
            if (comPortInputField != null && adxlReader != null)
            {
                comPortInputField.text = adxlReader.PortName;
            }

            if (calibrationMessageText != null)
            {
                calibrationMessageText.text = string.Empty;
            }

            if (gameManager != null)
            {
                HandleStateChanged(gameManager.CurrentState);
            }
        }

        private void Update()
        {
            if (panelRoot == null || !panelRoot.activeSelf)
            {
                return;
            }

            RefreshSensorStatus();
        }

        /// <summary>Assigns all Main Menu references cleanly from Editor setup.</summary>
        public void ConfigureReferences(
            GameManager gm,
            ScoreComboManager scoreCombo,
            ArduinoADXLReader reader,
            TiltCalibrator calibrator,
            GameObject root,
            UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Button calBtn,
            UnityEngine.UI.InputField portInput,
            UnityEngine.UI.Button connectBtn,
            UnityEngine.UI.Text statusText,
            UnityEngine.UI.Text recordText,
            UnityEngine.UI.Text calMsgText)
        {
            gameManager = gm;
            scoreComboManager = scoreCombo;
            adxlReader = reader;
            tiltCalibrator = calibrator;
            panelRoot = root;
            startButton = startBtn;
            calibrateButton = calBtn;
            comPortInputField = portInput;
            connectPortButton = connectBtn;
            sensorStatusText = statusText;
            highScoreText = recordText;
            calibrationMessageText = calMsgText;
        }

        private void HandleStateChanged(GameState state)
        {
            bool visible = state == GameState.MainMenu;
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }

            if (visible)
            {
                RefreshRecords();
                RefreshSensorStatus();
            }
        }

        private void RefreshRecords()
        {
            if (scoreComboManager != null && highScoreText != null)
            {
                highScoreText.text =
                    $"REKOR TERTINGGI: {scoreComboManager.HighScore:N0} PTS   |   JARAK TERJAUH: {scoreComboManager.BestDistanceMeters:N0} m";
            }
        }

        private void RefreshSensorStatus()
        {
            if (sensorStatusText == null)
            {
                return;
            }

            if (adxlReader != null && adxlReader.IsConnected)
            {
                sensorStatusText.text = adxlReader.HasData
                    ? $"Status Sensor: ADXL {adxlReader.PortName} TERHUBUNG (R:{adxlReader.DeltaRoll:+0;-0;0}° P:{adxlReader.DeltaPitch:+0;-0;0}°)"
                    : $"Status Sensor: Port {adxlReader.PortName} terbuka, menunggu data CSV...";
                sensorStatusText.color = new Color(0.35f, 0.95f, 0.55f, 1f);
            }
            else
            {
                string port = adxlReader != null ? adxlReader.PortName : "COM17";
                sensorStatusText.text = $"Status Sensor: KEYBOARD MODE ({port} tidak aktif)";
                sensorStatusText.color = new Color(1f, 0.80f, 0.30f, 1f);
            }
        }

        private void HandleStartClicked()
        {
            audioManager?.PlayUiClick();
            gameManager?.StartRun();
        }

        private void HandleCalibrateClicked()
        {
            audioManager?.PlayUiClick();
            if (tiltCalibrator != null)
            {
                tiltCalibrator.CalibrateNow();
            }
            else if (adxlReader != null)
            {
                adxlReader.CalibrateZero();
            }
        }

        private void HandleConnectPortClicked()
        {
            audioManager?.PlayUiClick();
            if (adxlReader == null || comPortInputField == null)
            {
                return;
            }

            string targetPort = comPortInputField.text;
            if (string.IsNullOrWhiteSpace(targetPort))
            {
                return;
            }

            adxlReader.SetPortName(targetPort, true);
            RefreshSensorStatus();
        }

        private void HandleCalibrationFeedback(string message)
        {
            if (calibrationMessageText != null)
            {
                calibrationMessageText.text = message;
            }
        }
    }
}
