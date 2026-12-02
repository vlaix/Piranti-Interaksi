using UnityEngine;

namespace TirtaBorneo.Managers
{
    /// <summary>
    /// Plays non-fatiguing gameplay SFX via a round-robin AudioSource pool and loops wildfire ambience.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SfxPoolSize = 4;

        [Header("Volumes")]
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.85f;
        [Range(0f, 1f)]
        [SerializeField] private float ambienceVolume = 0.18f;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip waterShootClip;
        [SerializeField] private AudioClip fireHitClip;
        [SerializeField] private AudioClip fireExtinguishClip;
        [SerializeField] private AudioClip laneSwitchClip;
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip slideClip;
        [SerializeField] private AudioClip pickupHealClip;
        [SerializeField] private AudioClip overdriveClip;
        [SerializeField] private AudioClip playerHitClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip uiClickClip;

        [Header("Ambience Loop")]
        [SerializeField] private AudioClip wildfireAmbienceClip;

        [Header("Rapid-Fire Cooldowns")]
        [SerializeField] private float waterShootCooldown = 0.17f;
        [SerializeField] private float fireHitCooldown = 0.09f;

        private AudioSource[] sfxSources;
        private AudioSource ambienceSource;
        private int nextSourceIndex;
        private float lastWaterShootTime = -10f;
        private float lastFireHitTime = -10f;

        private void Awake()
        {
            EnsureSources();
        }

        /// <summary>Assigns all generated/imported AudioClips cleanly from Editor setup.</summary>
        public void ConfigureClips(
            AudioClip waterShoot,
            AudioClip fireHit,
            AudioClip fireExtinguish,
            AudioClip laneSwitch,
            AudioClip jump,
            AudioClip slide,
            AudioClip pickupHeal,
            AudioClip overdrive,
            AudioClip playerHit,
            AudioClip gameOver,
            AudioClip uiClick,
            AudioClip wildfireAmbience)
        {
            waterShootClip = waterShoot;
            fireHitClip = fireHit;
            fireExtinguishClip = fireExtinguish;
            laneSwitchClip = laneSwitch;
            jumpClip = jump;
            slideClip = slide;
            pickupHealClip = pickupHeal;
            overdriveClip = overdrive;
            playerHitClip = playerHit;
            gameOverClip = gameOver;
            uiClickClip = uiClick;
            wildfireAmbienceClip = wildfireAmbience;
        }

        /// <summary>Plays a soft, rate-limited water jet burst.</summary>
        public void PlayWaterShoot(bool overdrive)
        {
            float now = Time.unscaledTime;
            if (now - lastWaterShootTime < waterShootCooldown)
            {
                return;
            }

            lastWaterShootTime = now;
            float pitch = overdrive ? Random.Range(1.10f, 1.22f) : Random.Range(0.95f, 1.07f);
            float scale = overdrive ? 0.30f : 0.22f;
            PlayOneShot(waterShootClip, scale, pitch);
        }

        /// <summary>Plays a rate-limited steam sizzle when water hits fire.</summary>
        public void PlayFireHit()
        {
            float now = Time.unscaledTime;
            if (now - lastFireHitTime < fireHitCooldown)
            {
                return;
            }

            lastFireHitTime = now;
            PlayOneShot(fireHitClip, 0.32f, Random.Range(0.93f, 1.12f));
        }

        /// <summary>Plays extinguish steam-whoosh + chime scaled up with current combo.</summary>
        public void PlayFireExtinguish(int combo)
        {
            float pitch = 1.0f + Mathf.Clamp(combo - 1, 0, 4) * 0.08f;
            PlayOneShot(fireExtinguishClip, 0.85f, pitch);
        }

        /// <summary>Plays a crisp swoosh on lane switch.</summary>
        public void PlayLaneSwitch()
        {
            PlayOneShot(laneSwitchClip, 0.45f, Random.Range(0.95f, 1.08f));
        }

        /// <summary>Plays upward jump whoosh.</summary>
        public void PlayJump()
        {
            PlayOneShot(jumpClip, 0.60f, Random.Range(0.96f, 1.05f));
        }

        /// <summary>Plays gravel skid swoosh on tactical slide.</summary>
        public void PlaySlide()
        {
            PlayOneShot(slideClip, 0.65f, Random.Range(0.94f, 1.05f));
        }

        /// <summary>Plays refreshing water chime on HP heal.</summary>
        public void PlayPickupHeal()
        {
            PlayOneShot(pickupHealClip, 0.78f, 1.0f);
        }

        /// <summary>Plays energized hydro overdrive chord.</summary>
        public void PlayOverdrive()
        {
            PlayOneShot(overdriveClip, 0.85f, 1.0f);
        }

        /// <summary>Plays heavy impact thud on obstacle collision.</summary>
        public void PlayPlayerHit()
        {
            PlayOneShot(playerHitClip, 0.90f, Random.Range(0.95f, 1.02f));
        }

        /// <summary>Plays descending mission-end tone on Game Over.</summary>
        public void PlayGameOver()
        {
            PlayOneShot(gameOverClip, 0.85f, 1.0f);
        }

        /// <summary>Plays clean tactile UI button click.</summary>
        public void PlayUiClick()
        {
            PlayOneShot(uiClickClip, 0.55f, 1.0f);
        }

        /// <summary>Starts or stops the looping wildfire crackle ambience.</summary>
        public void SetAmbienceActive(bool active)
        {
            EnsureSources();
            if (ambienceSource == null)
            {
                return;
            }

            if (active)
            {
                if (wildfireAmbienceClip == null)
                {
                    return;
                }

                ambienceSource.clip = wildfireAmbienceClip;
                ambienceSource.volume = ambienceVolume;
                if (!ambienceSource.isPlaying)
                {
                    ambienceSource.Play();
                }
                else
                {
                    ambienceSource.UnPause();
                }
            }
            else
            {
                ambienceSource.Stop();
            }
        }

        /// <summary>Pauses or resumes wildfire ambience during Pause menu.</summary>
        public void SetAmbiencePaused(bool paused)
        {
            if (ambienceSource == null)
            {
                return;
            }

            if (paused)
            {
                ambienceSource.Pause();
            }
            else if (ambienceSource.clip != null)
            {
                ambienceSource.UnPause();
            }
        }

        private void PlayOneShot(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null)
            {
                return;
            }

            EnsureSources();
            AudioSource source = sfxSources[nextSourceIndex];
            nextSourceIndex = (nextSourceIndex + 1) % sfxSources.Length;

            source.pitch = pitch;
            source.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
        }

        private void EnsureSources()
        {
            if (sfxSources == null || sfxSources.Length != SfxPoolSize)
            {
                sfxSources = new AudioSource[SfxPoolSize];
                for (int i = 0; i < SfxPoolSize; i++)
                {
                    AudioSource src = gameObject.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.loop = false;
                    src.spatialBlend = 0f;
                    sfxSources[i] = src;
                }
            }

            if (ambienceSource == null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
                ambienceSource.playOnAwake = false;
                ambienceSource.loop = true;
                ambienceSource.spatialBlend = 0f;
                ambienceSource.volume = ambienceVolume;
            }
        }
    }
}
