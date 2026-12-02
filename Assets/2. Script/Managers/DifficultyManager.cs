using UnityEngine;

namespace TirtaBorneo.Managers
{
    /// <summary>
    /// Tracks distance traveled, endless run speed scaling, and wildfire wave zones.
    /// </summary>
    public class DifficultyManager : MonoBehaviour
    {
        [Header("Speed & Distance Scaling")]
        [SerializeField] private float initialRunSpeed = 28.0f;
        [SerializeField] private float speedIncrementPer250m = 1.5f;
        [SerializeField] private float maxRunSpeed = 62.0f;
        [SerializeField] private float metersPerZUnit = 0.5f;

        private float distanceMeters;
        private float currentRunSpeed;

        /// <summary>Total distance run in meters.</summary>
        public float DistanceMeters => distanceMeters;

        /// <summary>Current forward run speed in Z-units per second.</summary>
        public float CurrentRunSpeed => currentRunSpeed;

        /// <summary>Current endless zone (1: 0-400m, 2: 400-1200m, 3: 1200m+).</summary>
        public int CurrentZone
        {
            get
            {
                if (distanceMeters < 400f)
                {
                    return 1;
                }

                return distanceMeters < 1200f ? 2 : 3;
            }
        }

        /// <summary>Display label for the active wildfire zone.</summary>
        public string CurrentZoneLabel => CurrentZone switch
        {
            1 => "Zona 1: Pinggir Hutan",
            2 => "Zona 2: Lahan Gambut",
            _ => "Zona 3: Inti Karhutla"
        };

        private void Awake()
        {
            ResetDifficulty();
        }

        /// <summary>Advances distance and smoothly updates run speed up to maxRunSpeed.</summary>
        public void StepDistance(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            distanceMeters += currentRunSpeed * metersPerZUnit * dt;
            float bonusSpeed = (distanceMeters / 250f) * speedIncrementPer250m;
            currentRunSpeed = Mathf.Min(maxRunSpeed, initialRunSpeed + bonusSpeed);
        }

        /// <summary>Resets distance and run speed back to starting values.</summary>
        public void ResetDifficulty()
        {
            distanceMeters = 0f;
            currentRunSpeed = initialRunSpeed;
        }
    }
}
