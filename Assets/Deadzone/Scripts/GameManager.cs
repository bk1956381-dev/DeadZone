using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, Victory, Defeat }

/// <summary>Owns the small set of mission values and transitions between play, pause and endings.</summary>
public class GameManager : MonoBehaviour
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

    public GameState State => gameState;
    public int Score => score;
    public int SuppliesCollected => suppliesCollected;
    public int RequiredSupplies => requiredSupplies;
    public float RemainingTime => remainingTime;
    public float MissionDuration => missionDuration;
    public event Action<GameState> StateChanged;
    public event Action<int, int, int> MissionChanged;

    public void Configure(PlayerHealth health, PlayerController controller, PlayerInput input, SpawnManager spawner, EscapeGate gate, GameplayHUD hud)
    {
        playerHealth = health;
        playerController = controller;
        playerInput = input;
        spawnManager = spawner;
        escapeGate = gate;
        gameplayHUD = hud;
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
    }

    private void Start()
    {
        Time.timeScale = 1f;
        remainingTime = missionDuration;
        gameState = GameState.Playing;
        if (playerHealth != null) playerHealth.PlayerDied += HandlePlayerDied;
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
        if (remainingTime <= 0f) EndGame(GameState.Defeat);
    }

    public bool CollectSupply(int points)
    {
        if (gameState != GameState.Playing || suppliesCollected >= requiredSupplies) return false;
        suppliesCollected++;
        score += Mathf.Max(0, points);
        MissionChanged?.Invoke(suppliesCollected, requiredSupplies, score);
        if (suppliesCollected >= requiredSupplies && escapeGate != null) escapeGate.SetLocked(false);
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

    private void HandlePlayerDied() => EndGame(GameState.Defeat);

    private void EndGame(GameState result)
    {
        if (gameState == GameState.Victory || gameState == GameState.Defeat) return;
        if (result != GameState.Victory && result != GameState.Defeat) return;
        if (result == GameState.Victory && suppliesCollected < requiredSupplies) return;
        Time.timeScale = 1f;
        gameState = result;
        if (playerController != null) playerController.enabled = false;
        if (playerInput != null) playerInput.enabled = false;
        if (spawnManager != null) spawnManager.SetSpawningEnabled(false);
        var zombies = FindObjectsByType<ZombieController>();
        foreach (var zombie in zombies) zombie.SetCombatEnabled(false);
        StateChanged?.Invoke(gameState);
        if (gameplayHUD != null) gameplayHUD.Refresh();
        Debug.Log("MISSION_ENDED state=" + gameState + " score=" + score + " supplies=" + suppliesCollected);
    }

#if UNITY_EDITOR
    public void ResetForEditorTest()
    {
        Time.timeScale = 1f;
        suppliesCollected = 0;
        score = 0;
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
