using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

public enum GameState { Playing, Paused, Victory, Defeat }

/// <summary>Owns the small set of mission values and transitions between play, pause and endings.</summary>
[AutoStaticsCleanup]
public partial class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Mission settings")]
    [SerializeField, Min(1)] private int requiredSupplies = 5;
    [SerializeField, Min(1f)] private float missionDuration = 180f;
    [Header("Scene references")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private SpawnManager spawnManager;
    [SerializeField] private EscapeGate escapeGate;
    [SerializeField] private GameplayHUD gameplayHUD;

    private GameState gameState = GameState.Playing;
    private float remainingTime;
    private int suppliesCollected;
    private int score;
    private string defeatReason = "You were eliminated.";

    public GameState State => gameState;
    public int Score => score;
    public int SuppliesCollected => suppliesCollected;
    public int RequiredSupplies => requiredSupplies;
    public float RemainingTime => remainingTime;
    public float MissionDuration => missionDuration;
    public string DefeatReason => defeatReason;
    public event Action<GameState> StateChanged;
    public event Action<int, int, int> MissionChanged;
    public event Action<string> MissionNotice;

    public void NotifyMedicalRecovery(int amount) => MissionNotice?.Invoke("MEDICAL KIT  +" + amount + " HP");

    public void Configure(PlayerHealth health, PlayerController controller, PlayerInput input, SpawnManager spawner, EscapeGate gate, GameplayHUD hud)
    {
        playerHealth = health;
        playerController = controller;
        playerInput = input;
        spawnManager = spawner;
        escapeGate = gate;
        gameplayHUD = hud;
    }

    /// <summary>Sets the intended Phase 5/7 mission values when repairing a serialized scene.</summary>
    public void ConfigurePlayableMission(int suppliesRequired = 5, float durationSeconds = 180f)
    {
        requiredSupplies = Mathf.Max(1, suppliesRequired);
        missionDuration = Mathf.Max(1f, durationSeconds);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        if (playerInput == null) playerInput = FindAnyObjectByType<PlayerInput>();
        if (spawnManager == null) spawnManager = FindAnyObjectByType<SpawnManager>();
        if (escapeGate == null) escapeGate = FindAnyObjectByType<EscapeGate>();
        if (gameplayHUD == null) gameplayHUD = FindAnyObjectByType<GameplayHUD>();
        if (playerHealth != null) playerHealth.PlayerDied += HandlePlayerDied;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        remainingTime = missionDuration;
        gameState = GameState.Playing;
        if (escapeGate != null) escapeGate.SetLocked(true);
        MissionChanged?.Invoke(suppliesCollected, requiredSupplies, score);
        StateChanged?.Invoke(gameState);
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.PlayerDied -= HandlePlayerDied;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (gameState != GameState.Playing) return;
        remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        if (gameplayHUD != null) gameplayHUD.Refresh();
        if (remainingTime <= 0f) EndGame(GameState.Defeat, "Time ran out.");
    }

    public bool CollectSupply(int points)
    {
        if (gameState != GameState.Playing || suppliesCollected >= requiredSupplies) return false;
        suppliesCollected++;
        score += Mathf.Max(0, points);
        MissionChanged?.Invoke(suppliesCollected, requiredSupplies, score);
        if (suppliesCollected >= requiredSupplies && escapeGate != null)
        {
            escapeGate.SetLocked(false);
            AudioManager.Instance?.PlayGateUnlocked();
        }
        var scoreNotice = "+" + Mathf.Max(0, points) + " Score";
        if (suppliesCollected == requiredSupplies)
            MissionNotice?.Invoke(scoreNotice + "\nEvacuation gate unlocked! Reach the exit.");
        else
            MissionNotice?.Invoke(scoreNotice + "\nSupplies: " + suppliesCollected + "/" + requiredSupplies);
        if (gameplayHUD != null) gameplayHUD.Refresh();
        return true;
    }

    public bool TryEscape()
    {
        if (gameState != GameState.Playing || suppliesCollected < requiredSupplies) return false;
        EndGame(GameState.Victory);
        return true;
    }

    public void PauseGame()
    {
        if (gameState != GameState.Playing) return;
        gameState = GameState.Paused;
        Time.timeScale = 0f;
        StateChanged?.Invoke(gameState);
        if (gameplayHUD != null) gameplayHUD.Refresh();
    }

    public void ResumeGame()
    {
        if (gameState != GameState.Paused) return;
        Time.timeScale = 1f;
        gameState = GameState.Playing;
        StateChanged?.Invoke(gameState);
    }

    public void RestartScene()
    {
        Time.timeScale = 1f;
        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.name);
    }

    private void HandlePlayerDied() => EndGame(GameState.Defeat, "You were eliminated.");

    private void EndGame(GameState result, string reason = "")
    {
        if (gameState == GameState.Victory || gameState == GameState.Defeat) return;
        if (result != GameState.Victory && result != GameState.Defeat) return;
        if (result == GameState.Victory && suppliesCollected < requiredSupplies) return;
        if (result == GameState.Defeat) defeatReason = string.IsNullOrEmpty(reason) ? "You were eliminated." : reason;
        Time.timeScale = 1f;
        gameState = result;
        if (result == GameState.Victory) AudioManager.Instance?.PlayVictory();
        else AudioManager.Instance?.PlayDefeat();
        if (playerController != null) playerController.enabled = false;
        if (playerInput != null) playerInput.enabled = false;
        if (spawnManager != null) spawnManager.SetSpawningEnabled(false);
        var zombies = FindObjectsByType<ZombieController>();
        foreach (var zombie in zombies) zombie.SetCombatEnabled(false);
        StateChanged?.Invoke(gameState);
        var resultScreen = FindAnyObjectByType<ResultsScreen>();
        if (resultScreen != null) resultScreen.RefreshFromManager();
        if (gameplayHUD != null) gameplayHUD.Refresh();
        Debug.Log("MISSION_ENDED state=" + gameState + " score=" + score + " supplies=" + suppliesCollected);
    }

#if UNITY_EDITOR
    public void ResetForEditorTest()
    {
        Time.timeScale = 1f;
        suppliesCollected = 0;
        score = 0;
        defeatReason = "You were eliminated.";
        remainingTime = missionDuration;
        gameState = GameState.Playing;
        if (playerHealth != null) playerHealth.SetHealthForEditorTest(playerHealth.MaximumHealth);
        if (playerController != null) playerController.enabled = true;
        if (playerInput != null) playerInput.enabled = true;
        if (spawnManager != null) spawnManager.SetSpawningEnabled(true);
        foreach (var zombie in FindObjectsByType<ZombieController>()) zombie.SetCombatEnabled(true);
        if (escapeGate != null) escapeGate.SetLocked(true);
        StateChanged?.Invoke(gameState);
        MissionChanged?.Invoke(suppliesCollected, requiredSupplies, score);
        if (gameplayHUD != null) gameplayHUD.Refresh();
    }

    public void SetTimerForEditorTest(float seconds) => remainingTime = Mathf.Max(0f, seconds);
#endif
}
