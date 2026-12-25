using UnityEngine;

/// <summary>Moves the survivor with a CharacterController and camera-relative input.</summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float rotationSmoothness = 12f;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private PlayerInput playerInput;

    private float verticalVelocity;
    public bool IsGrounded { get; private set; }
    public float PlanarSpeed { get; private set; }

    public void Configure(CharacterController capsule, PlayerInput input)
    {
        characterController = capsule;
        playerInput = input;
    }

    private void Awake()
    {
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (playerInput == null) playerInput = GetComponent<PlayerInput>();
    }

    private void Update()
    {
        IsGrounded = characterController.isGrounded;
        if (IsGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

        var moveInput = playerInput.Move;
        var cameraForward = playerInput.CameraTransform != null ? playerInput.CameraTransform.forward : transform.forward;
        var cameraRight = playerInput.CameraTransform != null ? playerInput.CameraTransform.right : transform.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();

        // Camera-relative direction combines the camera's flat forward and right vectors.
        var desiredDirection = cameraForward * moveInput.y + cameraRight * moveInput.x;
        if (desiredDirection.sqrMagnitude > 1f) desiredDirection.Normalize();
        var speed = playerInput.SprintHeld ? sprintSpeed : walkSpeed;
        var horizontalVelocity = desiredDirection * speed;
        PlanarSpeed = horizontalVelocity.magnitude;

        if (desiredDirection.sqrMagnitude > 0.001f)
        {
            var targetRotation = Quaternion.LookRotation(desiredDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothness * Time.deltaTime);
        }

        // Jump height is converted into the upward speed needed to counter gravity.
        if (IsGrounded && playerInput.JumpPressed)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;

        var velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        // CharacterController.Move performs collision resolution and consumes a per-second velocity.
        characterController.Move(velocity * Time.deltaTime);
        IsGrounded = characterController.isGrounded;
    }
}
