using UnityEngine;

/// <summary>Combines UI touch controls and safely resets transient input when a pointer is interrupted.</summary>
public class MobileInput : MonoBehaviour
{
    [SerializeField] private VirtualJoystick joystick;
    private Vector2 lookDelta;
    private bool jumpPressed;
    public bool SprintHeld { get; private set; }
    public Vector2 Move => joystick != null ? joystick.Value : Vector2.zero;

    public void Configure(VirtualJoystick movementJoystick) => joystick = movementJoystick;
    public void SetSprint(bool held) => SprintHeld = held;
    public void PressJump() => jumpPressed = true;
    public bool ConsumeJumpPressed()
    {
        var pressed = jumpPressed;
        jumpPressed = false;
        return pressed;
    }
    public void AddLookDelta(Vector2 delta) => lookDelta += delta;
    public Vector2 ConsumeLookDelta()
    {
        var delta = lookDelta;
        lookDelta = Vector2.zero;
        return delta;
    }
    public void ResetInputs()
    {
        SprintHeld = false;
        jumpPressed = false;
        lookDelta = Vector2.zero;
        if (joystick != null) joystick.ResetJoystick();
    }
    private void OnDisable() => ResetInputs();
}