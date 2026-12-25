using UnityEngine;

/// <summary>A one-use trigger pickup. It stays in the world when the player's health is full.</summary>
[RequireComponent(typeof(Collider))]
public class MedicalKit : MonoBehaviour
{
    [SerializeField, Min(1)] private int healingAmount = 25;
    private bool consumed;

    public int HealingAmount => healingAmount;
    public bool IsConsumed => consumed;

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
