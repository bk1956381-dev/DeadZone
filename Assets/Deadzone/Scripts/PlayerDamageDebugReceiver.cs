using UnityEngine;

/// <summary>Phase 4 test receiver. It logs hits but does not implement player health.</summary>
public class PlayerDamageDebugReceiver : MonoBehaviour, IDamageReceiver
{
    public int TotalDamageReceived { get; private set; }

    public void ReceiveDamage(int amount, GameObject source)
    {
        TotalDamageReceived += amount;
        Debug.Log("PHASE4_TEST_DAMAGE_RECEIVED amount=" + amount + " total=" + TotalDamageReceived + " source=" + (source != null ? source.name : "Unknown"));
    }
}