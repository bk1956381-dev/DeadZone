using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects simple sliders to locally saved settings; audio values are ready for Phase 7.</summary>
public class SettingsPanelController : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Text musicValue;
    [SerializeField] private Text sfxValue;
    [SerializeField] private Text sensitivityValue;
    private bool initialized;
    public void Configure(Slider music, Slider sfx, Slider sensitivity, Text musicText, Text sfxText, Text sensitivityText)
    { musicSlider = music; sfxSlider = sfx; sensitivitySlider = sensitivity; musicValue = musicText; sfxValue = sfxText; sensitivityValue = sensitivityText; if (Application.isPlaying) Bind(); }
    private void OnEnable() { if (musicSlider != null) { Bind(); LoadValues(); } }
    private void Bind()
    {
        if (initialized) return;
        if (musicSlider == null || sfxSlider == null || sensitivitySlider == null) return;
        initialized = true;
        musicSlider.onValueChanged.AddListener(SetMusic);
        sfxSlider.onValueChanged.AddListener(SetSfx);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        LoadValues();
    }
    private void LoadValues()
    {
        var settings = GetSettings();
        musicSlider.SetValueWithoutNotify(settings.MusicVolume);
        sfxSlider.SetValueWithoutNotify(settings.SfxVolume);
        sensitivitySlider.SetValueWithoutNotify(settings.CameraSensitivity);
        UpdateLabels();
    }
    private SettingsManager GetSettings()
    {
        if (SettingsManager.Instance == null) new GameObject("SettingsManager").AddComponent<SettingsManager>();
        return SettingsManager.Instance;
    }
    private void SetMusic(float value) { GetSettings().SetMusicVolume(value); UpdateLabels(); }
    private void SetSfx(float value) { GetSettings().SetSfxVolume(value); UpdateLabels(); }
    private void SetSensitivity(float value) { GetSettings().SetCameraSensitivity(value); UpdateLabels(); }
    private void UpdateLabels()
    {
        if (musicValue != null) musicValue.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
        if (sensitivityValue != null) sensitivityValue.text = Mathf.RoundToInt(sensitivitySlider.value * 100f) + "%";
    }
    public void ResetDefaults() { GetSettings().ResetDefaults(); LoadValues(); }
}
