using System;
using UnityEngine;

namespace TirtaBorneo.Player
{
    /// <summary>
    /// Tracks player HP (3 max), invulnerability frames (1.5s), and damage blink visual feedback.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invulnerabilityDuration = 1.5f;
        [SerializeField] private SpriteRenderer targetRenderer;

        private int currentHealth;
        private float invulnerabilityRemaining;
        private float blinkTimer;

        /// <summary>Raised whenever current or max HP changes.</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Raised when the player takes non-lethal or lethal obstacle damage.</summary>
        public event Action OnDamaged;

        /// <summary>Raised when HP reaches 0.</summary>
        public event Action OnDied;

        /// <summary>Current HP.</summary>
        public int CurrentHealth => currentHealth;

        /// <summary>Maximum HP.</summary>
        public int MaxHealth => maxHealth;

        /// <summary>True while post-hit invulnerability frames are active.</summary>
        public bool IsInvulnerable => invulnerabilityRemaining > 0f;

        /// <summary>True while alive.</summary>
        public bool IsAlive => currentHealth > 0;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        /// <summary>Assigns the SpriteRenderer blinked during invulnerability frames.</summary>
        public void SetTargetRenderer(SpriteRenderer renderer)
        {
            targetRenderer = renderer;
        }

        /// <summary>Advances invulnerability countdown and sprite blink.</summary>
        public void StepHealth(float dt)
        {
            if (invulnerabilityRemaining <= 0f)
            {
                return;
            }

            invulnerabilityRemaining = Mathf.Max(0f, invulnerabilityRemaining - dt);
            blinkTimer += dt * 18f;

            if (targetRenderer != null)
            {
                Color c = targetRenderer.color;
                c.a = invulnerabilityRemaining > 0f
                    ? (Mathf.Sin(blinkTimer) >= 0f ? 1f : 0.28f)
                    : 1f;
                targetRenderer.color = c;
            }
        }

        /// <summary>
        /// Applies damage unless invulnerable or already dead. Returns true if damage was applied.
        /// </summary>
        public bool TakeDamage(int amount = 1)
        {
            if (!IsAlive || IsInvulnerable || amount <= 0)
            {
                return false;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invulnerabilityRemaining = invulnerabilityDuration;
            blinkTimer = 0f;

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnDamaged?.Invoke();

            if (currentHealth <= 0)
            {
                SetRendererAlpha(1f);
                OnDied?.Invoke();
            }

            return true;
        }

        /// <summary>
        /// Restores HP up to maxHealth. Returns false if already at full HP (for Hydro Overdrive).
        /// </summary>
        public bool TryHeal(int amount = 1)
        {
            if (!IsAlive || amount <= 0 || currentHealth >= maxHealth)
            {
                return false;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            return true;
        }

        /// <summary>Restores full HP and clears invulnerability frames.</summary>
        public void ResetHealth()
        {
            currentHealth = maxHealth;
            invulnerabilityRemaining = 0f;
            blinkTimer = 0f;
            SetRendererAlpha(1f);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void SetRendererAlpha(float alpha)
        {
            if (targetRenderer == null)
            {
                return;
            }

            Color c = targetRenderer.color;
            c.a = alpha;
            targetRenderer.color = c;
        }
    }
}
