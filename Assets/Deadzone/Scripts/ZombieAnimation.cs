using UnityEngine;

/// <summary>Replaceable procedural idle, shuffle and attack pose for the temporary zombie model.</summary>
public class ZombieAnimation : MonoBehaviour
{
    [SerializeField] private ZombieController controller;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;
    private float animationTime;

    public void Configure(ZombieController ai, Animator modelAnimator, Transform armL, Transform armR, Transform legL, Transform legR)
    { controller = ai; animator = modelAnimator; leftArm = armL; rightArm = armR; leftLeg = legL; rightLeg = legR; }

    private void LateUpdate()
    {
        if (controller == null) return;
        animationTime += Time.deltaTime;
        var state = controller.State;
        var shuffle = state == ZombieState.Chasing ? Mathf.Sin(animationTime * 7f) * 24f : Mathf.Sin(animationTime * 1.8f) * 3f;
        var attack = state == ZombieState.Attacking ? Mathf.Sin(animationTime * 11f) * 18f : 0f;
        SetX(leftLeg, shuffle);
        SetX(rightLeg, -shuffle);
        SetX(leftArm, -shuffle - attack);
        SetX(rightArm, shuffle - attack - (state == ZombieState.Attacking ? 45f : 0f));
        if (animator != null)
        {
            SetFloatIfPresent("Speed", state == ZombieState.Chasing ? 1f : 0f);
            SetBoolIfPresent("Attacking", state == ZombieState.Attacking);
        }
    }

    private void SetFloatIfPresent(string parameterName, float value)
    {
        foreach (var parameter in animator.parameters)
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Float) { animator.SetFloat(parameterName, value); return; }
    }
    private void SetBoolIfPresent(string parameterName, bool value)
    {
        foreach (var parameter in animator.parameters)
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Bool) { animator.SetBool(parameterName, value); return; }
    }
    private static void SetX(Transform limb, float angle) { if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, 0f); }
}