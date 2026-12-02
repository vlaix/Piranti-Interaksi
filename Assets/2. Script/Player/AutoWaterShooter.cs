using System;
using System.Collections.Generic;
using UnityEngine;
using TirtaBorneo.Managers;

namespace TirtaBorneo.Player
{
    /// <summary>
    /// Continuously fires pooled WaterProjectiles forward along the player's current lane.
    /// Supports 2x Hydro Overdrive damage bursts when collecting water at full HP.
    /// </summary>
    public class AutoWaterShooter : MonoBehaviour
    {
        [Header("Fire Settings")]
        [SerializeField] private float fireRate = 10f;
        [SerializeField] private float baseDamagePerShot = 14f;
        [SerializeField] private float overdriveMultiplier = 2f;
        [SerializeField] private float overdriveDuration = 5.0f;
        [SerializeField] private float muzzleZOffset = 1.1f;
        [SerializeField] private float muzzleHeightOffset = 0.85f;

        [Header("Dependencies")]
        [SerializeField] private RunnerController runner;
        [SerializeField] private ObjectPoolManager poolManager;

        private readonly List<WaterProjectile> activeProjectiles = new List<WaterProjectile>(32);

        private float fireCooldown;
        private float overdriveRemaining;

        /// <summary>Raised when Hydro Overdrive starts or expires.</summary>
        public event Action<bool, float> OnOverdriveChanged;

        /// <summary>Raised whenever a water projectile is fired (bool isOverdrive).</summary>
        public event Action<bool> OnShotFired;

        /// <summary>All currently flying water projectiles.</summary>
        public IReadOnlyList<WaterProjectile> ActiveProjectiles => activeProjectiles;

        /// <summary>True while Hydro Overdrive (2x water damage) is active.</summary>
        public bool IsOverdriveActive => overdriveRemaining > 0f;

        /// <summary>Seconds remaining in Hydro Overdrive.</summary>
        public float OverdriveRemaining => overdriveRemaining;

        /// <summary>Configured Hydro Overdrive duration.</summary>
        public float OverdriveDuration => overdriveDuration;

        /// <summary>Activates or refreshes Hydro Overdrive for the given duration.</summary>
        public void ActivateOverdrive(float duration = -1f)
        {
            float targetDuration = duration > 0f ? duration : overdriveDuration;
            overdriveRemaining = Mathf.Max(overdriveRemaining, targetDuration);
            OnOverdriveChanged?.Invoke(true, overdriveRemaining);
        }

        /// <summary>Fires projectiles at fireRate and steps all active projectiles forward.</summary>
        public void StepShooting(float dt, bool isPlaying)
        {
            if (overdriveRemaining > 0f)
            {
                overdriveRemaining = Mathf.Max(0f, overdriveRemaining - dt);
                if (overdriveRemaining <= 0f)
                {
                    OnOverdriveChanged?.Invoke(false, 0f);
                }
            }

            if (isPlaying && runner != null && poolManager != null)
            {
                fireCooldown -= dt;
                float interval = 1f / Mathf.Max(0.5f, fireRate);
                while (fireCooldown <= 0f)
                {
                    fireCooldown += interval;
                    SpawnShot();
                }
            }

            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                WaterProjectile proj = activeProjectiles[i];
                if (proj == null)
                {
                    activeProjectiles.RemoveAt(i);
                    continue;
                }

                if (proj.Step(dt))
                {
                    activeProjectiles.RemoveAt(i);
                    poolManager.ReturnProjectile(proj);
                }
            }
        }

        /// <summary>Returns a projectile to the pool immediately upon hitting an obstacle.</summary>
        public void ReturnProjectile(WaterProjectile proj)
        {
            if (proj == null)
            {
                return;
            }

            activeProjectiles.Remove(proj);
            if (poolManager != null)
            {
                poolManager.ReturnProjectile(proj);
            }
        }

        /// <summary>Clears all active projectiles and resets Hydro Overdrive.</summary>
        public void ResetShooter()
        {
            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                if (activeProjectiles[i] != null && poolManager != null)
                {
                    poolManager.ReturnProjectile(activeProjectiles[i]);
                }
            }

            activeProjectiles.Clear();
            fireCooldown = 0f;

            if (overdriveRemaining > 0f)
            {
                overdriveRemaining = 0f;
                OnOverdriveChanged?.Invoke(false, 0f);
            }
        }

        private void SpawnShot()
        {
            WaterProjectile proj = poolManager.GetProjectile();
            if (proj == null)
            {
                return;
            }

            bool overdrive = IsOverdriveActive;
            float damage = baseDamagePerShot * (overdrive ? overdriveMultiplier : 1f);
            float nozzleY = runner.IsSliding ? 0.45f : muzzleHeightOffset;
            float height = runner.HeightOffset + nozzleY;
            proj.Launch(runner.CurrentLaneFloat, height, muzzleZOffset, damage, overdrive);
            activeProjectiles.Add(proj);
            OnShotFired?.Invoke(overdrive);
        }
    }
}
