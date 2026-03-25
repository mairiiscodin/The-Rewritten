using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single audio controller for main menu + gameplay SFX.
/// Managed via AudioSignals.
/// </summary>
public class MainMenuAudioController : MonoBehaviour
{
    public const string MusicPrefsKey = "MusicEnabled";
    public const string SfxPrefsKey = "SFXEnabled";

    public static MainMenuAudioController Instance { get; private set; }

    [Header("BGM")]
    [Tooltip("AudioSource phát nhạc nền menu.")]
    public AudioSource bgmSource;

    [Header("SFX")]
    [Tooltip("Danh sách AudioSource SFX (button click, hover, UI sounds...).")]
    public List<AudioSource> sfxSources = new List<AudioSource>();

    [Tooltip("AudioSource riêng để phát click UI (khuyên dùng 2D source).")]
    public AudioSource uiClickSource;

    [Tooltip("Clip click mặc định cho UI.")]
    public AudioClip uiClickClip;

    [Range(0f, 1f)]
    [Tooltip("Âm lượng click UI mặc định.")]
    public float uiClickVolume = 1f;

    [Tooltip("Tự động lấy AudioSource con làm SFX (trừ bgmSource).")]
    public bool autoCollectChildSfxSources = true;

    [Header("Gameplay SFX")]
    [Tooltip("AudioSource riêng cho SFX di chuyển.")]
    public AudioSource moveSfxSource;

    [Tooltip("AudioSource riêng cho SFX đẩy khối.")]
    public AudioSource pushSfxSource;

    [Tooltip("Clip SFX khi người chơi di chuyển.")]
    public AudioClip moveSfxClip;

    [Tooltip("Clip SFX khi người chơi đẩy khối.")]
    public AudioClip pushSfxClip;

    [Range(0f, 1f)]
    public float moveSfxVolume = 1f;

    [Range(0f, 1f)]
    public float pushSfxVolume = 1f;

    [Min(0f)]
    public float moveSfxCooldown = 0.03f;

    [Min(0f)]
    public float pushSfxCooldown = 0.03f;

    [Header("Defaults")]
    [Tooltip("Giá trị mặc định khi chưa có PlayerPrefs MusicEnabled.")]
    public bool defaultMusicEnabled = true;

    [Tooltip("Giá trị mặc định khi chưa có PlayerPrefs SFXEnabled.")]
    public bool defaultSfxEnabled = true;

    [Header("Lifecycle")]
    [Tooltip("Giữ AudioController khi đổi scene.")]
    public bool dontDestroyOnLoad = true;

    public bool MusicEnabled { get; private set; }
    public bool SfxEnabled { get; private set; }

    private float _nextMoveSfxTime;
    private float _nextPushSfxTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);
        ResolveSources();
        LoadAndApply();
    }

    private void OnEnable()
    {
        AudioSignals.OnUiClickRequested += PlayUiClick;
        AudioSignals.OnPlayerMoveRequested += PlayMoveSfx;
        AudioSignals.OnPlayerPushRequested += PlayPushSfx;
        AudioSignals.OnMusicToggleChanged += OnMusicToggleSignal;
        AudioSignals.OnSfxToggleChanged += OnSfxToggleSignal;
    }

    private void OnDisable()
    {
        AudioSignals.OnUiClickRequested -= PlayUiClick;
        AudioSignals.OnPlayerMoveRequested -= PlayMoveSfx;
        AudioSignals.OnPlayerPushRequested -= PlayPushSfx;
        AudioSignals.OnMusicToggleChanged -= OnMusicToggleSignal;
        AudioSignals.OnSfxToggleChanged -= OnSfxToggleSignal;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    [ContextMenu("Load And Apply")]
    public void LoadAndApply()
    {
        MusicEnabled = GetSavedMusicEnabled(defaultMusicEnabled);
        SfxEnabled = GetSavedSfxEnabled(defaultSfxEnabled);

        ApplyMusicState();
        ApplySfxState();
    }

    public void SetMusicEnabled(bool enabled, bool save = true)
    {
        MusicEnabled = enabled;
        if (save)
            SaveMusicEnabled(enabled);

        ApplyMusicState();
    }

    public void SetSfxEnabled(bool enabled, bool save = true)
    {
        SfxEnabled = enabled;
        if (save)
            SaveSfxEnabled(enabled);

        ApplySfxState();
    }

    public void PlayUiClick()
    {
        if (!SfxEnabled)
            return;

        if (uiClickSource == null || uiClickClip == null)
            return;

        uiClickSource.PlayOneShot(uiClickClip, uiClickVolume);
    }

    public void PlayMoveSfx()
    {
        if (!SfxEnabled)
            return;

        if (moveSfxSource == null || moveSfxClip == null)
            return;

        if (Time.time < _nextMoveSfxTime)
            return;

        _nextMoveSfxTime = Time.time + moveSfxCooldown;
        moveSfxSource.PlayOneShot(moveSfxClip, moveSfxVolume);
    }

    public void PlayPushSfx()
    {
        if (!SfxEnabled)
            return;

        if (pushSfxSource == null || pushSfxClip == null)
            return;

        if (Time.time < _nextPushSfxTime)
            return;

        _nextPushSfxTime = Time.time + pushSfxCooldown;
        pushSfxSource.PlayOneShot(pushSfxClip, pushSfxVolume);
    }

    public static bool GetSavedMusicEnabled(bool defaultValue = true)
    {
        return PlayerPrefs.GetInt(MusicPrefsKey, defaultValue ? 1 : 0) == 1;
    }

    public static bool GetSavedSfxEnabled(bool defaultValue = true)
    {
        return PlayerPrefs.GetInt(SfxPrefsKey, defaultValue ? 1 : 0) == 1;
    }

    public static void SaveMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(MusicPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SaveSfxEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(SfxPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ResolveSources()
    {
        if (bgmSource == null)
            bgmSource = GetComponent<AudioSource>();

        if (!autoCollectChildSfxSources)
            return;

        AudioSource[] found = GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < found.Length; i++)
        {
            AudioSource source = found[i];
            if (source == null || source == bgmSource || source == uiClickSource || source == moveSfxSource || source == pushSfxSource)
                continue;

            if (!sfxSources.Contains(source))
                sfxSources.Add(source);
        }
    }

    private void ApplyMusicState()
    {
        if (bgmSource == null)
            return;

        bgmSource.mute = !MusicEnabled;
    }

    private void ApplySfxState()
    {
        if (uiClickSource != null)
            uiClickSource.mute = !SfxEnabled;

        if (moveSfxSource != null)
            moveSfxSource.mute = !SfxEnabled;

        if (pushSfxSource != null)
            pushSfxSource.mute = !SfxEnabled;

        for (int i = 0; i < sfxSources.Count; i++)
        {
            AudioSource source = sfxSources[i];
            if (source == null)
                continue;

            source.mute = !SfxEnabled;
        }
    }

    private void OnMusicToggleSignal(bool enabled)
    {
        SetMusicEnabled(enabled, save: false);
    }

    private void OnSfxToggleSignal(bool enabled)
    {
        SetSfxEnabled(enabled, save: false);
    }
}
