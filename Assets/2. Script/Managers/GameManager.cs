using System;
using System.Collections.Generic;
using UnityEngine;
using TirtaBorneo.Input;
using TirtaBorneo.Obstacles;
using TirtaBorneo.Player;
using TirtaBorneo.Track;

namespace TirtaBorneo.Managers
{
    /// <summary>
    /// High-level game flow states for Tirta Borneo.
    /// </summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Central orchestrator linking input, runner kinematics, auto-shooter, spawner,
    /// deterministic logical collisions, camera shake, and game states.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private PlayerInputRouter inputRouter;
        [SerializeField] private RunnerController runner;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private AutoWaterShooter waterShooter;
        [SerializeField] private TrackSpawner trackSpawner;
        [SerializeField] private ParallaxHorizonController parallaxController;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private ScoreComboManager scoreComboManager;
        [SerializeField] private ObjectPoolManager poolManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Camera Shake")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private float hitShakeDuration = 0.28f;
        [SerializeField] private float hitShakeMagnitude = 0.32f;

        private GameState currentState = GameState.MainMenu;
        private float shakeTimeRemaining;
        private float slideDustTimer;

        /// <summary>Raised whenever GameState transitions.</summary>
        public event Action<GameState> OnStateChanged;

        /// <summary>Current game state.</summary>
        public GameState CurrentState => currentState;

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            if (inputRouter != null)
            {
                inputRouter.OnMoveLeft += HandleMoveLeft;
                inputRouter.OnMoveRight += HandleMoveRight;
                inputRouter.OnJump += HandleJump;
                inputRouter.OnSlide += HandleSlide;
                inputRouter.OnPauseToggle += HandlePauseToggle;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied += HandlePlayerDied;
            }

            if (runner != null)
            {
                runner.OnLaneSwitched += HandleRunnerLaneSwitched;
                runner.OnJumped += HandleRunnerJumped;
                runner.OnSlid += HandleRunnerSlid;
            }

