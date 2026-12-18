using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengelola pemutaran BGM dan efek suara hit sound dalam gameplay.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Default Clips")]
        [SerializeField] private AudioClip defaultBgmClip;
        [SerializeField] private AudioClip defaultHitSound;

        public AudioSource BgmSource => bgmSource;
        public float BgmTimeMs => bgmSource != null ? bgmSource.time * 1000f : 0f;
        public bool IsBgmPlaying => bgmSource != null && bgmSource.isPlaying;

        /// <summary>
        /// Menyiapkan AudioSource BGM dan SFX jika belum di-assign di Inspector.
        /// </summary>
        private void Awake()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
        }

        /// <summary>
        /// Memutar BGM menggunakan clip bawaan pada AudioSource atau defaultBgmClip.
        /// </summary>
        public void PlayBgm(bool loop = false)
        {
            AudioClip clipToPlay = bgmSource.clip != null ? bgmSource.clip : defaultBgmClip;
            PlayBgm(clipToPlay, loop);
        }

        /// <summary>
        /// Memutar clip BGM tertentu dari awal.
        /// </summary>
        public void PlayBgm(AudioClip clip, bool loop = false)
        {
            if (bgmSource == null || clip == null)
            {
                Debug.LogWarning("[AudioManager] BGM AudioSource atau AudioClip belum tersedia.");
                return;
            }

            bgmSource.clip = clip;
            bgmSource.loop = loop;
            bgmSource.time = 0f;
            bgmSource.Play();
        }

        /// <summary>
        /// Menjeda pemutaran BGM yang sedang berjalan.
        /// </summary>
        public void PauseBgm()
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Pause();
            }
        }

        /// <summary>
        /// Melanjutkan pemutaran BGM yang sebelumnya dijeda.
        /// </summary>
        public void ResumeBgm()
        {
            if (bgmSource != null && bgmSource.clip != null && !bgmSource.isPlaying)
            {
                bgmSource.UnPause();
            }
        }

        /// <summary>
        /// Menghentikan pemutaran BGM sepenuhnya.
        /// </summary>
        public void StopBgm()
        {
            if (bgmSource != null)
            {
                bgmSource.Stop();
            }
        }

        /// <summary>
        /// Memutar SFX hit sound default dengan volume opsional.
        /// </summary>
        public void PlayHitSound(float volumeScale = 1f)
        {
            PlayHitSound(defaultHitSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX hit sound menggunakan clip tertentu tanpa memotong suara lain.
        /// </summary>
        public void PlayHitSound(AudioClip clip, float volumeScale = 1f)
        {
            if (sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Mengatur volume AudioSource BGM (0 sampai 1).
        /// </summary>
        public void SetBgmVolume(float volume)
        {
            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Clamp01(volume);
            }
        }

        /// <summary>
        /// Mengatur volume AudioSource SFX (0 sampai 1).
        /// </summary>
        public void SetSfxVolume(float volume)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(volume);
            }
        }
    }
}
