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
    private bool hasSpeed, hasAttacking;

    public void Configure(ZombieController ai, Animator modelAnimator, Transform armL, Transform armR, Transform legL, Transform legR)
    { controller = ai; animator = modelAnimator; leftArm = armL; rightArm = armR; leftLeg = legL; rightLeg = legR; CacheParameters(); }

    private void Awake()
    {
        if (controller == null) controller = GetComponent<ZombieController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        CacheParameters();
    }

    private void LateUpdate()
    {
        if (controller == null) return;
        if (animator != null)
        {
            var currentState = controller.State;
            if (hasSpeed) animator.SetFloat("Speed", currentState == ZombieState.Chasing ? 1f : 0f);
            if (hasAttacking) animator.SetBool("Attacking", currentState == ZombieState.Attacking);
            return;
        }
        animationTime += Time.deltaTime;
        var state = controller.State;
        var shuffle = state == ZombieState.Chasing ? Mathf.Sin(animationTime * 7f) * 24f : Mathf.Sin(animationTime * 1.8f) * 3f;
        var attack = state == ZombieState.Attacking ? Mathf.Sin(animationTime * 11f) * 18f : 0f;
        SetX(leftLeg, shuffle);
        SetX(rightLeg, -shuffle);
        SetX(leftArm, -shuffle - attack);
        SetX(rightArm, shuffle - attack - (state == ZombieState.Attacking ? 45f : 0f));
    }

    private void CacheParameters()
    {
        hasSpeed = hasAttacking = false;
        if (animator == null) return;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float) hasSpeed = true;
            else if (parameter.name == "Attacking" && parameter.type == AnimatorControllerParameterType.Bool) hasAttacking = true;
        }
    }
    private static void SetX(Transform limb, float angle) { if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, 0f); }
}
