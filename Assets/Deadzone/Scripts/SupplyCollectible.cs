using UnityEngine;

/// <summary>A one-use supply crate that awards points through the active GameManager.</summary>
[RequireComponent(typeof(Collider))]
public class SupplyCollectible : MonoBehaviour
{
    [SerializeField, Min(0)] private int pointsAwarded = 100;
    private bool collected;
    private float spinSpeed = 24f;
    private Transform visualIndicator;
    private Vector3 visualIndicatorBasePosition;
    private float visualTime;

    public bool IsCollected => collected;
    public int PointsAwarded => pointsAwarded;
    public void ConfigurePointsAwarded(int points) => pointsAwarded = Mathf.Max(0, points);

    private void Awake()
    {
        visualIndicator = transform.Find("Phase7 Pickup Indicator");
        if (visualIndicator != null) visualIndicatorBasePosition = visualIndicator.localPosition;
    }

    private void Update()
    {
        if (collected) return;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        if (visualIndicator == null) return;
        visualTime += Time.deltaTime;
        var position = visualIndicatorBasePosition;
        position.y += Mathf.Sin(visualTime * 1.7f) * .12f;
        visualIndicator.localPosition = position;
        visualIndicator.Rotate(0f, 28f * Time.deltaTime, 0f, Space.Self);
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
