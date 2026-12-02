using System;
using UnityEngine;
using TirtaBorneo.Track;

namespace TirtaBorneo.Player
{
    /// <summary>
    /// Controls player lane movement (-1, 0, +1), parabolic jump, slide/fast-fall,
    /// input buffering, and sprite animation in Logical Track Space at Z = 0.
    /// </summary>
    public class RunnerController : MonoBehaviour
    {
        private enum BufferedAction
        {
            None,
            MoveLeft,
            MoveRight,
            Jump,
            Slide
        }

        [Header("Kinematics")]
        [SerializeField] private float laneSwitchDuration = 0.16f;
        [SerializeField] private float inputBufferWindow = 0.15f;
        [SerializeField] private float jumpHeight = 3.6f;
        [SerializeField] private float jumpDuration = 0.65f;
        [SerializeField] private float lowLogClearHeight = 1.2f;
        [SerializeField] private float slideDuration = 0.70f;
        [SerializeField] private float fastFallDuration = 0.07f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer shadowRenderer;
        [SerializeField] private Vector3 baseScale = new Vector3(1.1f, 1.1f, 1f);
        [SerializeField] private Vector3 shadowBaseScale = new Vector3(1.0f, 0.38f, 1f);
        [SerializeField] private float runAnimationFps = 8f;
        [SerializeField] private float leanAngleDeg = 11f;
        [SerializeField] private Sprite[] runSprites;
        [SerializeField] private Sprite leanLeftSprite;
        [SerializeField] private Sprite leanRightSprite;
        [SerializeField] private Sprite jumpSprite;
        [SerializeField] private Sprite[] slideSprites;
        [SerializeField] private Sprite hurtSprite;

        private int targetLane;
        private float startLaneFloat;
        private float currentLaneFloat;
        private float laneSwitchElapsed;
        private bool isSwitchingLane;

        private bool isJumping;
        private float jumpElapsed;
        private bool isFastFalling;
        private float fastFallElapsed;
        private float fastFallStartHeight;

        private bool isSliding;
        private float slideElapsed;

        private float heightOffset;
        private float hurtPoseTimer;
        private float runAnimTimer;

        private BufferedAction bufferedAction = BufferedAction.None;
        private float bufferedActionExpireTime = -1f;

        /// <summary>Discrete target lane (-1 left, 0 center, +1 right).</summary>
        public int TargetLane => targetLane;

        /// <summary>Smoothly interpolated lane position in [-1, +1].</summary>
        public float CurrentLaneFloat => currentLaneFloat;

        /// <summary>Current vertical height above ground plane.</summary>
        public float HeightOffset => heightOffset;

        /// <summary>Fixed player Z-depth (always 0).</summary>
        public float ZDepth => 0f;

        /// <summary>True while in air (jumping or fast-falling).</summary>
        public bool IsJumping => isJumping || isFastFalling;

        /// <summary>True while crouching/sliding under overhead branches.</summary>
        public bool IsSliding => isSliding;

        /// <summary>True when player vertical height clears LowLog obstacles.</summary>
        public bool CanClearLowLog => heightOffset >= lowLogClearHeight;

        /// <summary>Primary SpriteRenderer used for damage blink feedback.</summary>
        public SpriteRenderer BodyRenderer => bodyRenderer;

        /// <summary>Raised when the player begins switching lanes.</summary>
        public event Action OnLaneSwitched;

        /// <summary>Raised when the player initiates a jump.</summary>
        public event Action OnJumped;

        /// <summary>Raised when the player enters a slide.</summary>
        public event Action OnSlid;

        private void Awake()
        {
            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            ApplyVisualProjection();
        }

        /// <summary>Requests a one-lane shift to the left (buffered if mid-switch).</summary>
        public void RequestMoveLeft()
        {
            if (isSwitchingLane)
            {
                BufferAction(BufferedAction.MoveLeft);
                return;
            }

            TryStartLaneSwitch(-1);
        }

        /// <summary>Requests a one-lane shift to the right (buffered if mid-switch).</summary>
        public void RequestMoveRight()
        {
            if (isSwitchingLane)
            {
                BufferAction(BufferedAction.MoveRight);
                return;
            }

            TryStartLaneSwitch(1);
        }

        /// <summary>Starts a parabolic jump; cancels an active slide immediately.</summary>
        public void RequestJump()
        {
            if (isJumping || isFastFalling)
            {
                BufferAction(BufferedAction.Jump);
                return;
            }

            StartJump();
        }

