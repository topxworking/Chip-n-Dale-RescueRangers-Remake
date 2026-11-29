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
        [SerializeField] private AudioClip playerFallClip;

        [Header("Zipper SFX")]
        [SerializeField] private AudioClip zipperCollectClip;
        [SerializeField] private AudioClip zipperBgmClip;
        [SerializeField] private AudioClip zipperExpiringBgmClip;

        [Header("Music Clips")]
        [SerializeField] private AudioClip backgroundMusicClip;
        private bool _defaultBgmLoop = true;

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
            if (backgroundMusicClip != null && musicAudioSource != null && !musicAudioSource.isPlaying)
            {
                PlayMusic(backgroundMusicClip, -1f, _defaultBgmLoop);
            }
        }

        public void PlayJump() => PlaySFX(jumpClip);
        public void PlayThrow() => PlaySFX(throwClip);
        public void PlayCollect() => PlaySFX(collectClip);
        public void PlayPickupItem() => PlaySFX(pickupItemClip);
        public void PlayHitEnemy() => PlaySFX(hitEnemyClip);
        public void PlayPlayerHurt() => PlaySFX(playerHurtClip);
        public void PlayPlayerFall() => PlaySFX(playerFallClip);
        public void PlayZipperCollect() => PlaySFX(zipperCollectClip);

        public void PlayZipperBGM() => PlayMusic(zipperBgmClip, -1f, true);
        public void PlayZipperExpiringBGM() => PlayMusic(zipperExpiringBgmClip, -1f, true);
        public void ResumeDefaultBGM() => PlayMusic(backgroundMusicClip, -1f, _defaultBgmLoop);

        private void PlaySFX(AudioClip clip)
        {
            if (clip != null && sfxAudioSource != null)
            {
                sfxAudioSource.PlayOneShot(clip);
            }
        }

        public void SetSceneBGM(AudioClip clip, float volume = -1f, bool loop = true)
        {
            backgroundMusicClip = clip;
            _defaultBgmLoop = loop;

            if (clip == null)
            {
                StopMusic();
                return;
            }

            PlayMusic(clip, volume, loop);
        }

        public void PlayMusic(AudioClip clip, float volume = -1f, bool loop = true)
        {
            if (clip != null && musicAudioSource != null)
            {
                if (volume >= 0f) musicAudioSource.volume = volume;

                if (musicAudioSource.clip == clip && musicAudioSource.isPlaying)
                {
                    musicAudioSource.loop = loop;
                    return;
                }

                musicAudioSource.clip = clip;
                musicAudioSource.loop = loop;
                musicAudioSource.Play();
            }
        }

        public void StopMusic()
        {
            if (musicAudioSource != null && musicAudioSource.isPlaying)
            {
                musicAudioSource.Stop();
            }
        }
    }
}
