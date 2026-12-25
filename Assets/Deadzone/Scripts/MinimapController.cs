using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A small north-up UI map for the player's objectives and nearby threats.</summary>
public class MinimapController : MonoBehaviour
{
    [SerializeField, Min(20f)] private float mapRange = 100f;
    [SerializeField, Min(.05f)] private float refreshInterval = .2f;
    [SerializeField] private RectTransform mapPanel;

    private readonly Dictionary<Transform, Text> icons = new Dictionary<Transform, Text>();
    private Transform player;
    private EscapeGate gate;
    private SpawnManager spawner;
    private GameManager manager;
    private Text playerIcon;
    private Text statusLabel;
    private float refreshTimer;
    private float markerScanTimer;
    private Font font;
    public bool IsReady => mapPanel != null && playerIcon != null;
    public int TrackedIconCount => icons.Count;

    private void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildMapIfNeeded();
        ResolveSceneReferences();
        AttachWorldMarkers();
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        markerScanTimer -= Time.unscaledDeltaTime;
        if (markerScanTimer <= 0f)
        {
            markerScanTimer = 1f;
            ResolveSceneReferences();
            AttachWorldMarkers();
        }
        if (refreshTimer > 0f) return;
        refreshTimer = refreshInterval;
        UpdateMap();
    }

    public void Configure(Transform playerTransform, EscapeGate escapeGate, SpawnManager spawnManager)
    {
        player = playerTransform;
        gate = escapeGate;
        spawner = spawnManager;
        manager = GameManager.Instance;
    }

    private void BuildMapIfNeeded()
    {
        if (mapPanel == null)
        {
            var existing = transform.Find("Minimap Panel") as RectTransform;
            if (existing != null) mapPanel = existing;
        }
        if (mapPanel != null) return;

        var panelObject = new GameObject("Minimap Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panelObject.transform.SetParent(transform, false);
        mapPanel = panelObject.GetComponent<RectTransform>();
        mapPanel.anchorMin = new Vector2(1f, 1f);
        mapPanel.anchorMax = new Vector2(1f, 1f);
        mapPanel.pivot = new Vector2(1f, 1f);
        mapPanel.anchoredPosition = new Vector2(-28f, -38f);
        mapPanel.sizeDelta = new Vector2(178f, 178f);
        panelObject.GetComponent<Image>().color = new Color(.035f, .07f, .075f, .88f);
        var outline = panelObject.GetComponent<Outline>();
        outline.effectColor = new Color(.75f, .73f, .6f, .85f);
        outline.effectDistance = new Vector2(2f, -2f);

        statusLabel = CreateLabel(mapPanel, "Map Status", "TOWN  •  SUPPLIES 0/5", 11, TextAnchor.MiddleCenter);
        var statusRect = (RectTransform)statusLabel.transform;
        statusRect.anchorMin = new Vector2(0f, 1f);
        statusRect.anchorMax = new Vector2(1f, 1f);
        statusRect.pivot = new Vector2(.5f, 1f);
        statusRect.anchoredPosition = new Vector2(0f, -5f);
        statusRect.sizeDelta = new Vector2(-8f, 18f);
        statusLabel.color = new Color(.91f, .9f, .78f);

        playerIcon = CreateLabel(mapPanel, "Map Player", "▲", 21, TextAnchor.MiddleCenter);
        var playerRect = (RectTransform)playerIcon.transform;
        playerRect.anchorMin = playerRect.anchorMax = new Vector2(.5f, .5f);
        playerRect.pivot = new Vector2(.5f, .5f);
        playerRect.sizeDelta = new Vector2(24f, 24f);
        playerRect.anchoredPosition = Vector2.zero;
        playerIcon.color = new Color(1f, .85f, .32f);

        var legend = CreateLabel(mapPanel, "Map Legend", "SUPPLY  •  KIT  +  ZOMBIE  •  EXIT", 9, TextAnchor.MiddleCenter);
        var legendRect = (RectTransform)legend.transform;
        legendRect.anchorMin = new Vector2(0f, 0f);
        legendRect.anchorMax = new Vector2(1f, 0f);
        legendRect.pivot = new Vector2(.5f, 0f);
        legendRect.anchoredPosition = new Vector2(0f, 4f);
        legendRect.sizeDelta = new Vector2(-6f, 16f);
        legend.color = new Color(.79f, .82f, .78f);
    }

    private Text CreateLabel(Transform parent, string labelName, string value, int size, TextAnchor alignment)
    {
        var item = new GameObject(labelName, typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        var text = item.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(8, size - 4);
        text.resizeTextMaxSize = size;
        return text;
    }

    private void ResolveSceneReferences()
    {
        if (manager == null) manager = GameManager.Instance;
        if (player == null)
        {
            var health = FindAnyObjectByType<PlayerHealth>();
            if (health != null) player = health.transform;
        }
        if (gate == null) gate = FindAnyObjectByType<EscapeGate>();
        if (spawner == null) spawner = FindAnyObjectByType<SpawnManager>();
    }

    private void AttachWorldMarkers()
    {
        foreach (var supply in FindObjectsByType<SupplyCollectible>(FindObjectsInactive.Include))
            if (supply != null) EnsureWorldMarker(supply.gameObject, MissionWorldMarker.MarkerKind.Supply);
        foreach (var kit in FindObjectsByType<MedicalKit>(FindObjectsInactive.Include))
            if (kit != null) EnsureWorldMarker(kit.gameObject, MissionWorldMarker.MarkerKind.MedicalKit);
        if (gate != null) EnsureWorldMarker(gate.gameObject, MissionWorldMarker.MarkerKind.Gate);
    }

    private void EnsureWorldMarker(GameObject target, MissionWorldMarker.MarkerKind kind)
    {
        var marker = target.GetComponent<MissionWorldMarker>();
        if (marker == null) marker = target.AddComponent<MissionWorldMarker>();
        marker.Configure(kind, player);
    }

    private void UpdateMap()
    {
        if (player == null || mapPanel == null) return;
        var playerRect = (RectTransform)playerIcon.transform;
        playerRect.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(player.forward.x, player.forward.z) * Mathf.Rad2Deg);

        var supplies = FindObjectsByType<SupplyCollectible>(FindObjectsInactive.Include);
        foreach (var supply in supplies)
            if (supply != null) UpdateIcon(supply.transform, supply.gameObject.activeInHierarchy, "●", new Color(1f, .69f, .1f), false);

        var kits = FindObjectsByType<MedicalKit>(FindObjectsInactive.Include);
        foreach (var kit in kits)
            if (kit != null) UpdateIcon(kit.transform, kit.gameObject.activeInHierarchy, "+", Color.white, true);

        if (gate != null)
        {
            var locked = gate.IsLocked;
            UpdateIcon(gate.transform, true, locked ? "L" : "E", locked ? new Color(1f, .35f, .2f) : new Color(.3f, 1f, .48f), false);
        }

        if (spawner != null)
            foreach (var zombie in spawner.ActiveZombies)
                if (zombie != null) UpdateIcon(zombie.transform, true, "●", new Color(1f, .24f, .2f), false, 48f);

        var stale = new List<Transform>();
        foreach (var pair in icons)
            if (pair.Key == null) stale.Add(pair.Key);
        foreach (var item in stale) icons.Remove(item);

        if (statusLabel != null && manager != null)
            statusLabel.text = "TOWN  •  SUPPLIES " + manager.SuppliesCollected + "/" + manager.RequiredSupplies;
    }

    private void UpdateIcon(Transform target, bool active, string symbol, Color color, bool outlined, float range = -1f)
    {
        if (!icons.TryGetValue(target, out var icon))
        {
            icon = CreateLabel(mapPanel, target.name + " Map Icon", symbol, outlined ? 15 : 12, TextAnchor.MiddleCenter);
            var rect = (RectTransform)icon.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(19f, 19f);
            icons[target] = icon;
            if (outlined)
            {
                var outline = icon.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.88f, .11f, .12f, .95f);
                outline.effectDistance = new Vector2(1f, -1f);
            }
        }
        var delta = target.position - player.position;
        var distance = new Vector2(delta.x, delta.z).magnitude;
        icon.gameObject.SetActive(active && distance <= (range > 0f ? range : mapRange));
        if (!icon.gameObject.activeSelf) return;
        icon.text = symbol;
        icon.color = color;
        ((RectTransform)icon.transform).anchoredPosition = new Vector2(delta.x, delta.z) * (64f / mapRange);
    }
}
