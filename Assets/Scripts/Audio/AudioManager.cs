using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmingSystem
{
    public enum BGMTrack
    {
        None,
        MainMenu,
        GameplayCalm,
        CutsceneCalm,
        CutsceneSerious,
        CutsceneTriumph
    }

    public enum SFXType
    {
        UIHover,
        UIClick,
        UIOpen,
        UIClose,
        UIError,
        UITypewriter,
        CutsceneFlash,
        CutsceneDramatic,
        HoeTill,
        WaterSplash,
        PlantSeed,
        HarvestPop,
        ShovelDig,
        HotbarSelect,
        CoinTrade,
        DialogueTalk,
        SleepNight,
        TimeRewind,
        QuotaMet,
        QuotaFail,
        Footstep,
        DoorPortal
    }

    /// <summary>
    /// Central audio manager for the entire game.
    /// Handles seamless BGM crossfading (Menu, Calm Gameplay, Varied Cutscenes),
    /// pooled SFX playback with optional pitch variation, and persistent audio settings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string PrefMasterVol = "LastHR_MasterVolume";
        private const string PrefBgmVol = "LastHR_BgmVolume";
        private const string PrefSfxVol = "LastHR_SfxVolume";
        private const string PrefBgmMuted = "LastHR_BgmMuted";
        private const string PrefSfxMuted = "LastHR_SfxMuted";
        private const int SfxPoolSize = 6;

        public static AudioManager Instance { get; private set; }

        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private AudioSource activeBgmSource;
        private AudioSource[] sfxPool;
        private int sfxPoolIndex;

        private readonly Dictionary<BGMTrack, AudioClip> bgmClips = new Dictionary<BGMTrack, AudioClip>();
        private readonly Dictionary<SFXType, AudioClip> sfxClips = new Dictionary<SFXType, AudioClip>();

        private BGMTrack currentTrack = BGMTrack.None;
        private Coroutine crossfadeRoutine;
        private float bgmSourceABlend = 1f;
        private float bgmSourceBBlend = 0f;

        private float masterVolume = 1f;
        private float bgmVolume = 0.7f;
        private float sfxVolume = 0.85f;
        private bool bgmMuted = false;
        private bool sfxMuted = false;

        public float MasterVolume => masterVolume;
        public float BgmVolume => bgmVolume;
        public float SfxVolume => sfxVolume;
        public bool IsBgmMuted => bgmMuted;
        public bool IsSfxMuted => sfxMuted;
        public BGMTrack CurrentTrack => currentTrack;

        public event System.Action OnAudioSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static AudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindObjectOfType<AudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("AudioManager");
            Instance = go.AddComponent<AudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupSources();
            LoadAudioClips();
            LoadSettings();
            ApplyVolumes();

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void SetupSources()
        {
            bgmSourceA = gameObject.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
            bgmSourceA.ignoreListenerPause = true;

            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.loop = true;
            bgmSourceB.playOnAwake = false;
            bgmSourceB.ignoreListenerPause = true;

            activeBgmSource = bgmSourceA;
            bgmSourceABlend = 1f;
            bgmSourceBBlend = 0f;

            sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                src.ignoreListenerPause = true;
                sfxPool[i] = src;
            }
        }

        private void LoadAudioClips()
        {
            LoadBgm(BGMTrack.MainMenu, "Audio/BGM/bgm_menu");
            LoadBgm(BGMTrack.GameplayCalm, "Audio/BGM/bgm_gameplay_calm");
            LoadBgm(BGMTrack.CutsceneCalm, "Audio/BGM/bgm_cutscene_calm");
            LoadBgm(BGMTrack.CutsceneSerious, "Audio/BGM/bgm_cutscene_serious");
            LoadBgm(BGMTrack.CutsceneTriumph, "Audio/BGM/bgm_cutscene_triumph");

            LoadSfx(SFXType.UIHover, "Audio/SFX/sfx_ui_hover");
            LoadSfx(SFXType.UIClick, "Audio/SFX/sfx_ui_click");
            LoadSfx(SFXType.UIOpen, "Audio/SFX/sfx_ui_open");
            LoadSfx(SFXType.UIClose, "Audio/SFX/sfx_ui_close");
            LoadSfx(SFXType.UIError, "Audio/SFX/sfx_ui_error");
            LoadSfx(SFXType.UITypewriter, "Audio/SFX/sfx_ui_typewriter");
            LoadSfx(SFXType.CutsceneFlash, "Audio/SFX/sfx_cutscene_flash");
            LoadSfx(SFXType.CutsceneDramatic, "Audio/SFX/sfx_cutscene_dramatic");
            LoadSfx(SFXType.HoeTill, "Audio/SFX/sfx_hoe_till");
            LoadSfx(SFXType.WaterSplash, "Audio/SFX/sfx_water_splash");
            LoadSfx(SFXType.PlantSeed, "Audio/SFX/sfx_plant_seed");
            LoadSfx(SFXType.HarvestPop, "Audio/SFX/sfx_harvest_pop");
            LoadSfx(SFXType.ShovelDig, "Audio/SFX/sfx_shovel_dig");
            LoadSfx(SFXType.HotbarSelect, "Audio/SFX/sfx_hotbar_select");
            LoadSfx(SFXType.CoinTrade, "Audio/SFX/sfx_coin_trade");
            LoadSfx(SFXType.DialogueTalk, "Audio/SFX/sfx_dialogue_talk");
            LoadSfx(SFXType.SleepNight, "Audio/SFX/sfx_sleep_night");
            LoadSfx(SFXType.TimeRewind, "Audio/SFX/sfx_time_rewind");
            LoadSfx(SFXType.QuotaMet, "Audio/SFX/sfx_quota_met");
            LoadSfx(SFXType.QuotaFail, "Audio/SFX/sfx_quota_fail");
            LoadSfx(SFXType.Footstep, "Audio/SFX/sfx_footstep");
            LoadSfx(SFXType.DoorPortal, "Audio/SFX/sfx_door_portal");
        }

        private void LoadBgm(BGMTrack track, string resourcePath)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null) bgmClips[track] = clip;
        }

        private void LoadSfx(SFXType sfx, string resourcePath)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null) sfxClips[sfx] = clip;
        }

        private void LoadSettings()
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 1f));
            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, 0.7f));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.85f));
            bgmMuted = PlayerPrefs.GetInt(PrefBgmMuted, 0) == 1;
            sfxMuted = PlayerPrefs.GetInt(PrefSfxMuted, 0) == 1;
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = masterVolume;
            float effectiveBgm = bgmMuted ? 0f : bgmVolume;

            if (bgmSourceA != null) bgmSourceA.volume = effectiveBgm * bgmSourceABlend;
            if (bgmSourceB != null) bgmSourceB.volume = effectiveBgm * bgmSourceBBlend;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
            {
                PlayBGM(BGMTrack.MainMenu, 0.8f);
            }
            else
            {
                PlayBGM(BGMTrack.GameplayCalm, 1.2f);
            }
        }

        public void PlayBGM(BGMTrack track, float fadeDuration = 1.0f)
        {
            if (track == currentTrack && activeBgmSource != null && activeBgmSource.isPlaying)
                return;

            currentTrack = track;

            if (track == BGMTrack.None || !bgmClips.TryGetValue(track, out AudioClip nextClip) || nextClip == null)
            {
                if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);
                crossfadeRoutine = StartCoroutine(CrossfadeRoutine(null, fadeDuration));
                return;
            }

            if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);
            crossfadeRoutine = StartCoroutine(CrossfadeRoutine(nextClip, fadeDuration));
        }

        private IEnumerator CrossfadeRoutine(AudioClip nextClip, float fadeDuration)
        {
            AudioSource incoming = (activeBgmSource == bgmSourceA) ? bgmSourceB : bgmSourceA;
            AudioSource outgoing = activeBgmSource;

            if (nextClip != null)
            {
                incoming.clip = nextClip;
                incoming.time = 0f;
                incoming.Play();
            }

            float dur = Mathf.Max(0.05f, fadeDuration);
            float t = 0f;
            float startOutBlend = (outgoing == bgmSourceA) ? bgmSourceABlend : bgmSourceBBlend;
            float startInBlend = (incoming == bgmSourceA) ? bgmSourceABlend : bgmSourceBBlend;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                float outVal = Mathf.Lerp(startOutBlend, 0f, p);
                float inVal = nextClip != null ? Mathf.Lerp(startInBlend, 1f, p) : 0f;

                if (outgoing == bgmSourceA) { bgmSourceABlend = outVal; bgmSourceBBlend = inVal; }
                else { bgmSourceBBlend = outVal; bgmSourceABlend = inVal; }

                ApplyVolumes();
                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.clip = null;
            }

            if (incoming == bgmSourceA) { bgmSourceABlend = nextClip != null ? 1f : 0f; bgmSourceBBlend = 0f; }
            else { bgmSourceBBlend = nextClip != null ? 1f : 0f; bgmSourceABlend = 0f; }

            if (nextClip != null)
                activeBgmSource = incoming;

            ApplyVolumes();
            crossfadeRoutine = null;
        }

        public void PlaySFX(SFXType sfx, float volumeScale = 1f, float pitchVariation = 0f)
        {
            if (sfxMuted || sfxVolume <= 0.001f || masterVolume <= 0.001f) return;
            if (!sfxClips.TryGetValue(sfx, out AudioClip clip) || clip == null) return;
            if (sfxPool == null || sfxPool.Length == 0) return;

            AudioSource src = sfxPool[sfxPoolIndex];
            sfxPoolIndex = (sfxPoolIndex + 1) % sfxPool.Length;

            src.pitch = pitchVariation > 0f ? 1f + Random.Range(-pitchVariation, pitchVariation) : 1f;
            src.volume = sfxVolume * Mathf.Clamp01(volumeScale);
            src.PlayOneShot(clip);
        }

        public static void Play(SFXType sfx, float volumeScale = 1f, float pitchVariation = 0f)
        {
            EnsureInstance().PlaySFX(sfx, volumeScale, pitchVariation);
        }

        public void SetMasterVolume(float val)
        {
            masterVolume = Mathf.Clamp01(val);
            PlayerPrefs.SetFloat(PrefMasterVol, masterVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetBgmVolume(float val)
        {
            bgmVolume = Mathf.Clamp01(val);
            if (bgmVolume > 0.01f && bgmMuted)
            {
                bgmMuted = false;
                PlayerPrefs.SetInt(PrefBgmMuted, 0);
            }
            PlayerPrefs.SetFloat(PrefBgmVol, bgmVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetSfxVolume(float val)
        {
            sfxVolume = Mathf.Clamp01(val);
            if (sfxVolume > 0.01f && sfxMuted)
            {
                sfxMuted = false;
                PlayerPrefs.SetInt(PrefSfxMuted, 0);
            }
            PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetBgmMuted(bool muted)
        {
            bgmMuted = muted;
            PlayerPrefs.SetInt(PrefBgmMuted, bgmMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetSfxMuted(bool muted)
        {
            sfxMuted = muted;
            PlayerPrefs.SetInt(PrefSfxMuted, sfxMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
            OnAudioSettingsChanged?.Invoke();
        }
    }
}
