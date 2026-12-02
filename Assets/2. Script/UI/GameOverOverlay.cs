using UnityEngine;
using UnityEngine.UI;
using TirtaBorneo.Managers;

namespace TirtaBorneo.UI
{
    /// <summary>
    /// Controls the Game Over summary overlay and restart/menu navigation buttons.
    /// </summary>
    public class GameOverOverlay : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private ScoreComboManager scoreComboManager;
        [SerializeField] private AudioManager audioManager;

        [Header("UI Widgets")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UnityEngine.UI.Text distanceValueText;
        [SerializeField] private UnityEngine.UI.Text extinguishedValueText;
        [SerializeField] private UnityEngine.UI.Text finalScoreValueText;
        [SerializeField] private UnityEngine.UI.Text highScoreValueText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;

        private void Awake()
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(HandlePlayAgain);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenu);
            }
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Start()
        {
            if (gameManager != null)
            {
                HandleStateChanged(gameManager.CurrentState);
            }
        }

        /// <summary>Assigns all Game Over panel references cleanly from Editor setup.</summary>
        public void ConfigureReferences(
            GameManager gm,
            DifficultyManager difficulty,
            ScoreComboManager scoreCombo,
            GameObject root,
            UnityEngine.UI.Text distanceText,
            UnityEngine.UI.Text extinguishedText,
            UnityEngine.UI.Text finalScoreText,
            UnityEngine.UI.Text highScoreText,
            GameObject recordBadge,
            UnityEngine.UI.Button retryBtn,
            UnityEngine.UI.Button menuBtn)
        {
            gameManager = gm;
            difficultyManager = difficulty;
            scoreComboManager = scoreCombo;
            panelRoot = root;
            distanceValueText = distanceText;
            extinguishedValueText = extinguishedText;
            finalScoreValueText = finalScoreText;
            highScoreValueText = highScoreText;
            newRecordBadge = recordBadge;
            playAgainButton = retryBtn;
            mainMenuButton = menuBtn;
        }

        private void HandleStateChanged(GameState state)
        {
            bool visible = state == GameState.GameOver;
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            RefreshSummary();
        }

        private void RefreshSummary()
        {
            if (difficultyManager != null && distanceValueText != null)
            {
                distanceValueText.text = $"{Mathf.FloorToInt(difficultyManager.DistanceMeters):N0} m";
            }

            if (scoreComboManager == null)
            {
                return;
            }

            if (extinguishedValueText != null)
            {
                extinguishedValueText.text = $"{scoreComboManager.ExtinguishedCount} Titik Api";
            }

            if (finalScoreValueText != null)
            {
                finalScoreValueText.text = $"{scoreComboManager.Score:N0}";
            }

            if (highScoreValueText != null)
            {
                highScoreValueText.text = $"{scoreComboManager.HighScore:N0}";
            }

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(scoreComboManager.IsNewHighScore);
            }
        }

        private void HandlePlayAgain()
        {
            audioManager?.PlayUiClick();
            gameManager?.RestartRun();
        }

        private void HandleMainMenu()
        {
            audioManager?.PlayUiClick();
            gameManager?.ReturnToMainMenu();
        }
    }
}
