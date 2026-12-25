using UnityEngine;

/// <summary>Locks or unlocks the existing evacuation gate and reports valid player entry.</summary>
public class EscapeGate : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Renderer gateIndicator;
    [SerializeField] private Color lockedColor = new Color(0.75f, 0.18f, 0.08f);
    [SerializeField] private Color unlockedColor = new Color(0.2f, 0.8f, 0.26f);
    [SerializeField] private Transform gateArm;
    [SerializeField] private bool isLocked = true;

    public bool IsLocked => isLocked;

    public void Configure(GameManager manager, Renderer indicator, Transform arm)
    {
        gameManager = manager;
        gateIndicator = indicator;
        gateArm = arm;
        SetLocked(true);
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
        if (gateIndicator != null)
        {
            var block = new MaterialPropertyBlock();
            gateIndicator.GetPropertyBlock(block);
            var color = locked ? lockedColor : unlockedColor;
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            gateIndicator.SetPropertyBlock(block);
        }
        if (gateArm != null) gateArm.localRotation = Quaternion.Euler(0f, 0f, locked ? -12f : -72f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || isLocked) return;
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.TryEscape();
    }

#if UNITY_EDITOR
    public bool TryEscapeForEditorTest() => gameManager != null && !isLocked && gameManager.TryEscape();
#endif
}
