using System.Collections.Generic;
using UnityEngine;

public class WorldResourceSpawner : MonoBehaviour
{
    public int rockCount = 20;
    public int twigCount = 20;
    public Sprite rockSprite;
    public Sprite twigSprite;
    public Color rockTint = new Color(0.55f, 0.58f, 0.62f, 1f);
    public Color twigTint = new Color(0.53f, 0.33f, 0.16f, 1f);
    public bool spawnNearPlayer = true;
    public float playerSpawnRadius = 16f;
    public float edgePadding = 1.5f;
    public float minSpacing = 1.4f;
    public float avoidWaterRadius = 0.8f;
    public int maxPlacementAttempts = 800;
    public bool spawnOnStart = true;
    public bool clearExistingChildren = true;

    private readonly List<Vector2> placedPositions = new List<Vector2>();
    private Transform spawnedResourceRoot;

    void Start()
    {
        if (!spawnOnStart)
        {
            return;
        }

        SpawnResources();
    }

    [ContextMenu("Spawn Resources")]
    public void SpawnResources()
    {
        Bounds areaBounds = GetSpawnBounds();

        if (areaBounds.size == Vector3.zero)
        {
            Debug.LogWarning($"No spawn bounds found for {name}. Add a SpriteRenderer or Collider2D to define the grass area.");
            return;
        }

        placedPositions.Clear();
        EnsureSpawnRoot();

        if (clearExistingChildren)
        {
            ClearExistingResourceChildren();
        }

        SpawnResourceBatch(WorldResourceType.Rock, rockCount, areaBounds);
        SpawnResourceBatch(WorldResourceType.Twig, twigCount, areaBounds);
    }

    Bounds GetSpawnBounds()
    {
        Collider2D areaCollider = GetComponent<Collider2D>();

        if (areaCollider != null)
        {
            return areaCollider.bounds;
        }

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            return spriteRenderer.bounds;
        }

        return new Bounds(transform.position, Vector3.zero);
    }

    void SpawnResourceBatch(WorldResourceType resourceType, int amount, Bounds areaBounds)
    {
        int spawned = 0;
        int attempts = 0;

        while (spawned < amount && attempts < maxPlacementAttempts)
        {
            attempts++;
            Vector2 spawnPosition = GetRandomPoint(areaBounds);

            if (!IsValidSpawnPosition(spawnPosition))
            {
                continue;
            }

            CreateResource(resourceType, spawnPosition);
            placedPositions.Add(spawnPosition);
            spawned++;
        }

        if (spawned < amount)
        {
            Debug.LogWarning($"Only spawned {spawned}/{amount} {resourceType} objects on {name}. Try lowering counts or spacing.");
        }
    }

    Vector2 GetRandomPoint(Bounds areaBounds)
    {
        float minX = areaBounds.min.x + edgePadding;
        float maxX = areaBounds.max.x - edgePadding;
        float minY = areaBounds.min.y + edgePadding;
        float maxY = areaBounds.max.y - edgePadding;

        if (spawnNearPlayer)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();

            if (player != null)
            {
                Vector2 playerPosition = player.transform.position;
                minX = Mathf.Max(minX, playerPosition.x - playerSpawnRadius);
                maxX = Mathf.Min(maxX, playerPosition.x + playerSpawnRadius);
                minY = Mathf.Max(minY, playerPosition.y - playerSpawnRadius);
                maxY = Mathf.Min(maxY, playerPosition.y + playerSpawnRadius);
            }
        }

        if (minX >= maxX || minY >= maxY)
        {
            return areaBounds.center;
        }

        return new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );
    }

    bool IsValidSpawnPosition(Vector2 position)
    {
        for (int i = 0; i < placedPositions.Count; i++)
        {
            if (Vector2.Distance(position, placedPositions[i]) < minSpacing)
            {
                return false;
            }
        }

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(position, avoidWaterRadius);

        foreach (Collider2D overlap in overlaps)
        {
            if (overlap != null && overlap.CompareTag("Water"))
            {
                return false;
            }
        }

        return true;
    }

    void CreateResource(WorldResourceType resourceType, Vector2 position)
    {
        GameObject resourceObject = new GameObject(resourceType.ToString());
        EnsureSpawnRoot();
        resourceObject.transform.SetParent(spawnedResourceRoot, false);
        resourceObject.transform.position = position;

        SpriteRenderer spriteRenderer = resourceObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 1;

        CircleCollider2D pickupCollider = resourceObject.AddComponent<CircleCollider2D>();
        pickupCollider.radius = 0.75f;

        WorldResourcePickup pickup = resourceObject.AddComponent<WorldResourcePickup>();
        pickup.Configure(
            resourceType,
            GetResourceScale(resourceType),
            GetResourceSprite(resourceType),
            GetResourceColor(resourceType)
        );
    }

    Sprite GetResourceSprite(WorldResourceType resourceType)
    {
        return resourceType == WorldResourceType.Rock ? rockSprite : twigSprite;
    }

    Color GetResourceColor(WorldResourceType resourceType)
    {
        return resourceType == WorldResourceType.Rock ? rockTint : twigTint;
    }

    Vector2 GetResourceScale(WorldResourceType resourceType)
    {
        if (resourceType == WorldResourceType.Rock)
        {
            float size = Random.Range(0.45f, 0.9f);
            return new Vector2(size, size);
        }

        float length = Random.Range(0.5f, 0.85f);
        float width = Random.Range(0.14f, 0.22f);
        return new Vector2(length, width);
    }

    void ClearExistingResourceChildren()
    {
        EnsureSpawnRoot();
        List<GameObject> childrenToRemove = new List<GameObject>();

        for (int i = 0; i < spawnedResourceRoot.childCount; i++)
        {
            Transform child = spawnedResourceRoot.GetChild(i);

            if (child.GetComponent<WorldResourcePickup>() != null)
            {
                childrenToRemove.Add(child.gameObject);
            }
        }

        foreach (GameObject child in childrenToRemove)
        {
            if (Application.isPlaying)
            {
                Destroy(child);
            }
            else
            {
                DestroyImmediate(child);
            }
        }
    }

    void EnsureSpawnRoot()
    {
        if (spawnedResourceRoot != null)
        {
            return;
        }

        Transform existingRoot = transform.Find("SpawnedResources");

        if (existingRoot != null)
        {
            spawnedResourceRoot = existingRoot;
        }
        else
        {
            GameObject rootObject = new GameObject("SpawnedResources");
            spawnedResourceRoot = rootObject.transform;
            spawnedResourceRoot.SetParent(null, true);
        }

        spawnedResourceRoot.position = Vector3.zero;
        spawnedResourceRoot.rotation = Quaternion.identity;
        spawnedResourceRoot.localScale = Vector3.one;
    }
}
