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
    private float gaitTime;
    public void Configure(PlayerController movement, Animator modelAnimator, Transform armL, Transform armR, Transform legL, Transform legR)
    { controller = movement; animator = modelAnimator; leftArm = armL; rightArm = armR; leftLeg = legL; rightLeg = legR; }

    private void LateUpdate()
    {
        if (controller == null) return;
        var moving = controller.PlanarSpeed > 0.15f;
        var sprinting = moving && controller.PlanarSpeed > 4.5f;
        if (animator != null)
        {
            if (HasParameter("Speed")) animator.SetFloat("Speed", controller.PlanarSpeed);
            if (HasParameter("Grounded")) animator.SetBool("Grounded", controller.IsGrounded);
        }
        var gaitRate = sprinting ? 12f : 8f;
        gaitTime += Time.deltaTime * (moving ? gaitRate : 2f);
        var swing = moving ? Mathf.Sin(gaitTime) * swingAngle * (sprinting ? 1.25f : 1f) : 0f;
        SetSwing(leftLeg, swing);
        SetSwing(rightLeg, -swing);
        SetSwing(leftArm, -swing * 0.75f);
        SetSwing(rightArm, swing * 0.75f);
    }
    private bool HasParameter(string parameterName)
    {
        if (animator == null) return false;
        foreach (var parameter in animator.parameters) if (parameter.name == parameterName) return true;
        return false;
    }
    private static void SetSwing(Transform limb, float angle)
    {
        if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }
}