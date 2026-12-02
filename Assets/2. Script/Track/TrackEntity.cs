using UnityEngine;

namespace TirtaBorneo.Track
{
    /// <summary>
    /// Base component for any gameplay or scenery object positioned in Logical Track Space
    /// and projected onto the 2D camera plane each frame.
    /// </summary>
    public class TrackEntity : MonoBehaviour
    {
        [Header("Logical Track Coordinates")]
        [SerializeField] private float lanePos;
        [SerializeField] private float heightOffset;
        [SerializeField] private float zDepth;

        [Header("Projection & Rendering")]
        [SerializeField] private Vector3 baseScale = Vector3.one;
        [SerializeField] private int sortingSubOrder;
        [SerializeField] private SpriteRenderer primaryRenderer;
        [SerializeField] private SpriteRenderer[] additionalRenderers;
        [SerializeField] private int[] additionalSortingOffsets;
        [SerializeField] private bool fadeAtHorizon = true;

        private float primaryBaseAlpha = 1f;
        private float[] additionalBaseAlphas;
        private bool baseAlphasCached;

        /// <summary>Continuous lane coordinate (-1 left, 0 center, +1 right).</summary>
        public float LanePos
        {
            get => lanePos;
            set => lanePos = value;
        }

        /// <summary>Logical vertical height above ground plane.</summary>
        public float HeightOffset
        {
            get => heightOffset;
            set => heightOffset = value;
        }

        /// <summary>Logical depth forward from the player plane (0 at player, 100 at horizon).</summary>
        public float ZDepth
        {
            get => zDepth;
            set => zDepth = value;
        }

        /// <summary>Unscaled world scale at zDepth = 0.</summary>
        public Vector3 BaseScale
        {
            get => baseScale;
            set => baseScale = value;
        }

        /// <summary>Primary SpriteRenderer attached to this entity.</summary>
        public SpriteRenderer PrimaryRenderer => primaryRenderer;

        protected virtual void Awake()
        {
            if (primaryRenderer == null)
            {
                primaryRenderer = GetComponent<SpriteRenderer>();
            }

            CacheBaseAlphas();
        }

        /// <summary>
        /// Sets logical coordinates and immediately applies pseudo-3D screen projection.
        /// </summary>
        public void SetLogicalPosition(float newLanePos, float newHeightOffset, float newZDepth)
        {
            lanePos = newLanePos;
            heightOffset = newHeightOffset;
            zDepth = newZDepth;
            ApplyProjection();
        }

        /// <summary>
        /// Projects logical coordinates onto 2D transform position, scale, sorting order, and horizon fade.
        /// </summary>
        public virtual void ApplyProjection()
        {
            float p = Pseudo3DProjection.GetPerspectiveScale(zDepth);
            transform.position = Pseudo3DProjection.ProjectToScreen(lanePos, heightOffset, zDepth);
            transform.localScale = baseScale * p;

            if (!baseAlphasCached)
            {
                CacheBaseAlphas();
            }

            float horizonAlpha = fadeAtHorizon ? EvaluateHorizonAlpha(zDepth) : 1f;

            if (primaryRenderer != null)
            {
                primaryRenderer.sortingOrder = Pseudo3DProjection.GetSortingOrder(zDepth, sortingSubOrder);
                ApplyAlpha(primaryRenderer, primaryBaseAlpha * horizonAlpha);
            }

            if (additionalRenderers == null)
            {
                return;
            }

            for (int i = 0; i < additionalRenderers.Length; i++)
            {
                SpriteRenderer extra = additionalRenderers[i];
                if (extra == null)
                {
                    continue;
                }

                int offset = (additionalSortingOffsets != null && i < additionalSortingOffsets.Length)
                    ? additionalSortingOffsets[i]
                    : (i + 1);

                extra.sortingOrder = Pseudo3DProjection.GetSortingOrder(zDepth, sortingSubOrder + offset);

                float baseAlpha = (additionalBaseAlphas != null && i < additionalBaseAlphas.Length)
                    ? additionalBaseAlphas[i]
                    : 1f;
                ApplyAlpha(extra, baseAlpha * horizonAlpha);
            }
        }

        /// <summary>
        /// Assigns primary and child renderers cleanly (used during setup/prefab generation).
        /// </summary>
        public void ConfigureRenderers(
            SpriteRenderer primary,
            Vector3 scaleAtPlayer,
            int subOrder = 0,
            SpriteRenderer[] extras = null,
            int[] extraOffsets = null,
            bool enableHorizonFade = true)
        {
            primaryRenderer = primary;
            baseScale = scaleAtPlayer;
            sortingSubOrder = subOrder;
            additionalRenderers = extras;
            additionalSortingOffsets = extraOffsets;
            fadeAtHorizon = enableHorizonFade;
            baseAlphasCached = false;
            CacheBaseAlphas();
        }

        protected float EvaluateHorizonAlpha(float depth)
        {
            if (depth <= 88f)
            {
                return 1f;
            }

            return Mathf.Clamp01(1f - (depth - 88f) / (Pseudo3DProjection.MaxSpawnDepth - 88f));
        }

        private void CacheBaseAlphas()
        {
            primaryBaseAlpha = primaryRenderer != null ? primaryRenderer.color.a : 1f;

            if (additionalRenderers != null)
            {
                additionalBaseAlphas = new float[additionalRenderers.Length];
                for (int i = 0; i < additionalRenderers.Length; i++)
                {
                    additionalBaseAlphas[i] = additionalRenderers[i] != null ? additionalRenderers[i].color.a : 1f;
                }
            }
            else
            {
                additionalBaseAlphas = null;
            }

            baseAlphasCached = true;
        }

        private static void ApplyAlpha(SpriteRenderer renderer, float targetAlpha)
        {
            Color c = renderer.color;
            if (!Mathf.Approximately(c.a, targetAlpha))
            {
                c.a = targetAlpha;
                renderer.color = c;
            }
        }
    }
}
