using UnityEngine;

namespace TirtaBorneo.Track
{
    /// <summary>
    /// Deterministic 2D pseudo-3D perspective projection math for Tirta Borneo.
    /// Maps Logical Track Space (lanePos, heightOffset, zDepth) onto 2D camera world coordinates.
    /// </summary>
    public static class Pseudo3DProjection
    {
        public const float CameraOrthoSize = 8.4375f;
        public static readonly Vector3 CameraBasePosition = new Vector3(0f, 8.4375f, -10f);

        public const float VanishingX = 0.0f;
        public const float HorizonY = 11.2f;
        public const float PlayerGroundY = 2.2f;

        public const float FocalLength = 15.0f;
        public const float LaneWidthAtPlayer = 5.0f;

        public const float MaxSpawnDepth = 100.0f;
        public const float DespawnDepth = -12.0f;

        public const float HitDepthWindow = 1.6f;
        public const float LaneHitThreshold = 0.45f;

        /// <summary>
        /// Computes the perspective scale factor p = FocalLength / (FocalLength + clampedZ).
        /// </summary>
        public static float GetPerspectiveScale(float zDepth)
        {
            float clampedZ = Mathf.Max(zDepth, -FocalLength + 0.5f);
            return FocalLength / (FocalLength + clampedZ);
        }

        /// <summary>
        /// Projects logical track coordinates (lanePos, heightOffset, zDepth) into 2D screen-world space.
        /// </summary>
        public static Vector3 ProjectToScreen(float lanePos, float heightOffset, float zDepth)
        {
            float p = GetPerspectiveScale(zDepth);
            float screenX = VanishingX + (lanePos * LaneWidthAtPlayer) * p;
            float screenY = HorizonY - (HorizonY - PlayerGroundY) * p + (heightOffset * p);
            return new Vector3(screenX, screenY, 0f);
        }

        /// <summary>
        /// Computes deterministic SpriteRenderer sorting order based on Z-depth.
        /// </summary>
        public static int GetSortingOrder(float zDepth, int subOrderOffset = 0)
        {
            return Mathf.Clamp(Mathf.RoundToInt(1000f - zDepth * 10f) + subOrderOffset, -500, 1500);
        }
    }
}
