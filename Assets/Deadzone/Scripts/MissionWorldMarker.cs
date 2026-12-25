using UnityEngine;

/// <summary>Displays a short billboard label and distance above a mission pickup or exit.</summary>
public class MissionWorldMarker : MonoBehaviour
{
    public enum MarkerKind { Supply, MedicalKit, Gate }

    [SerializeField] private MarkerKind kind;
    [SerializeField] private Transform player;
    [SerializeField, Min(0f)] private float visibleDistance = 70f;
    private TextMesh label;
    private Renderer labelRenderer;
    private EscapeGate gate;
    private float refreshTimer;
    public MarkerKind Kind => kind;
    public bool HasVisibleLabel => label != null && labelRenderer != null;

    public void Configure(MarkerKind markerKind, Transform playerTransform)
    {
        kind = markerKind;
        if (playerTransform != null) player = playerTransform;
        if (kind == MarkerKind.Gate) gate = GetComponent<EscapeGate>();
        if (label != null) RefreshLabel();
    }

    private void Awake()
    {
        gate = kind == MarkerKind.Gate ? GetComponent<EscapeGate>() : null;
        CreateLabelIfNeeded();
    }

    private void Update()
    {
        if (player == null)
        {
            var health = FindAnyObjectByType<PlayerHealth>();
            if (health != null) player = health.transform;
        }
        var camera = Camera.main;
        if (label == null || player == null || camera == null) return;
        var distance = Vector3.Distance(player.position, transform.position);
        labelRenderer.enabled = gameObject.activeInHierarchy && distance <= visibleDistance;
        if (!labelRenderer.enabled) return;
        label.transform.position = transform.position + Vector3.up * (kind == MarkerKind.Gate ? 5.2f : 2.15f);
        label.transform.rotation = Quaternion.LookRotation(label.transform.position - camera.transform.position);
        refreshTimer -= Time.deltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = .3f;
        RefreshLabel(distance);
    }

    private void CreateLabelIfNeeded()
    {
        if (label != null) return;
        var existing = transform.Find("Mission World Marker");
        var marker = existing != null ? existing.gameObject : new GameObject("Mission World Marker");
        if (existing == null) marker.transform.SetParent(transform, false);
        label = marker.GetComponent<TextMesh>();
        if (label == null) label = marker.AddComponent<TextMesh>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 64;
        label.characterSize = kind == MarkerKind.Gate ? .11f : .075f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontStyle = FontStyle.Bold;
        labelRenderer = marker.GetComponent<MeshRenderer>();
        if (labelRenderer != null) labelRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RefreshLabel();
    }

    private void RefreshLabel(float distance = -1f)
    {
        if (label == null) return;
        if (distance < 0f && player != null) distance = Vector3.Distance(player.position, transform.position);
        var meters = Mathf.RoundToInt(Mathf.Max(0f, distance));
        if (kind == MarkerKind.Supply)
        {
            label.text = "SUPPLY  " + meters + " m";
            label.color = new Color(1f, .73f, .13f);
        }
        else if (kind == MarkerKind.MedicalKit)
        {
            label.text = "MED KIT  " + meters + " m";
            label.color = Color.white;
        }
        else
        {
            gate = gate != null ? gate : GetComponent<EscapeGate>();
            var locked = gate == null || gate.IsLocked;
            var manager = GameManager.Instance;
            label.text = locked
                ? "EVACUATION  LOCKED " + (manager != null ? manager.SuppliesCollected : 0) + "/" + (manager != null ? manager.RequiredSupplies : 5)
                : "EXIT  OPEN  " + meters + " m";
            label.color = locked ? new Color(1f, .4f, .25f) : new Color(.25f, 1f, .48f);
        }
    }
}
