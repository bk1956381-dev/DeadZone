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
    [SerializeField] private int initialZombieCount = 3;
    [SerializeField] private int maximumActiveZombies = 6;
    [SerializeField] private float spawnInterval = 8f;
    [SerializeField] private float minimumPlayerDistance = 12f;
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
    public IReadOnlyList<GameObject> ActiveZombies => activeZombies;

    public void Configure(GameObject prefab, Transform target, Transform[] points)
    {
        zombiePrefab = prefab;
        player = target;
        spawnPoints = points;
    }

    public void SetZombieVariations(GameObject[] variations)
    {
        zombieVariations = variations;
        if (zombieVariations != null && zombieVariations.Length > 0) zombiePrefab = zombieVariations[0];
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
        Debug.Log("PHASE4_INITIAL_SPAWN requested=" + targetCount + " spawned=" + created + " active=" + ActiveCount);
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
        spawnTimer = spawnInterval;
    }

    private void Update()
    {
        RemoveDestroyedZombies();
        if (!spawningEnabled || activeZombies.Count >= maximumActiveZombies) return;
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            TrySpawnRandomPoint();
            spawnTimer = spawnInterval;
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
        if (marker == null || zombiePrefab == null || player == null || activeZombies.Count >= maximumActiveZombies) return false;
        if (Vector3.Distance(marker.position, player.position) < minimumPlayerDistance) return false;
        if (IsTooCloseToZombie(marker.position)) return false;
        if (!NavMesh.SamplePosition(marker.position, out var hit, navMeshSampleRadius, NavMesh.AllAreas)) return false;
        if (Vector3.Distance(hit.position, player.position) < minimumPlayerDistance) return false;

        var spawnPrefab = zombieVariations != null && zombieVariations.Length > 0
            ? zombieVariations[Random.Range(0, zombieVariations.Length)]
            : zombiePrefab;
        var zombie = Instantiate(spawnPrefab, hit.position, marker.rotation, transform);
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
        Debug.Log("PHASE4_ZOMBIE_SPAWNED name=" + zombie.name + " point=" + marker.name + " active=" + activeZombies.Count);
        return true;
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
