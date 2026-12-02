using System;
using UnityEngine;

namespace TirtaBorneo.Managers
{
    /// <summary>
    /// Tracks distance points, extinguish bonuses, combo multiplier (x1-x5), and PlayerPrefs high scores.
    /// </summary>
    public class ScoreComboManager : MonoBehaviour
    {
        private const string HighScorePrefKey = "TirtaBorneo_HighScore";
        private const string BestDistancePrefKey = "TirtaBorneo_BestDistance";
        private const int MaxComboMultiplier = 5;
        private const int MissedBurningResetThreshold = 3;

        private int score;
        private int comboMultiplier = 1;
        private int extinguishedCount;
        private int missedBurningStreak;
        private int lastAwardedTenMeterStep;
        private int highScore;
        private int bestDistanceMeters;
        private bool isNewHighScore;

        /// <summary>Raised whenever total score changes.</summary>
        public event Action<int> OnScoreChanged;

        /// <summary>Raised whenever combo multiplier changes (comboValue, didIncrease).</summary>
        public event Action<int, bool> OnComboChanged;

        /// <summary>Current run score.</summary>
        public int Score => score;

        /// <summary>Current combo multiplier in [1..5].</summary>
        public int ComboMultiplier => comboMultiplier;

        /// <summary>Number of burning obstacles extinguished during this run.</summary>
        public int ExtinguishedCount => extinguishedCount;

        /// <summary>Persisted local high score.</summary>
        public int HighScore => highScore;

        /// <summary>Persisted best distance in meters.</summary>
        public int BestDistanceMeters => bestDistanceMeters;

        /// <summary>True when the completed run beat the previous high score.</summary>
        public bool IsNewHighScore => isNewHighScore;

        private void Awake()
        {
            LoadRecords();
        }

        /// <summary>Awards +10 points for every 10 meters traveled.</summary>
        public void UpdateDistanceScore(float distanceMeters)
        {
            int tenMeterSteps = Mathf.FloorToInt(distanceMeters / 10f);
            if (tenMeterSteps <= lastAwardedTenMeterStep)
            {
                return;
            }

            int deltaSteps = tenMeterSteps - lastAwardedTenMeterStep;
            lastAwardedTenMeterStep = tenMeterSteps;
            AddScoreRaw(deltaSteps * 10);
        }

        /// <summary>Awards extinguish points multiplied by current combo and increments combo up to x5.</summary>
        public void AddExtinguishScore(int basePoints)
        {
            extinguishedCount++;
            missedBurningStreak = 0;

            AddScoreRaw(basePoints * comboMultiplier);

            if (comboMultiplier < MaxComboMultiplier)
            {
                comboMultiplier++;
                OnComboChanged?.Invoke(comboMultiplier, true);
            }
            else
            {
                OnComboChanged?.Invoke(comboMultiplier, true);
            }
        }

        /// <summary>Awards bonus points (clean pass or full-HP pickup) without altering combo.</summary>
        public void AddBonusScore(int basePoints)
        {
            if (basePoints <= 0)
            {
                return;
            }

            AddScoreRaw(basePoints * comboMultiplier);
        }

        /// <summary>Tracks passing a combo-eligible burning obstacle unextinguished; resets combo at 3 misses.</summary>
        public void RegisterMissedBurningObstacle()
        {
            if (comboMultiplier <= 1)
            {
                missedBurningStreak = 0;
                return;
            }

            missedBurningStreak++;
            if (missedBurningStreak >= MissedBurningResetThreshold)
            {
                ResetCombo();
            }
        }

        /// <summary>Resets combo multiplier back to x1 when hit by an obstacle.</summary>
        public void RegisterPlayerHit()
        {
            ResetCombo();
        }

        /// <summary>Finalizes run records and saves new High Score / Best Distance to PlayerPrefs.</summary>
        public void FinalizeRun(float finalDistanceMeters)
        {
            int roundedDistance = Mathf.FloorToInt(finalDistanceMeters);
            isNewHighScore = score > highScore;

            if (isNewHighScore)
            {
                highScore = score;
                PlayerPrefs.SetInt(HighScorePrefKey, highScore);
            }

            if (roundedDistance > bestDistanceMeters)
            {
                bestDistanceMeters = roundedDistance;
                PlayerPrefs.SetInt(BestDistancePrefKey, bestDistanceMeters);
            }

            PlayerPrefs.Save();
        }

        /// <summary>Resets run score, combo, and counters.</summary>
        public void ResetRun()
        {
            score = 0;
            comboMultiplier = 1;
            extinguishedCount = 0;
            missedBurningStreak = 0;
            lastAwardedTenMeterStep = 0;
            isNewHighScore = false;

            OnScoreChanged?.Invoke(score);
            OnComboChanged?.Invoke(comboMultiplier, false);
        }

        private void LoadRecords()
        {
            highScore = PlayerPrefs.GetInt(HighScorePrefKey, 0);
            bestDistanceMeters = PlayerPrefs.GetInt(BestDistancePrefKey, 0);
        }

        private void AddScoreRaw(int points)
        {
            if (points <= 0)
            {
                return;
            }

            score += points;
            OnScoreChanged?.Invoke(score);
        }

        private void ResetCombo()
        {
            missedBurningStreak = 0;
            if (comboMultiplier != 1)
            {
                comboMultiplier = 1;
                OnComboChanged?.Invoke(comboMultiplier, false);
            }
        }
    }
}
