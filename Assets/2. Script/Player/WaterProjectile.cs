using UnityEngine;
using TirtaBorneo.Track;

namespace TirtaBorneo.Player
{
    /// <summary>
    /// Pooled water projectile moving forward along a lane in Logical Track Space.
    /// </summary>
    public class WaterProjectile : TrackEntity
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 95.0f;
        [SerializeField] private float maxRange = 45.0f;

        private float prevZDepth;
        private float damage;
        private bool isOverdrive;

        /// <summary>Z-depth from the previous simulation step (for swept collision checks).</summary>
        public float PrevZDepth => prevZDepth;

        /// <summary>Fire damage inflicted on impact.</summary>
        public float Damage => damage;

        /// <summary>True when fired during Hydro Overdrive.</summary>
        public bool IsOverdrive => isOverdrive;

        /// <summary>Initializes projectile state and projects onto screen immediately.</summary>
        public void Launch(float lanePos, float heightOffset, float startZ, float shotDamage, bool overdrive)
        {
            prevZDepth = startZ;
            damage = shotDamage;
            isOverdrive = overdrive;

            BaseScale = overdrive ? new Vector3(1.15f, 1.15f, 1f) : new Vector3(0.85f, 0.85f, 1f);
            if (PrimaryRenderer != null)
            {
                PrimaryRenderer.color = overdrive
                    ? new Color(0.35f, 1f, 1f, 1f)
                    : new Color(0f, 0.90f, 1f, 1f);
            }

            SetLogicalPosition(lanePos, heightOffset, startZ);
        }

        /// <summary>
        /// Advances projectile forward along +Z. Returns true once it exceeds MaxRange.
        /// </summary>
        public bool Step(float dt)
        {
            prevZDepth = ZDepth;
            ZDepth += speed * dt;
            ApplyProjection();
            return ZDepth >= maxRange;
        }
    }
}
