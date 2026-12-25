using UnityEngine;

/// <summary>A one-use trigger pickup. It stays in the world when the player's health is full.</summary>
[RequireComponent(typeof(Collider))]
public class MedicalKit : MonoBehaviour
{
    [SerializeField, Min(1)] private int healingAmount = 25;
    private bool consumed;
    private Transform visualIndicator;
    private Vector3 visualIndicatorBasePosition;
    private float visualTime;

    public int HealingAmount => healingAmount;
    public bool IsConsumed => consumed;
    public void ConfigureHealingAmount(int amount) => healingAmount = Mathf.Max(1, amount);

    private void Awake()
    {
        visualIndicator = transform.Find("Phase7 Pickup Indicator");
        if (visualIndicator != null) visualIndicatorBasePosition = visualIndicator.localPosition;
    }

    private void Update()
    {
        if (visualIndicator == null || consumed) return;
        visualTime += Time.deltaTime;
        var position = visualIndicatorBasePosition;
        position.y += Mathf.Sin(visualTime * 1.7f) * .12f;
        visualIndicator.localPosition = position;
        visualIndicator.Rotate(0f, 28f * Time.deltaTime, 0f, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed || !other.CompareTag("Player")) return;
        var health = other.GetComponent<PlayerHealth>();
        if (health == null) health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.CurrentHealth >= health.MaximumHealth) return;

        // Heal returns the actual points restored, so a full-health pickup is never consumed.
        var restored = health.Heal(healingAmount);
        if (restored <= 0) return;
        if (GameManager.Instance != null) GameManager.Instance.NotifyMedicalRecovery(restored);
        consumed = true;
        Debug.Log("MEDICAL_KIT_COLLECTED restored=" + restored + " remainingHealth=" + health.CurrentHealth);
        Destroy(gameObject);
    }

#if UNITY_EDITOR
    public bool CollectForEditorTest(PlayerHealth health)
    {
        if (consumed || health == null || health.CurrentHealth >= health.MaximumHealth) return false;
        var restored = health.Heal(healingAmount);
        if (restored <= 0) return false;
        consumed = true;
        Destroy(gameObject);
        return true;
    }
#endif
}
