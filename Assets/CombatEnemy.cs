using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class CombatEnemy : MonoBehaviour
{
    public int maxHealth = 3;
    public float moveSpeed = 1.8f;
    public float aggroRange = 6f;
    public float contactDamage = 1f;
    public float contactDamageCooldown = 1f;
    public float knockbackForce = 4.5f;
    public float knockbackDuration = 0.18f;
    public float hurtFlashDuration = 0.08f;
    public Color hurtFlashColor = new Color(1f, 0.2f, 0.2f, 1f);

    private int currentHealth;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform playerTarget;
    private float damageCooldownTimer;
    private float hurtFlashTimer;
    private float knockbackTimer;
    private Vector2 knockbackVelocity;
    private Color normalColor;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentHealth = maxHealth;
    }

    void Start()
    {
        currentHealth = maxHealth;

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();

        if (player != null)
        {
            playerTarget = player.transform;
        }
    }

    void Update()
    {
        if (damageCooldownTimer > 0f)
        {
            damageCooldownTimer -= Time.deltaTime;
        }

        if (hurtFlashTimer > 0f)
        {
            hurtFlashTimer -= Time.deltaTime;

            if (hurtFlashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = normalColor;
            }
        }
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = knockbackVelocity;
            knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, 12f * Time.fixedDeltaTime);
            return;
        }

        if (playerTarget == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 directionToPlayer = playerTarget.position - transform.position;

        if (directionToPlayer.magnitude > aggroRange)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = directionToPlayer.normalized * moveSpeed;

        if (directionToPlayer.magnitude <= 0.7f && damageCooldownTimer <= 0f)
        {
            CombatController combatController = playerTarget.GetComponent<CombatController>();

            if (combatController != null)
            {
                combatController.TakeDamage((int)contactDamage);
                damageCooldownTimer = contactDamageCooldown;
            }
        }
    }

    public void TakeDamage(int damage, Vector2 hitDirection)
    {
        currentHealth -= damage;

        if (spriteRenderer != null)
        {
            if (hurtFlashTimer <= 0f)
            {
                normalColor = spriteRenderer.color;
            }

            spriteRenderer.color = hurtFlashColor;
            hurtFlashTimer = hurtFlashDuration;
        }

        Vector2 direction = hitDirection == Vector2.zero ? Vector2.up : hitDirection.normalized;
        knockbackVelocity = direction * knockbackForce;
        knockbackTimer = knockbackDuration;

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
