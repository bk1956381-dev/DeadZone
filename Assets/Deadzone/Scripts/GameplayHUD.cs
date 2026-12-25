using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Updates mission values, low-cost feedback and mobile-safe HUD elements.</summary>
public class GameplayHUD : MonoBehaviour
{
    [SerializeField] private Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private Text suppliesText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text objectiveText;
    [SerializeField] private Text notificationText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject legacyResultOverlay;
    [SerializeField] private Text legacyResultText;
    [SerializeField] private Button legacyRestartButton;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PauseMenuController pauseController;
    private Coroutine noticeRoutine;
    private Coroutine damageFlashRoutine;
    private Image damageFlash;
    private int lastHealth = -1;
    private bool lowTimeNoticeShown;

    public void Configure(PlayerHealth health, GameManager manager, Text healthLabel, Image healthBar, Text suppliesLabel, Text scoreLabel, Text timerLabel, Text objectiveLabel, GameObject overlay, Text resultLabel, Button restart)
    {
        playerHealth = health; gameManager = manager; healthText = healthLabel; healthFill = healthBar;
        suppliesText = suppliesLabel; scoreText = scoreLabel; timerText = timerLabel; objectiveText = objectiveLabel;
        legacyResultOverlay = overlay; legacyResultText = resultLabel; legacyRestartButton = restart;
        Refresh();
    }

    public void ConfigureProfessional(PlayerHealth health, GameManager manager, Text healthLabel, Image healthBar,
        Text suppliesLabel, Text scoreLabel, Text timerLabel, Text objectiveLabel, Text notice,
        Button pause, PauseMenuController pauseFlow)
    {
        playerHealth = health; gameManager = manager; healthText = healthLabel; healthFill = healthBar;
        suppliesText = suppliesLabel; scoreText = scoreLabel; timerText = timerLabel; objectiveText = objectiveLabel;
        notificationText = notice; pauseButton = pause; pauseController = pauseFlow;
        damageFlash = transform.Find("Damage Flash")?.GetComponent<Image>();
        Refresh();
    }

    private void Start()
    {
        if (legacyRestartButton != null) legacyRestartButton.onClick.AddListener(Restart);
        if (pauseButton != null) pauseButton.onClick.AddListener(() => { if (pauseController != null) pauseController.Pause(); });
        Subscribe();
        Refresh();
    }

    private void Subscribe()
    {
        if (gameManager != null) { gameManager.StateChanged += OnStateChanged; gameManager.MissionNotice += ShowNotice; }
        if (playerHealth != null) playerHealth.HealthChanged += OnHealthChanged;
    }
    private void OnDestroy()
    {
        if (gameManager != null) { gameManager.StateChanged -= OnStateChanged; gameManager.MissionNotice -= ShowNotice; }
        if (playerHealth != null) playerHealth.HealthChanged -= OnHealthChanged;
    }
    private void Update()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager != null) Refresh();
    }
    public void Refresh()
    {
        if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager == null || playerHealth == null) return;
        if (gameManager.RemainingTime > 30f) lowTimeNoticeShown = false;
        UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaximumHealth);
        if (suppliesText != null) suppliesText.text = "SUPPLIES  " + gameManager.SuppliesCollected + " / " + gameManager.RequiredSupplies;
        if (scoreText != null) scoreText.text = "SCORE  " + gameManager.Score.ToString("0000");
        if (timerText != null)
        {
            timerText.text = FormatTime(gameManager.RemainingTime);
            timerText.color = gameManager.RemainingTime < 30f ? new Color(1f, 0.34f, 0.2f) : new Color(0.95f, 0.79f, 0.42f);
        }
        if (!lowTimeNoticeShown && gameManager.RemainingTime <= 30f && gameManager.State == GameState.Playing)
        {
            lowTimeNoticeShown = true;
            ShowNotice("LOW TIME  REACH THE EVACUATION GATE");
        }
        if (objectiveText != null)
            objectiveText.text = gameManager.SuppliesCollected < gameManager.RequiredSupplies ? "OBJECTIVE  Collect all " + gameManager.RequiredSupplies + " supply boxes" : "OBJECTIVE  Reach the evacuation gate";
        OnStateChanged(gameManager.State);
    }
    private void UpdateHealth(int current, int maximum)
    {
        if (lastHealth >= 0 && current < lastHealth)
        {
            if (current > 0) ShowNotice(current <= maximum * .25f ? "LOW HEALTH  FIND A MEDICAL KIT" : "DAMAGE TAKEN");
            FlashDamage();
        }
        if (healthText != null) healthText.text = "HEALTH  " + current + " / " + maximum;
        if (healthFill != null)
        {
            var fraction = maximum > 0 ? (float)current / maximum : 0f;
            healthFill.fillAmount = fraction;
            healthFill.color = fraction <= 0.25f ? new Color(0.86f, 0.18f, 0.12f) : fraction <= 0.5f ? new Color(0.94f, 0.53f, 0.14f) : new Color(0.28f, 0.72f, 0.38f);
        }
        lastHealth = current;
    }
    private void OnHealthChanged(int current, int maximum) => UpdateHealth(current, maximum);
    private void OnStateChanged(GameState state)
    {
        if (legacyResultOverlay != null) legacyResultOverlay.SetActive(state == GameState.Victory || state == GameState.Defeat);
        if (legacyResultText != null) legacyResultText.text = state == GameState.Victory ? "MISSION COMPLETE" : state == GameState.Defeat ? "MISSION FAILED" : string.Empty;
    }
    private void ShowNotice(string message)
    {
        if (notificationText == null) return;
        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(ShowNoticeForSeconds(message));
    }
    private IEnumerator ShowNoticeForSeconds(string message)
    {
        notificationText.text = message;
        notificationText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(2.2f);
        notificationText.gameObject.SetActive(false);
        noticeRoutine = null;
    }
    private void FlashDamage()
    {
        if (damageFlash == null) damageFlash = transform.Find("Damage Flash")?.GetComponent<Image>();
        if (damageFlash == null) return;
        if (damageFlashRoutine != null) StopCoroutine(damageFlashRoutine);
        damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
    }
    private IEnumerator DamageFlashRoutine()
    {
        var color = damageFlash.color;
        color.a = .22f;
        damageFlash.color = color;
        yield return new WaitForSecondsRealtime(.12f);
        var elapsed = 0f;
        while (elapsed < .3f)
        {
            elapsed += Time.unscaledDeltaTime;
            color.a = Mathf.Lerp(.22f, 0f, elapsed / .3f);
            damageFlash.color = color;
            yield return null;
        }
        color.a = 0f;
        damageFlash.color = color;
        damageFlashRoutine = null;
    }
    private void Restart() { if (gameManager != null) gameManager.RestartScene(); else SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    public static string FormatTime(float seconds)
    {
        var totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return (totalSeconds / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
    }
}
