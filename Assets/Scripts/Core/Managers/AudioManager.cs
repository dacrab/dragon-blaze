using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using Core.Constants;
using Core.Services;

namespace Core.Managers
{
    /// <summary>
    /// Persistent audio: music playback follows the active scene (menu track in the menu, level
    /// track otherwise) and one-shot SFX come from a pooled source. Volumes are initialized from
    /// PlayerPrefs using the keys in GameConfig and applied to mixer groups when GameMixer is present.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour, IAudioManager
    {
        const string MusicVolumeParameter = "MusicVolume";
        const string SoundVolumeParameter = "SFXVolume";

        static AudioManager? instance;

        AudioSource? musicSource;
        ObjectPool<AudioSource>? soundSources;
        AudioClip? currentMusic;
        AudioMixer? mixer;
        AudioMixerGroup? musicGroup;
        AudioMixerGroup? soundGroup;

        float musicVolume;
        float soundVolume;

        public float MusicVolume => musicVolume;
        public float SoundVolume => soundVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            _ = new GameObject(nameof(AudioManager)).AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Register<IAudioManager>(this);

            mixer = Resources.Load<AudioMixer>("GameMixer");
            musicGroup = FindGroup(mixer, "Master/Music");
            soundGroup = FindGroup(mixer, "Master/SFX");

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.outputAudioMixerGroup = musicGroup;

            var poolRoot = new GameObject("SoundSources");
            poolRoot.transform.SetParent(transform);
            soundSources = new ObjectPool<AudioSource>(
                createFunc: () =>
                {
                    var source = new GameObject("OneShotSource").AddComponent<AudioSource>();
                    source.transform.SetParent(poolRoot.transform);
                    source.playOnAwake = false;
                    source.outputAudioMixerGroup = soundGroup;
                    return source;
                },
                actionOnGet: source => source.gameObject.SetActive(true),
                actionOnRelease: source => source.gameObject.SetActive(false),
                actionOnDestroy: source => Destroy(source.gameObject));

            var config = GameConfig.Default;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(config.musicVolumeKey, config.defaultMusicVolume));
            soundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(config.soundVolumeKey, config.defaultSoundVolume));
            ApplyMixerVolumes();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static AudioMixerGroup? FindGroup(AudioMixer? audioMixer, string path)
        {
            if (audioMixer == null) return null;
            var groups = audioMixer.FindMatchingGroups(path);
            return groups.Length > 0 ? groups[0] : null;
        }

        void ApplyMixerVolumes()
        {
            if (mixer == null) return;
            mixer.SetFloat(MusicVolumeParameter, ToDecibels(musicVolume));
            mixer.SetFloat(SoundVolumeParameter, ToDecibels(soundVolume));
        }

        internal static float ToDecibels(float linear) =>
            linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;

        void Start() => PlaySceneMusic(SceneManager.GetActiveScene().name);

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
            ServiceLocator.Unregister<IAudioManager>();
        }

        void OnApplicationQuit()
        {
            // Volume changes are held in PlayerPrefs memory during play; flush once on exit instead of
            // writing the prefs file on every slider drag step.
            if (instance == this) PlayerPrefs.Save();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) PlaySceneMusic(scene.name);
        }

        void PlaySceneMusic(string sceneName)
        {
            // Scenes without an AudioListener (e.g. the empty scene PlayMode tests start in) cannot play audio.
            if (Object.FindAnyObjectByType<AudioListener>() == null) return;
            var config = GameConfig.Default;
            var clip = config.MusicForScene(sceneName)
                       ?? (config.IsMenuScene(sceneName) ? config.menuMusic : config.levelMusic);
            PlayMusic(clip);
        }

        void PlayMusic(AudioClip? clip)
        {
            if (musicSource == null || clip == currentMusic) return;
            currentMusic = clip;
            if (clip == null) { musicSource.Stop(); return; }
            musicSource.clip = clip;
            // The mixer group owns volume when present; the source only needs a fallback level.
            musicSource.volume = musicGroup != null ? 1f : musicVolume;
            musicSource.Play();
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null) musicSource.volume = musicGroup != null ? 1f : musicVolume;
            mixer?.SetFloat(MusicVolumeParameter, ToDecibels(musicVolume));
            SaveVolumes();
        }

        public void SetSoundVolume(float volume)
        {
            soundVolume = Mathf.Clamp01(volume);
            mixer?.SetFloat(SoundVolumeParameter, ToDecibels(soundVolume));
            SaveVolumes();
        }

        public void PlaySound(AudioClip? clip)
        {
            if (clip == null || soundSources == null) return;
            var source = soundSources.Get();

            // Play rather than PlayOneShot: one clip per pooled source, so a reused source can
            // never have a second clip layered on top of one that is still ringing.
            source.outputAudioMixerGroup = soundGroup;
            source.clip = clip;
            source.volume = soundGroup != null ? 1f : soundVolume;
            source.Play();
            _ = ReleaseWhenDoneAsync(source);
        }

        /// <summary>Returns the source to the pool once playback really finishes, on unscaled time so it returns while paused.</summary>
        async Awaitable ReleaseWhenDoneAsync(AudioSource source)
        {
            // isPlaying goes false when the clip ends; NextFrameAsync polls every frame, so this
            // also terminates if the source is deactivated underneath us.
            while (source != null && source.isPlaying)
                await Awaitable.NextFrameAsync();
            if (soundSources != null && source != null)
            {
                source.clip = null;
                soundSources.Release(source);
            }
        }

        void SaveVolumes()
        {
            var config = GameConfig.Default;
            PlayerPrefs.SetFloat(config.musicVolumeKey, musicVolume);
            PlayerPrefs.SetFloat(config.soundVolumeKey, soundVolume);
        }
    }
}
