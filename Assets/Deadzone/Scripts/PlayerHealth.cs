using System;
using UnityEngine;

/// <summary>Stores player health and sends damage/healing changes to listeners such as the HUD.</summary>
public class PlayerHealth : MonoBehaviour, IDamageReceiver
{
    [SerializeField, Min(1)] private int maximumHealth = 100;
    [SerializeField, Min(0)] private int currentHealth = 100;

    public int MaximumHealth => maximumHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0;
    public event Action<int, int> HealthChanged;
    public event Action PlayerDied;

    private void Awake()
    {
        maximumHealth = Mathf.Max(1, maximumHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0, maximumHealth);
    }

    public void TakeDamage(int amount, GameObject source = null)
    {
        if (amount <= 0 || IsDead) return;
        currentHealth = Mathf.Clamp(currentHealth - amount, 0, maximumHealth);
        AudioManager.Instance?.PlayPlayerDamage();
        HealthChanged?.Invoke(currentHealth, maximumHealth);
        Debug.Log("PLAYER_HEALTH_DAMAGE amount=" + amount + " health=" + currentHealth + "/" + maximumHealth + " source=" + (source != null ? source.name : "Unknown"));
        if (IsDead) PlayerDied?.Invoke();
    }

    public int Heal(int amount)
    {
        if (amount <= 0 || IsDead) return 0;
        var previousHealth = currentHealth;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maximumHealth);
        var restored = currentHealth - previousHealth;
        if (restored > 0) { HealthChanged?.Invoke(currentHealth, maximumHealth); AudioManager.Instance?.PlayHealing(); }
        return restored;
    }

    public void ReceiveDamage(int amount, GameObject source) => TakeDamage(amount, source);

#if UNITY_EDITOR
    public void SetHealthForEditorTest(int value)
    {
        currentHealth = Mathf.Clamp(value, 0, maximumHealth);
        HealthChanged?.Invoke(currentHealth, maximumHealth);
    }
#endif
}
