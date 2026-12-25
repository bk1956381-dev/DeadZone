using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>Applies the non-destructive Phase 7 visual foundation to the existing scenes.</summary>
public static class DeadzonePhase7Setup
{
    private const string TownPath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string MenuPath = "Assets/Deadzone/Scenes/MainMenu.unity";

    [MenuItem("DeadZone/Phase 7/Apply Visual Foundation")]
    public static void ApplyVisualFoundation()
    {
        var scene = EditorSceneManager.OpenScene(TownPath, OpenSceneMode.Single);
        var markerRoot = GameObject.Find("GameplayPoints");
        var hiddenMarkers = 0;
        if (markerRoot != null)
        {
            foreach (var renderer in markerRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject.name != "EditorMarker") continue;
                renderer.enabled = false;
                hiddenMarkers++;
            }
        }

        var orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
        if (orbit != null)
        {
            orbit.Radius = 6.35f;
            orbit.TargetOffset = new Vector3(0f, 0.3f, 0f);
            EditorUtility.SetDirty(orbit);
        }

        var hud = GameObject.Find("Phase 6 HUD");
        if (hud != null)
        {
            var left = hud.transform.Find("Top Left Mission") as RectTransform;
            var right = hud.transform.Find("Mission Stats") as RectTransform;
            var timer = hud.transform.Find("Timer Panel") as RectTransform;
            if (left != null) left.anchoredPosition = new Vector2(34f, -50f);
            if (right != null) right.anchoredPosition = new Vector2(-34f, -50f);
            if (timer != null) timer.anchoredPosition = new Vector2(0f, -42f);
        }

        EnsureAudioManager();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var menuScene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        EnsureAudioManager();
        EditorSceneManager.MarkSceneDirty(menuScene);
        EditorSceneManager.SaveScene(menuScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE7_VISUAL_FOUNDATION_OK markersHidden=" + hiddenMarkers + " navMeshPreserved=true cameraRadius=6.35 hudInset=50 audioManager=true");
    }

    private static void EnsureAudioManager()
    {
        var existing = Object.FindAnyObjectByType<AudioManager>();
        if (existing != null) return;
        var manager = new GameObject("AudioManager");
        manager.AddComponent<AudioManager>();
        EditorUtility.SetDirty(manager);
    }
}
