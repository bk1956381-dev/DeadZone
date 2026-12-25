using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;

/// <summary>Deterministic Play Mode smoke checks using the same PlayerInput and movement loop.</summary>
[NoAutoStaticsCleanup]
public static class DeadzonePhase3PlayModeCheck
{
    private static PlayerController player;
    private static PlayerInput input;
    private static Vector3 phaseStart;
    private static Vector3 cameraStart;
    private static float peakJumpY;
    private static double phaseStartedAt;
    private static int phase;
    private static bool failed;

    [MenuItem("DeadZone/Phase 3/Run Play Mode Smoke Checks")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before running the Phase 3 smoke checks.");
        var playerObject = GameObject.FindWithTag("Player");
        if (playerObject == null) throw new InvalidOperationException("Player tag was not found in Play Mode.");
        player = playerObject.GetComponent<PlayerController>();
        input = playerObject.GetComponent<PlayerInput>();
        if (player == null || input == null) throw new InvalidOperationException("Player controller or input component is missing.");

        failed = false;
        phase = 1;
        phaseStart = playerObject.transform.position;
        cameraStart = Camera.main.transform.position;
        input.SetAutomationInput(Vector2.right, false, false);
        phaseStartedAt = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        var uiOkay = VerifyMobileUI();
        Check(uiOkay, "mobileUI", "touch controls are referenced");
        Debug.Log("PHASE3_TEST_BEGIN playerSpawned=true");
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || player == null || input == null)
        {
            Finish(false, "Play Mode ended before checks completed.");
            return;
        }
        if (phase == 1 && Elapsed() >= 0.7)
        {
            var distance = HorizontalDistance(phaseStart, player.transform.position);
            Check(distance > 0.7f, "walk", "distance=" + distance.ToString("F2"));
            phaseStart = player.transform.position;
            input.SetAutomationInput(Vector2.right, true, false);
            NextPhase(2);
        }
        else if (phase == 2 && Elapsed() >= 0.7)
        {
            var distance = HorizontalDistance(phaseStart, player.transform.position);
            Check(distance > 1.7f, "sprint", "distance=" + distance.ToString("F2"));
            phaseStart = player.transform.position;
            peakJumpY = player.transform.position.y;
            input.SetAutomationInput(Vector2.zero, false, true);
            NextPhase(3);
        }
        else if (phase == 3 && Elapsed() >= 0.1)
        {
            input.SetAutomationInput(Vector2.zero, false, false);
            if (player.transform.position.y > peakJumpY) peakJumpY = player.transform.position.y;
            if (Elapsed() >= 0.8)
            {
                Check(peakJumpY - phaseStart.y > 0.45f, "jump", "height=" + (peakJumpY - phaseStart.y).ToString("F2"));
                Check(player.IsGrounded, "gravity/grounding", "grounded=" + player.IsGrounded);
                var cameraShift = Vector3.Distance(cameraStart, Camera.main.transform.position);
                Check(cameraShift > 0.5f, "cameraFollow", "cameraShift=" + cameraShift.ToString("F2"));
                phaseStart = player.transform.position;
                input.SetAutomationInput(Vector2.right, false, false);
                NextPhase(4);
            }
        }
        else if (phase == 4 && Elapsed() >= 1.5)
        {
            var blockedDistance = HorizontalDistance(phaseStart, player.transform.position);
            Check(blockedDistance < 4.8f, "buildingCollision", "blockedDistance=" + blockedDistance.ToString("F2"));
            input.ClearAutomationInput();
            Finish(!failed, "");
        }
    }

    private static bool VerifyMobileUI()
    {
        var mobile = UnityEngine.Object.FindAnyObjectByType<MobileInput>();
        var joystick = UnityEngine.Object.FindAnyObjectByType<VirtualJoystick>();
        var look = UnityEngine.Object.FindAnyObjectByType<TouchLook>();
        var buttons = UnityEngine.Object.FindObjectsByType<TouchButton>();
        var canvas = mobile != null ? mobile.GetComponent<Canvas>() : null;
        var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        var okay = mobile != null && joystick != null && look != null && buttons.Length == 2 && canvas != null && canvas.GetComponent<CanvasScaler>() != null && eventSystem != null;
        Debug.Log("PHASE3_UI_CHECK joystick=" + (joystick != null) + " lookArea=" + (look != null) + " buttons=" + buttons.Length + " canvasScaler=" + (canvas != null && canvas.GetComponent<CanvasScaler>() != null) + " eventSystem=" + (eventSystem != null));
        return okay;
    }

    private static void NextPhase(int next)
    {
        phase = next;
        phaseStartedAt = EditorApplication.timeSinceStartup;
    }
    private static double Elapsed() => EditorApplication.timeSinceStartup - phaseStartedAt;
    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }
    private static void Check(bool okay, string name, string details)
    {
        if (okay) Debug.Log("PHASE3_TEST_OK " + name + " " + details);
        else { failed = true; Debug.LogError("PHASE3_TEST_FAIL " + name + " " + details); }
    }
    private static void Finish(bool okay, string reason)
    {
        EditorApplication.update -= Tick;
        if (input != null) input.ClearAutomationInput();
        if (!string.IsNullOrEmpty(reason)) Debug.LogError("PHASE3_TEST_ABORT " + reason);
        Debug.Log((okay ? "PHASE3_PLAYMODE_OK" : "PHASE3_PLAYMODE_FAILED") + " allChecks=" + okay);
        player = null;
        input = null;
    }
}
