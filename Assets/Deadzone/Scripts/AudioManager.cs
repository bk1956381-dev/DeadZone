using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;

/// <summary>Small scene-persistent audio hub. Clips can be assigned in the Inspector.</summary>
[AutoStaticsCleanup]
public partial class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Optional clips")]
    [SerializeField] private AudioClip menuMusic = null;
    [SerializeField] private AudioClip gameplayMusic = null;
    [SerializeField] private AudioClip townAmbience = null;
    [SerializeField] private AudioClip uiClick = null;
    [SerializeField] private AudioClip zombieGroan = null;
    [SerializeField] private AudioClip zombieAttack = null;
    [SerializeField] private AudioClip walkingFootstep = null;
    [SerializeField] private AudioClip runningFootstep = null;
    [SerializeField] private AudioClip jump = null;
    [SerializeField] private AudioClip landing = null;
    [SerializeField] private AudioClip playerDamage = null;
    [SerializeField] private AudioClip healing = null;
    [SerializeField] private AudioClip supply = null;
    [SerializeField] private AudioClip gateUnlocked = null;
    [SerializeField] private AudioClip victory = null;
    [SerializeField] private AudioClip defeat = null;

    private AudioSource musicSource;
    private AudioSource ambienceSource;
    private AudioSource effectsSource;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = MakeSource("Music", true, false);
        ambienceSource = MakeSource("Town Ambience", true, false);
        effectsSource = MakeSource("Sound Effects", false, false);
        ApplySavedVolumes();
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private AudioSource MakeSource(string sourceName, bool loop, bool spatial)
    {
        var sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);
        var source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = spatial ? 1f : 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.maxDistance = 18f;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        var isTown = scene.name == "DeadzoneTown";
        SetLoop(musicSource, isTown ? gameplayMusic : menuMusic);
        SetLoop(ambienceSource, isTown ? townAmbience : null);
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            button.onClick.AddListener(PlayUiClick);
    }

    private static void SetLoop(AudioSource source, AudioClip clip)
    {
        if (source == null || source.clip == clip) return;
        source.Stop();
        source.clip = clip;
        if (clip != null) source.Play();
    }

    public void SetMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        if (musicSource != null) musicSource.volume = value;
        if (ambienceSource != null) ambienceSource.volume = value * 0.38f;
    }

    public void SetSfxVolume(float value)
    {
        value = Mathf.Clamp01(value);
        if (effectsSource != null) effectsSource.volume = value;
    }

    public void PlayUiClick() => PlayOneShot(uiClick);
    public void PlayZombieGroan(Vector3 position) => PlaySpatial(zombieGroan, position);
    public void PlayZombieAttack(Vector3 position) => PlaySpatial(zombieAttack, position);
    public void PlayFootstep(bool sprinting) => PlayOneShot(sprinting ? runningFootstep : walkingFootstep);
    public void PlayJump() => PlayOneShot(jump);
    public void PlayLanding() => PlayOneShot(landing);
    public void PlayPlayerDamage() => PlayOneShot(playerDamage);
    public void PlayHealing() => PlayOneShot(healing);
    public void PlaySupply() => PlayOneShot(supply);
    public void PlayGateUnlocked() => PlayOneShot(gateUnlocked);
    public void PlayVictory() => PlayOneShot(victory);
    public void PlayDefeat() => PlayOneShot(defeat);

    private void PlayOneShot(AudioClip clip)
    {
        if (clip != null && effectsSource != null) effectsSource.PlayOneShot(clip);
    }

    private void PlaySpatial(AudioClip clip, Vector3 position)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, PlayerPrefs.GetFloat("DeadZone.SfxVolume", 0.8f));
    }

    private void ApplySavedVolumes()
    {
        SetMusicVolume(PlayerPrefs.GetFloat("DeadZone.MusicVolume", 0.7f));
        SetSfxVolume(PlayerPrefs.GetFloat("DeadZone.SfxVolume", 0.8f));
    }
}
