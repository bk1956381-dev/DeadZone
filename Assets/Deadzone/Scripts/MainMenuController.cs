using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Handles navigation and panels on the offline title screen.</summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject howToPanel;
    private void Awake() { if (mainPanel != null) ShowMain(); }
    public void ShowMain() { SetPanels(true, false, false); }
    public void ShowSettings() { SetPanels(false, true, false); }
    public void ShowHowToPlay() { SetPanels(false, false, true); }
    private void SetPanels(bool main, bool settings, bool instructions)
    {
        if (mainPanel != null) mainPanel.SetActive(main);
        if (settingsPanel != null) settingsPanel.SetActive(settings);
        if (howToPanel != null) howToPanel.SetActive(instructions);
    }
    public void Play() { Time.timeScale = 1f; SceneManager.LoadScene("DeadzoneTown"); }
    public void Exit() { SettingsManager.Instance?.Save(); Application.Quit(); }
    public void Configure(GameObject main, GameObject settings, GameObject howTo) { mainPanel = main; settingsPanel = settings; howToPanel = howTo; ShowMain(); }
}
