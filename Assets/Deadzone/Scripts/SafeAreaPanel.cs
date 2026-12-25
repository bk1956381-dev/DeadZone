using UnityEngine;

/// <summary>Keeps landscape HUD controls inside the device safe area.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaPanel : MonoBehaviour
{
    private RectTransform panel;
    private Rect lastSafeArea;
    private Vector2Int lastResolution;

    private void Awake() => panel = (RectTransform)transform;
    private void Update()
    {
        if (panel == null) panel = (RectTransform)transform;
        if (lastSafeArea == Screen.safeArea && lastResolution.x == Screen.width && lastResolution.y == Screen.height) return;
        lastSafeArea = Screen.safeArea;
        lastResolution = new Vector2Int(Screen.width, Screen.height);
        panel.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
        panel.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
    }
}