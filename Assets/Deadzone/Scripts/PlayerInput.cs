using UnityEngine;

/// <summary>Reads keyboard, mouse, joystick and touch UI input in one place.</summary>
public class PlayerInput : MonoBehaviour
{
    [SerializeField] private MobileInput mobileInput;
    [SerializeField] private Transform cameraTransform;

    public Vector2 Move { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }
    public Vector2 LookDelta { get; private set; }

#if UNITY_EDITOR
    private bool automationOverride;
    private Vector2 automationMove;
    private bool automationSprint;
    private bool automationJump;

    public void SetAutomationInput(Vector2 move, bool sprint, bool jump)
    {
        automationOverride = true;
        automationMove = move;
        automationSprint = sprint;
        automationJump = jump;
    }

    public void ClearAutomationInput() => automationOverride = false;
#endif

    public void Configure(MobileInput mobile, Transform viewCamera)
    {
        mobileInput = mobile;
        cameraTransform = viewCamera;
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (automationOverride)
        {
            Move = Vector2.ClampMagnitude(automationMove, 1f);
            SprintHeld = automationSprint;
            JumpPressed = automationJump;
            LookDelta = Vector2.zero;
            return;
        }
#endif
        // Input.GetAxisRaw keeps the course keyboard examples usable with both input backends enabled.
        var keyboardMove = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (keyboardMove.sqrMagnitude > 1f) keyboardMove.Normalize();
        var touchMove = mobileInput != null ? mobileInput.Move : Vector2.zero;
        Move = Vector2.ClampMagnitude(keyboardMove + touchMove, 1f);
        SprintHeld = Input.GetKey(KeyCode.LeftShift) || (mobileInput != null && mobileInput.SprintHeld);
        JumpPressed = Input.GetKeyDown(KeyCode.Space) || (mobileInput != null && mobileInput.ConsumeJumpPressed());

        // Right mouse drag is reserved for Editor testing. Touch look only comes from its own UI area.
        LookDelta = Vector2.zero;
        if (Input.GetMouseButton(1))
            LookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
        if (mobileInput != null) LookDelta += mobileInput.ConsumeLookDelta();
    }

    public Transform CameraTransform => cameraTransform;
}
