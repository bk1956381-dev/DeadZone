using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Spawns a capped group of zombies at well-spaced, sampled NavMesh markers.</summary>/// <remarks>Uses one lightweight timer rather than a coroutine for the recurring spawn.</remarks>
public class SpawnManager : MonoBehaviour
{
    [SerializeField] private GameObject zombiePrefab;
    [SerializeField] private GameObject[] zombieVariations;
    [SerializeField] private Transform player;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private int initialZombieCount = 5;
    [SerializeField] private int maximumActiveZombies = 10;
    [SerializeField] private float spawnInterval = 24f;
    [SerializeField] private float minimumPlayerDistance = 8.5f;
    [SerializeField] private float minimumZombieSpacing = 5.5f;
    [SerializeField] private float navMeshSampleRadius = 3f;
    [SerializeField] private float zombieMoveSpeed = 2.8f;
    [SerializeField] private float detectionRadius = 15f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackCooldown = 1.5f;

    private readonly List<GameObject> activeZombies = new List<GameObject>();
    private float spawnTimer;
    private bool spawningEnabled = true;
    private int failedSpawnWarnings;

    public int ActiveCount { get { RemoveDestroyedZombies(); return activeZombies.Count; } }
    public int MaximumActiveZombies => maximumActiveZombies;
    public float SpawnInterval => spawnInterval;
    public int InitialZombieCount => initialZombieCount;
    public float MinimumPlayerDistance => minimumPlayerDistance;
    public GameObject ZombiePrefab => zombiePrefab;
    public GameObject[] ZombieVariations => zombieVariations;
    public Transform[] SpawnPoints => spawnPoints;
    public IReadOnlyList<GameObject> ActiveZombies => activeZombies;

    private void Awake() => SanitizeZombiePrefabs();

    public void Configure(GameObject prefab, Transform target, Transform[] points)
    {
        zombiePrefab = prefab;
        player = target;
        spawnPoints = points;
    }

    public void SetZombieVariations(GameObject[] variations)
    {
        var valid = new List<GameObject>();
        if (variations != null)
            foreach (var prefab in variations)
                if (prefab != null && !valid.Contains(prefab)) valid.Add(prefab);
        zombieVariations = valid.ToArray();
        if (zombieVariations != null && zombieVariations.Length > 0) zombiePrefab = zombieVariations[0];
    }

    private void SanitizeZombiePrefabs()
    {
        if (zombieVariations == null || zombieVariations.Length == 0) return;
        var valid = new List<GameObject>();
        foreach (var prefab in zombieVariations)
            if (prefab != null && !valid.Contains(prefab)) valid.Add(prefab);
        zombieVariations = valid.ToArray();
        if (zombiePrefab == null && zombieVariations.Length > 0) zombiePrefab = zombieVariations[0];
    }

    /// <summary>Restores the intended, visible Phase 7 start without changing the six-zombie cap.</summary>
    public void ConfigureForPlayableStart(GameObject[] variations, Transform target, Transform[] points)
    {
        SetZombieVariations(variations);
        player = target;
        spawnPoints = points;
        initialZombieCount = 5;
        maximumActiveZombies = 10;
        minimumPlayerDistance = 8.5f;
        spawnInterval = 24f;
    }

    public void SetSpawningEnabled(bool enabled) => spawningEnabled = enabled;

#if UNITY_EDITOR
    public void SetMaximumForEditorTest(int value) => maximumActiveZombies = Mathf.Max(0, value);
    public void SpawnInitialGroupForEditorTest() => SpawnInitialGroup();
#endif

    public void SpawnInitialGroup()
    {
        RemoveDestroyedZombies();
        var targetCount = Mathf.Min(initialZombieCount, maximumActiveZombies);
        var created = 0;
        var attemptedPoints = new HashSet<int>();
        while (created < targetCount && attemptedPoints.Count < (spawnPoints != null ? spawnPoints.Length : 0) && activeZombies.Count < maximumActiveZombies)
        {
            var pointIndex = Random.Range(0, spawnPoints.Length);
            if (!attemptedPoints.Add(pointIndex)) continue;
            if (TrySpawnAt(spawnPoints[pointIndex])) created++;
        }
        if (created < targetCount) created += SpawnNearPlayer(targetCount - created);
        Debug.Log("PHASE4_INITIAL_SPAWN requested=" + targetCount + " spawned=" + created + " active=" + ActiveCount + " markers=" + (spawnPoints != null ? spawnPoints.Length : 0) + " max=" + maximumActiveZombies);
        if (created < targetCount)
            Debug.LogWarning("PHASE7_INITIAL_SPAWN_INCOMPLETE requested=" + targetCount + " spawned=" + created + "; check player/NavMesh placement and the zombie prefab reference.");
    }

    private void Start()
    {
        if (player == null)
        {
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }
        if (spawnPoints == null || spawnPoints.Length == 0) FindSpawnPoints();
        SpawnInitialGroup();
        spawnTimer = CurrentSpawnInterval();
    }

