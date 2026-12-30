using UnityEngine;
using UnityEngine.Audio;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class AudioController : MonoBehaviour
    {
        public static AudioController Instance { get; private set; }

        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup voiceGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioClip matchBackground;
        [SerializeField] private AudioClip menuBackground;
        [SerializeField] private AudioClip[] customerIntroClips;
        [SerializeField] private AudioClip[] goodFeedbackClips;
        [SerializeField] private AudioClip[] badFeedbackClips;
        [SerializeField] private AudioClip[] disgustingFeedbackClips;
        [SerializeField] private AudioClip shootClip;
        [SerializeField] private AudioClip mixClip;
        [SerializeField] private AudioClip powerChargeClip;
        [SerializeField] private AudioClip chargingClip;
        [SerializeField] private AudioClip chargeEndedClip;
        [SerializeField] private AudioClip startCountdownClip;
        [SerializeField] private AudioClip toppingHitClip;
        [SerializeField] private AudioClip swatchHitClip;
        [SerializeField] private AudioClip fullIceCreamHitClip;
        [SerializeField] private AudioClip hitEffectClip;
        [SerializeField] private AudioClip hitByIceCreamClip;
        [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.7f;
        [SerializeField] [Range(0f, 1f)] private float voiceVolume = 1f;
        [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField] private float warmupMusicSpeedBonus = 0.15f;

        private AudioSource musicSource;
        private AudioSource voiceSource;
        private AudioSource sfxSource;
        private AudioSource playerOneChargeSource;
        private AudioSource playerTwoChargeSource;
        private AudioSource playerOneChargeEndedSource;
        private AudioSource playerTwoChargeEndedSource;

        public AudioMixer Mixer => mixer;
        public AudioClip MatchBackground => matchBackground;
        public AudioClip[] CustomerIntroClips => customerIntroClips;
        public AudioClip[] GoodFeedbackClips => goodFeedbackClips;
        public AudioClip[] BadFeedbackClips => badFeedbackClips;

        public void Configure(
            AudioMixer audioMixer,
            AudioMixerGroup music,
            AudioMixerGroup voice,
            AudioMixerGroup sfx,
            AudioClip background,
            AudioClip[] intros,
            AudioClip[] goodFeedback,
            AudioClip[] badFeedback)
        {
            mixer = audioMixer;
            musicGroup = music;
            voiceGroup = voice;
            sfxGroup = sfx;
            matchBackground = background;
            customerIntroClips = intros;
            goodFeedbackClips = goodFeedback;
            badFeedbackClips = badFeedback;
            ApplySources();
        }

        private void Awake()
        {
            Instance = this;
            EnsureSources();
            ApplySources();
        }

        private void Start()
        {
            PlayMenuBackground();
        }

        private void Update()
        {
            ApplyMusicSpeed();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayMatchBackground()
        {
            PlayMusic(matchBackground);
        }

        public void PlayMenuBackground()
        {
            PlayMusic(menuBackground);
        }

        public void StopMenuBackground()
        {
            if (musicSource == null ||
                menuBackground == null ||
                musicSource.clip != menuBackground)
            {
                return;
            }

            musicSource.Stop();
        }

        private void PlayMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null)
            {
                return;
            }

            if (musicSource.clip != clip)
            {
                musicSource.Stop();
                musicSource.clip = clip;
            }

            musicSource.loop = true;
            musicSource.volume = musicVolume;
            ApplyMusicSpeed();
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        private void ApplyMusicSpeed()
        {
            if (musicSource == null)
            {
                return;
            }

            bool speedUpMatchMusic =
                matchBackground != null &&
                musicSource.clip == matchBackground &&
                GameController.Instance != null &&
                GameController.Instance.IsWarmupActive;
            musicSource.pitch = speedUpMatchMusic
                ? 1f + Mathf.Max(0f, warmupMusicSpeedBonus)
                : 1f;
        }

        public void PlayCustomerIntro()
        {
            PlayRandom(voiceSource, customerIntroClips, voiceVolume);
        }

        public void PlayGoodFeedback()
        {
            PlayRandom(voiceSource, goodFeedbackClips, voiceVolume);
        }

        public void PlayBadFeedback()
        {
            if (disgustingFeedbackClips != null &&
                disgustingFeedbackClips.Length > 0 &&
                (badFeedbackClips == null ||
                 badFeedbackClips.Length == 0 ||
                 Random.value >= 0.5f))
            {
                PlayRandom(
                    voiceSource,
                    disgustingFeedbackClips,
                    voiceVolume);
                return;
            }

            PlayRandom(voiceSource, badFeedbackClips, voiceVolume);
        }

        public void PlayShoot()
        {
            PlayClip(sfxSource, shootClip, sfxVolume);
        }

        public void PlayMix()
        {
            PlayClip(sfxSource, mixClip, sfxVolume);
        }

        public void PlayStartCountdown()
        {
            EnsureSources();
            PlayClip(sfxSource, startCountdownClip, sfxVolume);
        }

        public void StartPowerCharge(int playerId)
        {
            StopChargeEnded(playerId);
            AudioSource source = GetChargeSource(playerId);
            AudioClip clip = chargingClip != null ? chargingClip : powerChargeClip;
            if (source == null || clip == null)
            {
                return;
            }

            if (source.isPlaying && source.clip == clip)
            {
                return;
            }

            source.clip = clip;
            source.loop = true;
            source.volume = sfxVolume;
            source.Play();
        }

        public void StopPowerCharge(int playerId)
        {
            AudioSource source = GetChargeSource(playerId);
            if (source == null || !source.isPlaying)
            {
                return;
            }

            source.Stop();
        }

        public void PlayChargeEnded(int playerId)
        {
            AudioSource chargeSource = GetChargeSource(playerId);
            if (chargeSource != null && chargeSource.isPlaying)
            {
                return;
            }

            AudioSource source = GetChargeEndedSource(playerId);
            if (source == null || chargeEndedClip == null)
            {
                return;
            }

            source.Stop();
            source.clip = chargeEndedClip;
            source.loop = false;
            source.volume = sfxVolume;
            source.Play();
        }

        public void StopChargeEnded(int playerId)
        {
            AudioSource source = GetChargeEndedSource(playerId);
            if (source == null || !source.isPlaying)
            {
                return;
            }

            source.Stop();
        }

        public void PlayToppingHit()
        {
            PlayClip(sfxSource, toppingHitClip, sfxVolume);
        }

        public void PlaySwatchHit()
        {
            PlayClip(sfxSource, swatchHitClip, sfxVolume);
        }

        public void PlayFullIceCreamHit()
        {
            PlayClip(sfxSource, fullIceCreamHitClip, sfxVolume);
        }

        public void PlayHitEffect()
        {
            PlayClip(sfxSource, hitEffectClip, sfxVolume);
        }

        public void PlayHitByIceCream()
        {
            AudioClip clip = hitByIceCreamClip != null
                ? hitByIceCreamClip
                : fullIceCreamHitClip;
            PlayClip(sfxSource, clip, sfxVolume);
        }

        private void EnsureSources()
        {
            musicSource = EnsureSource("Music Source");
            voiceSource = EnsureSource("Voice Source");
            sfxSource = EnsureSource("SFX Source");
            playerOneChargeSource = EnsureSource("Player 1 Charge Source");
            playerTwoChargeSource = EnsureSource("Player 2 Charge Source");
            playerOneChargeEndedSource = EnsureSource("Player 1 Charge Ended Source");
            playerTwoChargeEndedSource = EnsureSource("Player 2 Charge Ended Source");
        }

        private AudioSource GetChargeSource(int playerId)
        {
            EnsureSources();
            return playerId == 2
                ? playerTwoChargeSource
                : playerOneChargeSource;
        }

        private AudioSource GetChargeEndedSource(int playerId)
        {
            EnsureSources();
            return playerId == 2
                ? playerTwoChargeEndedSource
                : playerOneChargeEndedSource;
        }

        private AudioSource EnsureSource(string sourceName)
        {
            Transform existing = transform.Find(sourceName);
            GameObject sourceObject =
                existing != null
                    ? existing.gameObject
                    : new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);
            AudioSource source = sourceObject.GetComponent<AudioSource>();
            if (source == null)
            {
                source = sourceObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void ApplySources()
        {
            EnsureSources();
            if (musicSource != null)
            {
                musicSource.outputAudioMixerGroup = musicGroup;
                musicSource.loop = true;
                musicSource.volume = musicVolume;
            }

            if (voiceSource != null)
            {
                voiceSource.outputAudioMixerGroup = voiceGroup;
                voiceSource.volume = voiceVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.outputAudioMixerGroup = sfxGroup;
                sfxSource.volume = sfxVolume;
            }

            ApplyChargeSource(playerOneChargeSource, true);
            ApplyChargeSource(playerTwoChargeSource, true);
            ApplyChargeSource(playerOneChargeEndedSource, false);
            ApplyChargeSource(playerTwoChargeEndedSource, false);
        }

        private void ApplyChargeSource(AudioSource source, bool loop)
        {
            if (source == null)
            {
                return;
            }

            source.outputAudioMixerGroup = sfxGroup;
            source.loop = loop;
            source.volume = sfxVolume;
        }

        private static void PlayRandom(
            AudioSource source,
            AudioClip[] clips,
            float volume)
        {
            if (source == null || clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            PlayClip(source, clip, volume);
        }

        private static void PlayClip(
            AudioSource source,
            AudioClip clip,
            float volume)
        {
            if (source == null || clip == null)
            {
                return;
            }

            source.PlayOneShot(clip, volume);
        }
    }
}
