using UnityEngine;

public class CombatSpawner : MonoBehaviour
{
    public float initialSpawnDelay = 1f;
    public float spawnInterval = 60f;
    public float minSpawnDistance = 5f;
    public float maxSpawnDistance = 8f;
    public int enemiesPerWave = 1;
    public Sprite enemyPlaceholderSprite;

    private Transform playerTarget;
    private float spawnTimer;
    private int nextEnemyTypeIndex;

    static Sprite generatedEnemySprite;

    void Awake()
    {
        spawnTimer = initialSpawnDelay;
    }

    void Start()
    {
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();

        if (player != null)
        {
            playerTarget = player.transform;
        }
    }

    void Update()
    {
        if (playerTarget == null)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();

            if (player != null)
            {
                playerTarget = player.transform;
            }

            return;
        }

        spawnTimer -= Time.deltaTime;

        if (spawnTimer > 0f)
        {
            return;
        }

        SpawnWave();
        spawnTimer = spawnInterval;
    }

    void SpawnWave()
    {
        for (int i = 0; i < enemiesPerWave; i++)
        {
            SpawnEnemy(GetNextEnemyType());
        }
    }

    EnemyType GetNextEnemyType()
    {
        EnemyType enemyType = (EnemyType)(nextEnemyTypeIndex % 3);
        nextEnemyTypeIndex++;
        return enemyType;
    }

    void SpawnEnemy(EnemyType enemyType)
    {
        if (playerTarget == null)
        {
            return;
        }

        Vector2 spawnDirection = Random.insideUnitCircle.normalized;

        if (spawnDirection == Vector2.zero)
        {
            spawnDirection = Vector2.right;
        }

        float spawnDistance = Random.Range(minSpawnDistance, maxSpawnDistance);
        Vector2 spawnPosition = (Vector2)playerTarget.position + (spawnDirection * spawnDistance);

        GameObject enemyObject = new GameObject(enemyType + "Enemy");
        enemyObject.transform.position = spawnPosition;

        SpriteRenderer enemyRenderer = enemyObject.AddComponent<SpriteRenderer>();
        bool hasCustomSprite = enemyPlaceholderSprite != null;
        enemyRenderer.sprite = hasCustomSprite ? enemyPlaceholderSprite : GetOrCreateEnemySprite();
        enemyRenderer.sortingOrder = 4;

        Rigidbody2D enemyRb = enemyObject.AddComponent<Rigidbody2D>();
        enemyRb.gravityScale = 0f;
        enemyRb.freezeRotation = true;

        CircleCollider2D enemyCollider = enemyObject.AddComponent<CircleCollider2D>();
        CombatEnemy enemy = enemyObject.AddComponent<CombatEnemy>();

        switch (enemyType)
        {
            case EnemyType.Scout:
                enemyObject.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                enemyRenderer.color = hasCustomSprite ? Color.white : new Color(0.92f, 0.22f, 0.22f, 1f);
                enemy.maxHealth = 2;
                enemy.moveSpeed = 2.6f;
                enemy.contactDamage = 1f;
                enemy.knockbackForce = 5.2f;
                enemyCollider.radius = 0.42f;
                break;

            case EnemyType.Brute:
                enemyObject.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                enemyRenderer.color = hasCustomSprite ? Color.white : new Color(0.95f, 0.68f, 0.18f, 1f);
                enemy.maxHealth = 5;
                enemy.moveSpeed = 1.2f;
                enemy.contactDamage = 2f;
                enemy.knockbackForce = 3.4f;
                enemyCollider.radius = 0.6f;
                break;

            default:
                enemyObject.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
                enemyRenderer.color = hasCustomSprite ? Color.white : new Color(0.2f, 0.75f, 0.95f, 1f);
                enemy.maxHealth = 3;
                enemy.moveSpeed = 1.9f;
                enemy.contactDamage = 1f;
                enemy.knockbackForce = 4.2f;
                enemyCollider.radius = 0.5f;
                break;
        }
    }

    Sprite GetOrCreateEnemySprite()
    {
        if (generatedEnemySprite != null)
        {
            return generatedEnemySprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedEnemySprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedEnemySprite;
    }

    enum EnemyType
    {
        Scout,
        Hunter,
        Brute
    }
}
