using UnityEngine;

namespace RescueRangers.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioSource musicAudioSource;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip throwClip;
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioClip hitEnemyClip;
        [SerializeField] private AudioClip pickupItemClip;
        [SerializeField] private AudioClip playerHurtClip;

        [Header("Zipper SFX")]
        [SerializeField] private AudioClip zipperCollectClip;
        [SerializeField] private AudioClip zipperBgmClip;
        [SerializeField] private AudioClip zipperExpiringBgmClip;

        [Header("Music Clips")]
        [SerializeField] private AudioClip backgroundMusicClip;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            PlayMusic(backgroundMusicClip);
        }

        public void PlayJump() => PlaySFX(jumpClip);
        public void PlayThrow() => PlaySFX(throwClip);
        public void PlayCollect() => PlaySFX(collectClip);
        public void PlayPickupItem() => PlaySFX(pickupItemClip);
        public void PlayHitEnemy() => PlaySFX(hitEnemyClip);
        public void PlayPlayerHurt() => PlaySFX(playerHurtClip);
        public void PlayZipperCollect() => PlaySFX(zipperCollectClip);

        public void PlayZipperBGM() => PlayMusic(zipperBgmClip);
        public void PlayZipperExpiringBGM() => PlayMusic(zipperExpiringBgmClip);
        public void ResumeDefaultBGM() => PlayMusic(backgroundMusicClip);

        private void PlaySFX(AudioClip clip)
        {
            if (clip != null && sfxAudioSource != null)
            {
                sfxAudioSource.PlayOneShot(clip);
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip != null && musicAudioSource != null)
            {
                if (musicAudioSource.clip == clip && musicAudioSource.isPlaying) return;
                musicAudioSource.clip = clip;
                musicAudioSource.loop = true;
                musicAudioSource.Play();
            }
        }
    }
}
