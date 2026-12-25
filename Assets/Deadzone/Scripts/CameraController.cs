using UnityEngine;
using Unity.Cinemachine;

/// <summary>Feeds mouse and touch look input to Cinemachine 3 orbital axes.</summary>
public class CameraController : MonoBehaviour
{
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;
    [SerializeField] private float sensitivity = 0.12f;
    [SerializeField] private float minimumPitch = -12f;
    [SerializeField] private float maximumPitch = 48f;
    public void Configure(PlayerInput input, CinemachineOrbitalFollow orbit) { playerInput = input; orbitalFollow = orbit; }
    public float Sensitivity => sensitivity;
    public void SetSensitivity(float value) => sensitivity = Mathf.Clamp(value, 0.04f, 0.3f);

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || playerInput == null || orbitalFollow == null) return;
        var delta = playerInput.LookDelta;
        orbitalFollow.HorizontalAxis.Value += delta.x * sensitivity;
        orbitalFollow.VerticalAxis.Value = Mathf.Clamp(orbitalFollow.VerticalAxis.Value - delta.y * sensitivity, minimumPitch, maximumPitch);
    }
}
