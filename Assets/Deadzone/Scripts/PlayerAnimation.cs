using UnityEngine;

/// <summary>Lightweight placeholder locomotion animation for the replaceable low-poly survivor model.</summary>
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private PlayerController controller;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;
    [SerializeField] private float swingAngle = 28f;
    private PlayerHealth health;
    private float gaitTime;
    private float footstepTimer;
    private bool wasGrounded = true;
    private bool hasSpeed, hasGrounded, hasSprinting, hasJump, hasDeath;
    public void Configure(PlayerController movement, Animator modelAnimator, Transform armL, Transform armR, Transform legL, Transform legR)
    { controller = movement; animator = modelAnimator; leftArm = armL; rightArm = armR; leftLeg = legL; rightLeg = legR; health = GetComponent<PlayerHealth>(); CacheParameters(); }

    private void Awake()
    {
        if (controller == null) controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
        CacheParameters();
    }

    private void LateUpdate()
    {
        if (controller == null) return;
        if (animator != null)
        {
            var grounded = controller.IsGrounded;
            if (hasSpeed) animator.SetFloat("Speed", controller.PlanarSpeed);
            if (hasGrounded) animator.SetBool("IsGrounded", grounded);
            if (hasSprinting) animator.SetBool("IsSprinting", controller.PlanarSpeed > 4.5f);
            if (health != null && hasDeath) animator.SetBool("IsDead", health.IsDead);
            if (wasGrounded && !grounded)
            {
                if (hasJump) animator.SetTrigger("Jump");
                AudioManager.Instance?.PlayJump();
            }
            else if (!wasGrounded && grounded) AudioManager.Instance?.PlayLanding();
            if (grounded && controller.PlanarSpeed > .2f)
            {
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0f)
                {
                    var runningFast = controller.PlanarSpeed > 4.5f;
                    AudioManager.Instance?.PlayFootstep(runningFast);
                    footstepTimer = runningFast ? .34f : .48f;
                }
            }
            wasGrounded = grounded;
            return;
        }
        var moving = controller.PlanarSpeed > 0.15f;
        var sprinting = moving && controller.PlanarSpeed > 4.5f;
        var gaitRate = sprinting ? 12f : 8f;
        gaitTime += Time.deltaTime * (moving ? gaitRate : 2f);
        if (controller.IsGrounded && moving)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                AudioManager.Instance?.PlayFootstep(sprinting);
                footstepTimer = sprinting ? .34f : .48f;
            }
        }
        var swing = moving ? Mathf.Sin(gaitTime) * swingAngle * (sprinting ? 1.25f : 1f) : 0f;
        SetSwing(leftLeg, swing);
        SetSwing(rightLeg, -swing);
        SetSwing(leftArm, -swing * 0.75f);
        SetSwing(rightArm, swing * 0.75f);
    }
    private void CacheParameters()
    {
        hasSpeed = hasGrounded = hasSprinting = hasJump = hasDeath = false;
        if (animator == null) return;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == "Speed") hasSpeed = true;
            else if (parameter.name == "IsGrounded") hasGrounded = true;
            else if (parameter.name == "IsSprinting") hasSprinting = true;
            else if (parameter.name == "Jump") hasJump = true;
            else if (parameter.name == "IsDead") hasDeath = true;
        }
    }
    private static void SetSwing(Transform limb, float angle)
    {
        if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }
}
