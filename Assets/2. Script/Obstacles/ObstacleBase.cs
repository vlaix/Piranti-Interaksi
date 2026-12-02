using UnityEngine;
using TirtaBorneo.Player;
using TirtaBorneo.Track;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Supported obstacle archetypes defined in GDD.md.
    /// </summary>
    public enum ObstacleType
    {
        BurningTrunk,
        BurningBush,
        LowLog,
        HighBranch
    }

    /// <summary>
    /// Base class for pseudo-3D track obstacles with optional FireHP, world-space fire bar,
    /// and deterministic logical collision against RunnerController.
    /// </summary>
    public abstract class ObstacleBase : TrackEntity
    {
        [Header("Obstacle Visuals")]
        [SerializeField] private SpriteRenderer flameRenderer;
        [SerializeField] private SpriteRenderer extinguishedRenderer;
        [SerializeField] private Transform hpBarRoot;
        [SerializeField] private Transform hpBarFill;

        private float currentFireHp;
        private bool isSolidHazard = true;
        private bool hasResolvedPlayerInteraction;
        private float flickerPhase;
        private float hitFlashTimer;
        private Color primaryBaseColor = Color.white;
        private Color flameBaseColor = Color.white;
        private bool colorsCached;

        /// <summary>Archetype identifier for pooling and scoring.</summary>
        public abstract ObstacleType Type { get; }

        /// <summary>Maximum fire health (0 if non-burning).</summary>
        public abstract float MaxFireHP { get; }

        /// <summary>Score awarded when this obstacle's fire is extinguished.</summary>
        public virtual int ExtinguishPoints => 0;

        /// <summary>Score awarded when passed cleanly without collision.</summary>
        public virtual int CleanPassPoints => 0;

        /// <summary>True when passing this obstacle while still burning should count toward combo decay.</summary>
        public virtual bool RequiresExtinguishForCombo => false;

        /// <summary>Remaining fire HP.</summary>
        public float CurrentFireHP => currentFireHp;

        /// <summary>True while fire is still active on this obstacle.</summary>
        public bool IsBurning => currentFireHp > 0f;

        /// <summary>True while this obstacle can still collide with the player.</summary>
        public bool IsSolidHazard
        {
            get => isSolidHazard;
            protected set => isSolidHazard = value;
        }

        /// <summary>True once the player has collided with or cleanly passed this obstacle.</summary>
        public bool HasResolvedPlayerInteraction
        {
            get => hasResolvedPlayerInteraction;
            set => hasResolvedPlayerInteraction = value;
        }

        protected SpriteRenderer FlameRenderer => flameRenderer;
        protected SpriteRenderer ExtinguishedRenderer => extinguishedRenderer;

        protected override void Awake()
        {
            base.Awake();
            CacheBaseColors();
        }

        /// <summary>Resets state when pulled from ObjectPoolManager.</summary>
        public virtual void OnSpawnFromPool(float lanePos, float zDepth)
        {
            CacheBaseColors();
            currentFireHp = MaxFireHP;
            isSolidHazard = true;
            hasResolvedPlayerInteraction = false;
            hitFlashTimer = 0f;
            flickerPhase = lanePos * 1.7f + zDepth * 0.1f;

            if (PrimaryRenderer != null)
            {
                PrimaryRenderer.enabled = true;
                PrimaryRenderer.color = primaryBaseColor;
            }

            if (flameRenderer != null)
            {
                flameRenderer.enabled = MaxFireHP > 0f;
                flameRenderer.color = flameBaseColor;
                flameRenderer.transform.localScale = Vector3.one;
            }

            if (extinguishedRenderer != null)
            {
                extinguishedRenderer.enabled = false;
            }

            UpdateFireBar();
            SetLogicalPosition(lanePos, 0f, zDepth);
        }

        /// <summary>Animates flame flicker and hit-flash decay.</summary>
        public virtual void TickVisuals(float dt)
        {
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer = Mathf.Max(0f, hitFlashTimer - dt);
                RestoreBaseColorsWithCurrentAlpha();
            }

            if (IsBurning && flameRenderer != null && flameRenderer.enabled)
            {
                flickerPhase += dt * 14f;
                float pulseX = 1f + Mathf.Sin(flickerPhase) * 0.07f;
                float pulseY = 1f + Mathf.Cos(flickerPhase * 1.3f) * 0.10f;
                flameRenderer.transform.localScale = new Vector3(pulseX, pulseY, 1f);
            }
        }

        /// <summary>
        /// Applies water projectile damage. Returns true if the fire was extinguished on this hit.
        /// </summary>
        public bool TakeWaterDamage(float damage)
        {
            if (!IsBurning || damage <= 0f)
            {
                return false;
            }

            currentFireHp = Mathf.Max(0f, currentFireHp - damage);
            hitFlashTimer = 0.06f;
            ApplyHitFlashColor();
            UpdateFireBar();

            if (currentFireHp <= 0f)
            {
                OnFireExtinguished();
                return true;
            }

            return false;
        }

        /// <summary>Evaluates deterministic logical hit against RunnerController posture.</summary>
        public abstract bool DoesHitPlayer(RunnerController player);

        /// <summary>Called when fire HP drops to 0.</summary>
        protected virtual void OnFireExtinguished()
        {
            if (flameRenderer != null)
            {
                flameRenderer.enabled = false;
            }

            if (extinguishedRenderer != null)
            {
                extinguishedRenderer.enabled = true;
            }

            UpdateFireBar();
        }

        /// <summary>Assigns optional visual child references from setup/prefab code.</summary>
        public void ConfigureObstacleVisuals(
            SpriteRenderer flame,
            SpriteRenderer extinguished,
            Transform barRoot,
            Transform barFill)
        {
            flameRenderer = flame;
            extinguishedRenderer = extinguished;
            hpBarRoot = barRoot;
            hpBarFill = barFill;
            colorsCached = false;
            CacheBaseColors();
        }

        private void UpdateFireBar()
        {
            bool showBar = MaxFireHP > 0f && IsBurning;
            if (hpBarRoot != null)
            {
                hpBarRoot.gameObject.SetActive(showBar);
            }

            if (showBar && hpBarFill != null)
            {
                float ratio = Mathf.Clamp01(currentFireHp / MaxFireHP);
                Vector3 s = hpBarFill.localScale;
                s.x = ratio;
                hpBarFill.localScale = s;
            }
        }

        private void CacheBaseColors()
        {
            if (colorsCached)
            {
                return;
            }

            primaryBaseColor = PrimaryRenderer != null ? PrimaryRenderer.color : Color.white;
            flameBaseColor = flameRenderer != null ? flameRenderer.color : Color.white;
            colorsCached = true;
        }

        private void ApplyHitFlashColor()
        {
            if (PrimaryRenderer != null)
            {
                Color c = PrimaryRenderer.color;
                PrimaryRenderer.color = new Color(1f, 0.96f, 0.85f, c.a);
            }

            if (flameRenderer != null)
            {
                Color c = flameRenderer.color;
                flameRenderer.color = new Color(0.75f, 0.97f, 1f, c.a);
            }
        }

        private void RestoreBaseColorsWithCurrentAlpha()
        {
            if (hitFlashTimer > 0f)
            {
                return;
            }

            if (PrimaryRenderer != null)
            {
                Color c = primaryBaseColor;
                c.a = PrimaryRenderer.color.a;
                PrimaryRenderer.color = c;
            }

            if (flameRenderer != null)
            {
                Color c = flameBaseColor;
                c.a = flameRenderer.color.a;
                flameRenderer.color = c;
            }
        }
    }
}
