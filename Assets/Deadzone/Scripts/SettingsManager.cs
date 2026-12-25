using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

/// <summary>Stores local audio preferences and applies camera sensitivity immediately.</summary>
[AutoStaticsCleanup]
public partial class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }
    private const string MusicKey = "DeadZone.MusicVolume";
    private const string SfxKey = "DeadZone.SfxVolume";
    private const string SensitivityKey = "DeadZone.CameraSensitivity";
    public float MusicVolume { get; private set; } = 0.7f;
    public float SfxVolume { get; private set; } = 0.8f;
    public float CameraSensitivity { get; private set; } = 0.12f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        Load();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyCameraSensitivity();

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        AudioManager.Instance?.SetMusicVolume(MusicVolume);
    }
    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        AudioManager.Instance?.SetSfxVolume(SfxVolume);
    }
    public void SetCameraSensitivity(float value)
    {
        CameraSensitivity = Mathf.Clamp(value, 0.04f, 0.3f);
        PlayerPrefs.SetFloat(SensitivityKey, CameraSensitivity);
        ApplyCameraSensitivity();
    }

    public void ResetDefaults()
    {
        SetMusicVolume(0.7f);
        SetSfxVolume(0.8f);
        SetCameraSensitivity(0.12f);
        PlayerPrefs.Save();
    }

    private void Load()
    {
        MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.7f);
        SfxVolume = PlayerPrefs.GetFloat(SfxKey, 0.8f);
        CameraSensitivity = PlayerPrefs.GetFloat(SensitivityKey, 0.12f);
        AudioManager.Instance?.SetMusicVolume(MusicVolume);
        AudioManager.Instance?.SetSfxVolume(SfxVolume);
        ApplyCameraSensitivity();
    }

    private void ApplyCameraSensitivity()
    {
        var camera = FindAnyObjectByType<CameraController>();
        if (camera != null) camera.SetSensitivity(CameraSensitivity);
    }

    public void Save() => PlayerPrefs.Save();
}
