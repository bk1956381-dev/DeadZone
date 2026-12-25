using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Shows mission results and keeps all result actions available to touch users.</summary>
public class ResultsScreen : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private GameObject root;
    [SerializeField] private Text titleText;
    [SerializeField] private Text detailText;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button menuButton;
    public void Configure(GameManager game, GameObject panel, Text title, Text details, Button replay, Button menu)
    { manager = game; root = panel; titleText = title; detailText = details; replayButton = replay; menuButton = menu; }
    private void Start()
    { replayButton.onClick.AddListener(Replay); menuButton.onClick.AddListener(MainMenu); if (manager != null) { manager.StateChanged += OnStateChanged; OnStateChanged(manager.State); } }
    private void OnDestroy() { if (manager != null) manager.StateChanged -= OnStateChanged; }
    private void Update() { if (manager != null && (manager.State == GameState.Victory || manager.State == GameState.Defeat) && root != null) OnStateChanged(manager.State); }
    public void RefreshFromManager() { if (manager != null) OnStateChanged(manager.State); }
    private void OnStateChanged(GameState state)
    {
        var show = state == GameState.Victory || state == GameState.Defeat;
        root.SetActive(show);
        if (!show) return;
        titleText.text = state == GameState.Victory ? "MISSION COMPLETE" : "MISSION FAILED";
        var remaining = GameplayHUD.FormatTime(manager.RemainingTime);
        detailText.text = state == GameState.Victory
            ? "FINAL SCORE  " + manager.Score + "\nSUPPLIES  " + manager.SuppliesCollected + " / " + manager.RequiredSupplies + "\nTIME REMAINING  " + remaining + "\nHEALTH  " + FindAnyObjectByType<PlayerHealth>().CurrentHealth
            : manager.DefeatReason + "\nFINAL SCORE  " + manager.Score + "\nSUPPLIES  " + manager.SuppliesCollected + " / " + manager.RequiredSupplies;
        replayButton.GetComponentInChildren<Text>().text = state == GameState.Victory ? "PLAY AGAIN" : "RETRY MISSION";
    }
    public void Replay() { Time.timeScale = 1f; SceneManager.LoadScene("DeadzoneTown"); }
    public void MainMenu() { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); }
}