        /// <summary>Starts a slide, or triggers an immediate fast-fall into slide if airborne.</summary>
        public void RequestSlide()
        {
            if (isJumping)
            {
                isJumping = false;
                isFastFalling = true;
                fastFallElapsed = 0f;
                fastFallStartHeight = heightOffset;
                return;
            }

            if (isFastFalling)
            {
                return;
            }

            StartSlide();
        }

        /// <summary>Advances kinematics, buffered actions, sprite state, and pseudo-3D projection.</summary>
        public void StepRunner(float dt, float currentRunSpeed)
        {
            if (hurtPoseTimer > 0f)
            {
                hurtPoseTimer = Mathf.Max(0f, hurtPoseTimer - dt);
            }

            StepLaneSwitch(dt);
            StepVerticalState(dt);
            ConsumeBufferedActionIfReady();
            UpdateVisualState(dt, currentRunSpeed);
            ApplyVisualProjection();
        }

        /// <summary>Displays the hurt pose briefly upon collision.</summary>
        public void TriggerHurtPose(float duration = 0.35f)
        {
            hurtPoseTimer = Mathf.Max(hurtPoseTimer, duration);
        }

        /// <summary>Resets runner to center lane on the ground.</summary>
        public void ResetRunner()
        {
            targetLane = 0;
            startLaneFloat = 0f;
            currentLaneFloat = 0f;
            laneSwitchElapsed = 0f;
            isSwitchingLane = false;

            isJumping = false;
            jumpElapsed = 0f;
            isFastFalling = false;
            fastFallElapsed = 0f;
            isSliding = false;
            slideElapsed = 0f;
            heightOffset = 0f;
            hurtPoseTimer = 0f;
            runAnimTimer = 0f;
            bufferedAction = BufferedAction.None;
            bufferedActionExpireTime = -1f;

            if (bodyRenderer != null)
            {
                Color c = bodyRenderer.color;
                c.a = 1f;
                bodyRenderer.color = c;
            }

            UpdateVisualState(0f, 28f);
            ApplyVisualProjection();
        }

        /// <summary>Assigns placeholder sprites and renderers from setup code.</summary>
        public void SetVisualReferences(
            SpriteRenderer body,
            SpriteRenderer shadow,
            Sprite[] runFrames,
            Sprite leanLeft,
            Sprite leanRight,
            Sprite jump,
            Sprite[] slideFrames,
            Sprite hurt)
        {
            bodyRenderer = body;
            shadowRenderer = shadow;
            runSprites = runFrames;
            leanLeftSprite = leanLeft;
            leanRightSprite = leanRight;
            jumpSprite = jump;
            slideSprites = slideFrames;
            hurtSprite = hurt;
        }

        private void TryStartLaneSwitch(int delta)
        {
            int nextLane = Mathf.Clamp(targetLane + delta, -1, 1);
            if (nextLane == targetLane)
            {
                return;
            }

            startLaneFloat = currentLaneFloat;
            targetLane = nextLane;
            laneSwitchElapsed = 0f;
            isSwitchingLane = true;
            OnLaneSwitched?.Invoke();
        }

        private void StartJump()
        {
            isSliding = false;
            slideElapsed = 0f;
            isFastFalling = false;
            isJumping = true;
            jumpElapsed = 0f;
            heightOffset = 0f;
            OnJumped?.Invoke();
        }

        private void StartSlide()
        {
            isJumping = false;
            isFastFalling = false;
            heightOffset = 0f;
            isSliding = true;
            slideElapsed = 0f;
            OnSlid?.Invoke();
        }

        private void StepLaneSwitch(float dt)
        {
            if (!isSwitchingLane)
            {
                currentLaneFloat = targetLane;
                return;
            }

            laneSwitchElapsed += dt;
            float t = Mathf.Clamp01(laneSwitchElapsed / Mathf.Max(0.01f, laneSwitchDuration));
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);
            currentLaneFloat = Mathf.Lerp(startLaneFloat, targetLane, smoothT);

            if (t >= 1f)
            {
                currentLaneFloat = targetLane;
                isSwitchingLane = false;
            }
        }

        private void StepVerticalState(float dt)
        {
            if (isFastFalling)
            {
                fastFallElapsed += dt;
                float t = Mathf.Clamp01(fastFallElapsed / Mathf.Max(0.01f, fastFallDuration));
                heightOffset = Mathf.Lerp(fastFallStartHeight, 0f, t);

                if (t >= 1f)
                {
                    isFastFalling = false;
                    StartSlide();
                }

                return;
            }

            if (isJumping)
            {
                jumpElapsed += dt;
                float t = Mathf.Clamp01(jumpElapsed / Mathf.Max(0.01f, jumpDuration));
                heightOffset = 4f * jumpHeight * t * (1f - t);

                if (t >= 1f)
                {
                    isJumping = false;
                    heightOffset = 0f;
                }

                return;
            }

            if (isSliding)
            {
                slideElapsed += dt;
                heightOffset = 0f;
                if (slideElapsed >= slideDuration)
                {
                    isSliding = false;
                    slideElapsed = 0f;
                }

                return;
            }

            heightOffset = 0f;
        }

