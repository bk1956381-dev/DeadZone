using UnityEngine;

/// <summary>Small damage callback for later health implementations.</summary>
public interface IDamageReceiver
{
    void ReceiveDamage(int amount, GameObject source);
}