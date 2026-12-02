using UnityEngine;
using TirtaBorneo.Track;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Collectible water canister/orb that restores +1 HP or triggers Hydro Overdrive at full HP.
    /// </summary>
    public class WaterPickup : TrackEntity
    {
        [Header("Bob Animation")]
        [SerializeField] private float baseHeight = 0.65f;
        [SerializeField] private float bobAmplitude = 0.15f;
        [SerializeField] private float bobSpeed = 4.5f;

        private float bobTimer;
        private bool isCollected;

        /// <summary>True once collected by the player on this spawn.</summary>
        public bool IsCollected
        {
            get => isCollected;
            set => isCollected = value;
        }

        /// <summary>Resets pickup state when retrieved from ObjectPoolManager.</summary>
        public void OnSpawnFromPool(float lanePos, float zDepth)
        {
            isCollected = false;
            bobTimer = lanePos * 1.2f;
            SetLogicalPosition(lanePos, baseHeight, zDepth);
        }

        /// <summary>Updates floating bob motion and pseudo-3D projection.</summary>
        public void StepVisuals(float dt)
        {
            bobTimer += dt * bobSpeed;
            HeightOffset = baseHeight + Mathf.Sin(bobTimer) * bobAmplitude;
            ApplyProjection();
        }
    }
}