        private void BufferAction(BufferedAction action)
        {
            bufferedAction = action;
            bufferedActionExpireTime = Time.unscaledTime + inputBufferWindow;
        }

        private void ConsumeBufferedActionIfReady()
        {
            if (bufferedAction == BufferedAction.None)
            {
                return;
            }

            if (Time.unscaledTime > bufferedActionExpireTime)
            {
                bufferedAction = BufferedAction.None;
                return;
            }

            switch (bufferedAction)
            {
                case BufferedAction.MoveLeft:
                    if (!isSwitchingLane)
                    {
                        bufferedAction = BufferedAction.None;
                        TryStartLaneSwitch(-1);
                    }
                    break;
                case BufferedAction.MoveRight:
                    if (!isSwitchingLane)
                    {
                        bufferedAction = BufferedAction.None;
                        TryStartLaneSwitch(1);
                    }
                    break;
                case BufferedAction.Jump:
                    if (!isJumping && !isFastFalling)
                    {
                        bufferedAction = BufferedAction.None;
                        StartJump();
                    }
                    break;
                case BufferedAction.Slide:
                    if (!isSliding)
                    {
                        bufferedAction = BufferedAction.None;
                        RequestSlide();
                    }
                    break;
            }
        }

        private void UpdateVisualState(float dt, float currentRunSpeed)
        {
            if (bodyRenderer == null)
            {
                return;
            }

            float speedFactor = Mathf.Clamp(currentRunSpeed / 28f, 1f, 2f);
            runAnimTimer += dt * runAnimationFps * speedFactor;

            if (hurtPoseTimer > 0f && hurtSprite != null)
            {
                bodyRenderer.sprite = hurtSprite;
            }
            else if (IsJumping && jumpSprite != null)
            {
                bodyRenderer.sprite = jumpSprite;
            }
            else if (isSliding && slideSprites != null && slideSprites.Length > 0)
            {
                int slideIndex = Mathf.FloorToInt(slideElapsed * 10f) % slideSprites.Length;
                bodyRenderer.sprite = slideSprites[slideIndex];
            }
            else if (isSwitchingLane)
            {
                if (targetLane < startLaneFloat && leanLeftSprite != null)
                {
                    bodyRenderer.sprite = leanLeftSprite;
                }
                else if (targetLane > startLaneFloat && leanRightSprite != null)
                {
                    bodyRenderer.sprite = leanRightSprite;
                }
            }
            else if (runSprites != null && runSprites.Length > 0)
            {
                int frameIndex = Mathf.FloorToInt(runAnimTimer) % runSprites.Length;
                bodyRenderer.sprite = runSprites[frameIndex];
            }

            float targetTilt = 0f;
            if (isSwitchingLane)
            {
                targetTilt = targetLane < startLaneFloat ? leanAngleDeg : -leanAngleDeg;
            }
            else if (isSliding)
            {
                targetTilt = -5f;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, targetTilt);
        }

        private void ApplyVisualProjection()
        {
            float p = Pseudo3DProjection.GetPerspectiveScale(0f);
            transform.position = Pseudo3DProjection.ProjectToScreen(currentLaneFloat, heightOffset, 0f);

            transform.localScale = baseScale * p;

            if (bodyRenderer != null)
            {
                bodyRenderer.sortingOrder = Pseudo3DProjection.GetSortingOrder(0f, 10);
            }

            if (shadowRenderer != null)
            {
                shadowRenderer.transform.position = Pseudo3DProjection.ProjectToScreen(currentLaneFloat, 0f, 0f);
                shadowRenderer.transform.rotation = Quaternion.identity;
                float heightAttenuation = Mathf.Clamp(1f - (heightOffset / Mathf.Max(0.1f, jumpHeight)) * 0.45f, 0.45f, 1f);
                Vector3 shadowScale = shadowBaseScale * (p * heightAttenuation);
                if (isSliding)
                {
                    shadowScale.x *= 1.18f;
                }

                shadowRenderer.transform.localScale = shadowScale;
                shadowRenderer.sortingOrder = Pseudo3DProjection.GetSortingOrder(0f, -5);
            }
        }
    }
}
