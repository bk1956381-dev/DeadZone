using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Lightweight runtime mission HUD. Phase 6 can replace its presentation without changing game rules.</summary>
public class GameplayHUD : MonoBehaviour
{
    [SerializeField] private Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private Text suppliesText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text objectiveText;
    [SerializeField] private GameObject resultOverlay;
    [SerializeField] private Text resultText;
    [SerializeField] private Button restartButton;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GameManager gameManager;

    public void Configure(PlayerHealth health, GameManager manager, Text healthLabel, Image healthBar, Text suppliesLabel, Text scoreLabel, Text timerLabel, Text objectiveLabel, GameObject overlay, Text resultLabel, Button restart)
    {
        playerHealth = health;
        gameManager = manager;
        healthText = healthLabel;
        healthFill = healthBar;
        suppliesText = suppliesLabel;
        scoreText = scoreLabel;
        timerText = timerLabel;
        objectiveText = objectiveLabel;
        resultOverlay = overlay;
        resultText = resultLabel;
        restartButton = restart;
        if (gameManager != null) gameManager.StateChanged += OnStateChanged;
        if (playerHealth != null) playerHealth.HealthChanged += OnHealthChanged;
        Refresh();
    }

    private void Awake()
    {
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
    }

    private void OnDestroy()
    {
        if (gameManager != null) gameManager.StateChanged -= OnStateChanged;
        if (playerHealth != null) playerHealth.HealthChanged -= OnHealthChanged;
    }

    private void Update()
    {
        if (gameManager != null) Refresh();
    }

    public void Refresh()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (gameManager == null || playerHealth == null) return;
        UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaximumHealth);
        if (suppliesText != null) suppliesText.text = "SUPPLIES  " + gameManager.SuppliesCollected + " / " + gameManager.RequiredSupplies;
        if (scoreText != null) scoreText.text = "SCORE  " + gameManager.Score;
        if (timerText != null) timerText.text = FormatTime(gameManager.RemainingTime);
        if (objectiveText != null)
            objectiveText.text = gameManager.SuppliesCollected < gameManager.RequiredSupplies ? "OBJECTIVE  Collect all " + gameManager.RequiredSupplies + " supply boxes" : "OBJECTIVE  Reach the evacuation gate";
        OnStateChanged(gameManager.State);
    }

    private void UpdateHealth(int current, int maximum)
    {
        if (healthText != null) healthText.text = "HEALTH  " + current + " / " + maximum;
        if (healthFill != null) healthFill.fillAmount = maximum > 0 ? (float)current / maximum : 0f;
    }

    private void OnHealthChanged(int current, int maximum) => UpdateHealth(current, maximum);

    private void OnStateChanged(GameState state)
    {
        if (resultOverlay != null) resultOverlay.SetActive(state == GameState.Victory || state == GameState.Defeat);
        if (resultText != null)
            resultText.text = state == GameState.Victory ? "EVACUATED!" : state == GameState.Defeat ? "MISSION FAILED" : string.Empty;
    }

    private void Restart()
    {
        if (gameManager != null) gameManager.RestartScene();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static string FormatTime(float seconds)
    {
        var totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return (totalSeconds / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
    }
}
