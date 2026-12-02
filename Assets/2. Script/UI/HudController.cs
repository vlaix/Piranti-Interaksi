using UnityEngine;
using UnityEngine.UI;
using TirtaBorneo.Managers;
using TirtaBorneo.Player;

namespace TirtaBorneo.UI
{
    /// <summary>
    /// Minimal in-game HUD displaying only Player Health (3 water drops) and Score,
    /// along with the Pause overlay.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("Core Dependencies")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private ScoreComboManager scoreComboManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Panels")]
        [SerializeField] private GameObject gameplayHudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseMainMenuButton;

        [Header("Health & Score")]
        [SerializeField] private UnityEngine.UI.Image[] hpDropIcons;
        [SerializeField] private Sprite hpFullSprite;
        [SerializeField] private Sprite hpEmptySprite;
        [SerializeField] private UnityEngine.UI.Text scoreText;

        private float lowHpBlinkPhase;
        private int lastHealth = 3;

        private void Awake()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResumeClicked);
            }

            if (pauseMainMenuButton != null)
            {
                pauseMainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            }
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleStateChanged;
            }

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += HandleHealthChanged;
            }

            if (scoreComboManager != null)
            {
                scoreComboManager.OnScoreChanged += HandleScoreChanged;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
            }

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }

            if (scoreComboManager != null)
            {
                scoreComboManager.OnScoreChanged -= HandleScoreChanged;
            }
        }

        private void Start()
        {
            if (gameManager != null)
            {
                HandleStateChanged(gameManager.CurrentState);
            }

            if (playerHealth != null)
            {
                HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            }

            if (scoreComboManager != null)
            {
                HandleScoreChanged(scoreComboManager.Score);
            }
        }

        private void Update()
        {
            if (gameplayHudPanel != null && gameplayHudPanel.activeSelf)
            {
                UpdateLowHpBlink(Time.unscaledDeltaTime);
            }
        }

        /// <summary>Assigns all simplified HUD widget references cleanly from Editor setup.</summary>
        public void ConfigureReferences(
            GameManager gm,
            PlayerHealth health,
            ScoreComboManager scoreCombo,
            GameObject hudPanel,
            GameObject pauseOverlay,
            UnityEngine.UI.Button resumeBtn,
            UnityEngine.UI.Button pauseMenuBtn,
            UnityEngine.UI.Image[] hpIcons,
            Sprite fullSprite,
            Sprite emptySprite,
            UnityEngine.UI.Text scrText)
        {
            gameManager = gm;
            playerHealth = health;
            scoreComboManager = scoreCombo;
            gameplayHudPanel = hudPanel;
            pausePanel = pauseOverlay;
            resumeButton = resumeBtn;
            pauseMainMenuButton = pauseMenuBtn;
            hpDropIcons = hpIcons;
            hpFullSprite = fullSprite;
            hpEmptySprite = emptySprite;
            scoreText = scrText;
        }

        private void UpdateLowHpBlink(float unscaledDt)
        {
            if (hpDropIcons == null || hpDropIcons.Length == 0)
            {
                return;
            }

            if (lastHealth == 1)
            {
                lowHpBlinkPhase += unscaledDt * 8f;
                float pulse = (Mathf.Sin(lowHpBlinkPhase) + 1f) * 0.5f;
                if (hpDropIcons[0] != null)
                {
                    hpDropIcons[0].color = Color.Lerp(Color.white, new Color(1f, 0.28f, 0.28f, 1f), pulse);
                }
            }
            else if (hpDropIcons[0] != null)
            {
                hpDropIcons[0].color = Color.white;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            bool showHud = state == GameState.Playing || state == GameState.Paused;
            if (gameplayHudPanel != null)
            {
                gameplayHudPanel.SetActive(showHud);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(state == GameState.Paused);
            }
        }

        private void HandleHealthChanged(int current, int max)
        {
            lastHealth = current;
            if (hpDropIcons == null)
            {
                return;
            }

            for (int i = 0; i < hpDropIcons.Length; i++)
            {
                UnityEngine.UI.Image icon = hpDropIcons[i];
                if (icon == null)
                {
                    continue;
                }

                bool filled = i < current;
                icon.sprite = filled ? hpFullSprite : hpEmptySprite;
                icon.color = filled ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void HandleScoreChanged(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"{score:N0}";
            }
        }

        private void HandleResumeClicked()
        {
            audioManager?.PlayUiClick();
            gameManager?.ResumeRun();
        }

        private void HandleMainMenuClicked()
        {
            audioManager?.PlayUiClick();
            gameManager?.ReturnToMainMenu();
        }
    }
}