    private void Update()
    {
        RemoveDestroyedZombies();
        if (!spawningEnabled || activeZombies.Count >= maximumActiveZombies) return;
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            TrySpawnRandomPoint();
            spawnTimer = CurrentSpawnInterval();
        }
    }

    private bool TrySpawnRandomPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0 || zombiePrefab == null) return false;
        var start = Random.Range(0, spawnPoints.Length);
        for (var offset = 0; offset < spawnPoints.Length; offset++)
        {
            var point = spawnPoints[(start + offset) % spawnPoints.Length];
            if (TrySpawnAt(point)) return true;
        }
        if (failedSpawnWarnings < 3)
        {
            failedSpawnWarnings++;
            Debug.LogWarning("SpawnManager could not find a safe NavMesh spawn point. It will try again after the next interval.");
        }
        return false;
    }

    private bool TrySpawnAt(Transform marker)
    {
        return marker != null && TrySpawnAtPosition(marker.position, marker.rotation, marker.name);
    }

    private bool TrySpawnAtPosition(Vector3 position, Quaternion rotation, string sourceName)
    {
        if (zombiePrefab == null || player == null || activeZombies.Count >= maximumActiveZombies) return false;
        if (Vector3.Distance(position, player.position) < minimumPlayerDistance) return false;
        if (IsTooCloseToZombie(position)) return false;
        if (!NavMesh.SamplePosition(position, out var hit, navMeshSampleRadius, NavMesh.AllAreas)) return false;
        if (Vector3.Distance(hit.position, player.position) < minimumPlayerDistance) return false;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(player.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;

        var spawnPrefab = zombieVariations != null && zombieVariations.Length > 0
            ? zombieVariations[Random.Range(0, zombieVariations.Length)]
            : zombiePrefab;
        if (spawnPrefab == null) spawnPrefab = zombiePrefab;
        if (spawnPrefab == null) return false;
        var facePlayer = player.position - hit.position;
        facePlayer.y = 0f;
        var spawnRotation = facePlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facePlayer) : rotation;
        var zombie = Instantiate(spawnPrefab, hit.position, spawnRotation, transform);
        zombie.name = "Zombie_" + (activeZombies.Count + 1).ToString("00");
        var navAgent = zombie.GetComponent<NavMeshAgent>();
        if (navAgent == null || !navAgent.isOnNavMesh)
        {
            Debug.LogWarning(zombie.name + " spawn sample was not accepted by NavMeshAgent; spawn discarded.");
            Destroy(zombie);
            return false;
        }
        navAgent.speed = zombieMoveSpeed;
        navAgent.stoppingDistance = attackRange;
        navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        var controller = zombie.GetComponent<ZombieController>();
        controller.Configure(navAgent, zombieMoveSpeed, detectionRadius, attackRange, attackDamage, attackCooldown);
        controller.SetTarget(player);
        activeZombies.Add(zombie);
        Debug.Log("PHASE4_ZOMBIE_SPAWNED name=" + zombie.name + " point=" + sourceName + " distance=" + Vector3.Distance(hit.position, player.position).ToString("F1") + " active=" + activeZombies.Count);
        return true;
    }

    private float CurrentSpawnInterval()
    {
        var progress = 0f;
        var manager = GameManager.Instance;
        if (manager != null && manager.MissionDuration > 0f && manager.RemainingTime > 0f)
            progress = Mathf.Clamp01(1f - manager.RemainingTime / manager.MissionDuration);
        // The first reinforcement is slower; pressure rises gradually as the countdown advances.
        return Mathf.Lerp(spawnInterval, Mathf.Max(14f, spawnInterval * .68f), progress);
    }

    private int SpawnNearPlayer(int requested)
    {
        if (player == null || zombiePrefab == null || maximumActiveZombies <= activeZombies.Count) return 0;
        var created = 0;
        var ringRadius = minimumPlayerDistance + 1.25f;
        var angleOffset = Random.Range(0f, 360f);
        const int candidateCount = 16;
        for (var i = 0; i < candidateCount && created < requested && activeZombies.Count < maximumActiveZombies; i++)
        {
            var angle = (angleOffset + 360f * i / candidateCount) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            var desired = player.position + direction * ringRadius;
            if (!NavMesh.SamplePosition(desired, out var hit, navMeshSampleRadius + 1f, NavMesh.AllAreas)) continue;
            if (Vector3.Distance(hit.position, player.position) < minimumPlayerDistance) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            if (TrySpawnAtPosition(hit.position, Quaternion.identity, "near-player-fallback")) created++;
        }
        if (created > 0)
            Debug.Log("PHASE7_NEAR_START_ZOMBIES spawned=" + created + " radius=" + ringRadius.ToString("F1") + " maxActive=" + maximumActiveZombies);
        return created;
    }

    private bool IsTooCloseToZombie(Vector3 position)
    {
        foreach (var zombie in activeZombies)
            if (zombie != null && Vector3.Distance(position, zombie.transform.position) < minimumZombieSpacing) return true;
        return false;
    }

    private void FindSpawnPoints()
    {
        var markers = GameObject.FindGameObjectsWithTag("Untagged");
        var results = new List<Transform>();
        foreach (var item in markers)
            if (item.name.StartsWith("ZombieSpawnPoint_")) results.Add(item.transform);
        spawnPoints = results.ToArray();
    }

    private void RemoveDestroyedZombies()
    {
        for (var i = activeZombies.Count - 1; i >= 0; i--)
            if (activeZombies[i] == null) activeZombies.RemoveAt(i);
    }
}