            if (waterShooter != null)
            {
                waterShooter.OnShotFired += HandleWaterShotFired;
            }
        }

        private void OnDisable()
        {
            if (inputRouter != null)
            {
                inputRouter.OnMoveLeft -= HandleMoveLeft;
                inputRouter.OnMoveRight -= HandleMoveRight;
                inputRouter.OnJump -= HandleJump;
                inputRouter.OnSlide -= HandleSlide;
                inputRouter.OnPauseToggle -= HandlePauseToggle;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied -= HandlePlayerDied;
            }

            if (runner != null)
            {
                runner.OnLaneSwitched -= HandleRunnerLaneSwitched;
                runner.OnJumped -= HandleRunnerJumped;
                runner.OnSlid -= HandleRunnerSlid;
            }

            if (waterShooter != null)
            {
                waterShooter.OnShotFired -= HandleWaterShotFired;
            }
        }

        private void Start()
        {
            EnterMainMenuState();
        }

        private void Update()
        {
            UpdateCameraShake(Time.unscaledDeltaTime);

            if (currentState == GameState.MainMenu)
            {
                if (parallaxController != null)
                {
                    parallaxController.StepParallax(Time.deltaTime, 12f);
                }

                return;
            }

            if (currentState != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            difficultyManager.StepDistance(dt);
            scoreComboManager.UpdateDistanceScore(difficultyManager.DistanceMeters);

            float runSpeed = difficultyManager.CurrentRunSpeed;
            runner.StepRunner(dt, runSpeed);
            playerHealth.StepHealth(dt);
            waterShooter.StepShooting(dt, true);
            trackSpawner.StepSpawner(dt, runSpeed);
            parallaxController.StepParallax(dt, runSpeed);
            StepSlideDust(dt);

            ResolveWaterProjectileCollisions();
            ResolvePlayerObstacleCollisions();
            ResolvePlayerPickupCollisions();
        }

        /// <summary>Starts a fresh endless run from MainMenu or GameOver.</summary>
        public void StartRun()
        {
            Time.timeScale = 1f;
            shakeTimeRemaining = 0f;
            ResetCameraPosition();

            poolManager.PrewarmAll();
            poolManager.ClearActiveVfx();
            difficultyManager.ResetDifficulty();
            scoreComboManager.ResetRun();
            playerHealth.ResetHealth();
            runner.ResetRunner();
            waterShooter.ResetShooter();
            trackSpawner.ResetSpawner();
            parallaxController.InitializeEnvironment();

            if (inputRouter != null)
            {
                inputRouter.TriggerCalibration();
            }

            slideDustTimer = 0f;
            audioManager?.SetAmbienceActive(true);
            SetState(GameState.Playing);
        }

        /// <summary>Restarts immediately into a new run.</summary>
        public void RestartRun()
        {
            StartRun();
        }

        /// <summary>Toggles between Playing and Paused states.</summary>
        public void TogglePause()
        {
            if (currentState == GameState.Playing)
            {
                Time.timeScale = 0f;
                audioManager?.SetAmbiencePaused(true);
                SetState(GameState.Paused);
            }
            else if (currentState == GameState.Paused)
            {
                ResumeRun();
            }
        }

        /// <summary>Resumes an active paused run.</summary>
        public void ResumeRun()
        {
            if (currentState != GameState.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            audioManager?.SetAmbiencePaused(false);
            SetState(GameState.Playing);
        }

        /// <summary>Stops the current run and returns to Main Menu.</summary>
        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            EnterMainMenuState();
        }

        /// <summary>Assigns all dependencies cleanly from Editor setup.</summary>
        public void ConfigureDependencies(
            PlayerInputRouter router,
            RunnerController runnerController,
            PlayerHealth health,
            AutoWaterShooter shooter,
            TrackSpawner spawner,
            ParallaxHorizonController parallax,
            DifficultyManager difficulty,
            ScoreComboManager scoreCombo,
            ObjectPoolManager pool,
            Camera cam,
            AudioManager audio = null)
        {
            inputRouter = router;
            runner = runnerController;
            playerHealth = health;
            waterShooter = shooter;
            trackSpawner = spawner;
            parallaxController = parallax;
            difficultyManager = difficulty;
            scoreComboManager = scoreCombo;
            poolManager = pool;
            mainCamera = cam;
            audioManager = audio;
        }

        private void EnterMainMenuState()
        {
            shakeTimeRemaining = 0f;
            slideDustTimer = 0f;
            ResetCameraPosition();

            poolManager.PrewarmAll();
            poolManager.ClearActiveVfx();
            difficultyManager.ResetDifficulty();
            scoreComboManager.ResetRun();
            playerHealth.ResetHealth();
            runner.ResetRunner();
            waterShooter.ResetShooter();
            trackSpawner.ResetSpawner();
            parallaxController.InitializeEnvironment();

            audioManager?.SetAmbienceActive(false);
            SetState(GameState.MainMenu);
        }

        private void ResolveWaterProjectileCollisions()
        {
            IReadOnlyList<WaterProjectile> projectiles = waterShooter.ActiveProjectiles;
            IReadOnlyList<ObstacleBase> obstacles = trackSpawner.ActiveObstacles;

            for (int pIdx = projectiles.Count - 1; pIdx >= 0; pIdx--)
            {
                WaterProjectile proj = projectiles[pIdx];
                if (proj == null)
                {
                    continue;
                }

                ObstacleBase hitObstacle = null;
                float bestZ = float.MaxValue;

                for (int oIdx = 0; oIdx < obstacles.Count; oIdx++)
                {
                    ObstacleBase obs = obstacles[oIdx];
                    if (obs == null || !obs.IsBurning)
                    {
                        continue;
                    }

                    if (Mathf.Abs(proj.LanePos - obs.LanePos) > Pseudo3DProjection.LaneHitThreshold)
                    {
                        continue;
                    }

                    bool crossedObstacle = proj.PrevZDepth <= obs.ZDepth && proj.ZDepth >= obs.ZDepth;
                    bool withinDepthWindow = Mathf.Abs(proj.ZDepth - obs.ZDepth) <= 1.25f;

                    if ((crossedObstacle || withinDepthWindow) && obs.ZDepth < bestZ)
                    {
                        bestZ = obs.ZDepth;
                        hitObstacle = obs;
                    }
                }

                if (hitObstacle == null)
                {
                    continue;
                }

                bool extinguished = hitObstacle.TakeWaterDamage(proj.Damage);
                poolManager.SpawnVfxPuff(
                    hitObstacle.LanePos,
                    0.95f,
                    hitObstacle.ZDepth,
                    extinguished ? new Color(0.95f, 0.98f, 1f, 0.95f) : new Color(0.25f, 0.92f, 1f, 0.85f),
                    extinguished ? 1.8f : 0.85f);

                if (extinguished)
                {
                    scoreComboManager.AddExtinguishScore(hitObstacle.ExtinguishPoints);
                    audioManager?.PlayFireExtinguish(scoreComboManager.ComboMultiplier);
                }
                else
                {
                    audioManager?.PlayFireHit();
                }

                waterShooter.ReturnProjectile(proj);
            }
        }

        private void ResolvePlayerObstacleCollisions()
        {
            IReadOnlyList<ObstacleBase> obstacles = trackSpawner.ActiveObstacles;

            for (int i = 0; i < obstacles.Count; i++)
            {
                ObstacleBase obs = obstacles[i];
                if (obs == null || obs.HasResolvedPlayerInteraction)
                {
                    continue;
                }

                float depthDelta = obs.ZDepth - runner.ZDepth;
                if (Mathf.Abs(depthDelta) <= Pseudo3DProjection.HitDepthWindow)
                {
                    if (Mathf.Abs(obs.LanePos - runner.CurrentLaneFloat) <= Pseudo3DProjection.LaneHitThreshold)
                    {
                        if (obs.DoesHitPlayer(runner))
                        {
                            obs.HasResolvedPlayerInteraction = true;
                            HandleObstacleHit(obs);
                            if (currentState != GameState.Playing)
                            {
                                return;
                            }
                        }
                    }
                }
                else if (depthDelta < -Pseudo3DProjection.HitDepthWindow)
                {
                    obs.HasResolvedPlayerInteraction = true;

                    if (obs.CleanPassPoints > 0)
                    {
                        scoreComboManager.AddBonusScore(obs.CleanPassPoints);
                    }

                    if (obs.RequiresExtinguishForCombo && obs.IsBurning)
                    {
                        scoreComboManager.RegisterMissedBurningObstacle();
                    }
                }
            }
        }

        private void ResolvePlayerPickupCollisions()
        {
            IReadOnlyList<WaterPickup> pickups = trackSpawner.ActivePickups;

            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                WaterPickup pickup = pickups[i];
                if (pickup == null || pickup.IsCollected)
                {
                    continue;
                }

                if (Mathf.Abs(pickup.ZDepth - runner.ZDepth) <= Pseudo3DProjection.HitDepthWindow &&
                    Mathf.Abs(pickup.LanePos - runner.CurrentLaneFloat) <= Pseudo3DProjection.LaneHitThreshold)
                {
                    pickup.IsCollected = true;
                    poolManager.SpawnVfxPuff(pickup.LanePos, 0.9f, pickup.ZDepth, new Color(0.15f, 0.95f, 1f, 0.95f), 1.4f);

                    bool healed = playerHealth.TryHeal(1);
                    if (!healed)
                    {
                        waterShooter.ActivateOverdrive();
                        scoreComboManager.AddBonusScore(200);
                        audioManager?.PlayOverdrive();
                    }
                    else
                    {
                        audioManager?.PlayPickupHeal();
                    }

                    trackSpawner.ReturnPickup(pickup);
                }
            }
        }

        private void HandleObstacleHit(ObstacleBase obs)
        {
            if (playerHealth.TakeDamage(1))
            {
                scoreComboManager.RegisterPlayerHit();
                runner.TriggerHurtPose(0.35f);
                TriggerCameraShake();
                audioManager?.PlayPlayerHit();
                poolManager.SpawnVfxPuff(obs.LanePos, 0.8f, obs.ZDepth, new Color(1f, 0.42f, 0.15f, 0.95f), 1.6f);
            }
        }

        private void HandlePlayerDied()
        {
            Time.timeScale = 1f;
            audioManager?.SetAmbienceActive(false);
            audioManager?.PlayGameOver();
            scoreComboManager.FinalizeRun(difficultyManager.DistanceMeters);
            SetState(GameState.GameOver);
        }

        private void StepSlideDust(float dt)
        {
            if (runner == null || !runner.IsSliding || poolManager == null)
            {
                slideDustTimer = 0f;
                return;
            }

            slideDustTimer -= dt;
            if (slideDustTimer <= 0f)
            {
                slideDustTimer = 0.11f;
                poolManager.SpawnVfxPuff(
                    runner.CurrentLaneFloat,
                    0.16f,
                    -0.25f,
                    new Color(0.76f, 0.56f, 0.36f, 0.60f),
                    0.72f);
            }
        }

        private void HandleRunnerLaneSwitched()
        {
            audioManager?.PlayLaneSwitch();
        }

        private void HandleRunnerJumped()
        {
            audioManager?.PlayJump();
        }

        private void HandleRunnerSlid()
        {
            slideDustTimer = 0f;
            audioManager?.PlaySlide();
        }

        private void HandleWaterShotFired(bool overdrive)
        {
            audioManager?.PlayWaterShoot(overdrive);
        }

        private void HandleMoveLeft()
        {
            if (currentState == GameState.Playing && runner != null)
            {
                runner.RequestMoveLeft();
            }
        }

        private void HandleMoveRight()
        {
            if (currentState == GameState.Playing && runner != null)
            {
                runner.RequestMoveRight();
            }
        }

        private void HandleJump()
        {
            if (currentState == GameState.Playing && runner != null)
            {
                runner.RequestJump();
            }
        }

        private void HandleSlide()
        {
            if (currentState == GameState.Playing && runner != null)
            {
                runner.RequestSlide();
            }
        }

        private void HandlePauseToggle()
        {
            if (currentState == GameState.Playing || currentState == GameState.Paused)
            {
                TogglePause();
            }
        }

        private void TriggerCameraShake()
        {
            shakeTimeRemaining = hitShakeDuration;
        }

        private void UpdateCameraShake(float unscaledDt)
        {
            if (mainCamera == null)
            {
                return;
            }

            if (shakeTimeRemaining <= 0f)
            {
                ResetCameraPosition();
                return;
            }

            shakeTimeRemaining = Mathf.Max(0f, shakeTimeRemaining - unscaledDt);
            float factor = shakeTimeRemaining / Mathf.Max(0.01f, hitShakeDuration);
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * (hitShakeMagnitude * factor);
            Vector3 basePos = Pseudo3DProjection.CameraBasePosition;
            mainCamera.transform.position = new Vector3(basePos.x + jitter.x, basePos.y + jitter.y, basePos.z);
        }

        private void ResetCameraPosition()
        {
            if (mainCamera != null)
            {
                mainCamera.transform.position = Pseudo3DProjection.CameraBasePosition;
            }
        }

        private void SetState(GameState newState)
        {
            currentState = newState;
            OnStateChanged?.Invoke(currentState);
        }
    }
}
