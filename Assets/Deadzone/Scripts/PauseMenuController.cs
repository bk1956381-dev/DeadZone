using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the pause overlay and resets held mobile inputs when it opens.</summary>
public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject howToPanel;
    [SerializeField] private MobileInput mobileInput;
    private void Awake() { if (gameManager == null) gameManager = GameManager.Instance; }
    public void Configure(GameManager manager, GameObject overlay, GameObject pause, GameObject settings, GameObject howTo, MobileInput input)
    { gameManager = manager; overlayRoot = overlay; pausePanel = pause; settingsPanel = settings; howToPanel = howTo; mobileInput = input; }
    public void Pause()
    {
        if (mobileInput != null) mobileInput.ResetInputs();
        if (gameManager != null) gameManager.PauseGame();
        if (overlayRoot != null) overlayRoot.SetActive(true);
        ShowPause();
    }
    public void Resume()
    {
        SetPanels(false, false, false);
        if (overlayRoot != null) overlayRoot.SetActive(false);
        if (gameManager != null) gameManager.ResumeGame();
        if (mobileInput != null) mobileInput.ResetInputs();
    }
    public void RestartMission() { Time.timeScale = 1f; SceneManager.LoadScene("DeadzoneTown"); }
    public void MainMenu() { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); }
    public void ShowPause() { if (overlayRoot != null) overlayRoot.SetActive(true); SetPanels(true, false, false); }
    public void ShowSettings() { if (overlayRoot != null) overlayRoot.SetActive(true); SetPanels(false, true, false); }
    public void ShowHowToPlay() { if (overlayRoot != null) overlayRoot.SetActive(true); SetPanels(false, false, true); }
    private void SetPanels(bool pause, bool settings, bool howTo)
    { if (pausePanel != null) pausePanel.SetActive(pause); if (settingsPanel != null) settingsPanel.SetActive(settings); if (howToPanel != null) howToPanel.SetActive(howTo); }
}
