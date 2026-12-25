using UnityEngine;

/// <summary>A one-use supply crate that awards points through the active GameManager.</summary>
[RequireComponent(typeof(Collider))]
public class SupplyCollectible : MonoBehaviour
{
    [SerializeField, Min(0)] private int pointsAwarded = 100;
    private bool collected;
    private float spinSpeed = 24f;

    public bool IsCollected => collected;
    public int PointsAwarded => pointsAwarded;

    private void Update()
    {
        if (!collected) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;
        var manager = GameManager.Instance;
        if (manager == null || !manager.CollectSupply(pointsAwarded)) return;
        collected = true;
        AudioManager.Instance?.PlaySupply();
        Debug.Log("SUPPLY_COLLECTED name=" + name + " total=" + manager.SuppliesCollected + "/" + manager.RequiredSupplies);
        Destroy(gameObject);
    }

#if UNITY_EDITOR
    public bool CollectForEditorTest()
    {
        if (collected || GameManager.Instance == null) return false;
        if (!GameManager.Instance.CollectSupply(pointsAwarded)) return false;
        collected = true;
        Destroy(gameObject);
        return true;
    }
#endif
}
