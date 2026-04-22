using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class PebbleProjectile : MonoBehaviour
{
    private Vector2 moveDirection = Vector2.right;
    private float moveSpeed = 7f;
    private float lifetime = 1.5f;
    private int damage = 1;
    private float elapsedLifetime;

    public void Configure(Vector2 direction, float speed, float maxLifetime, int projectileDamage)
    {
        moveDirection = direction == Vector2.zero ? Vector2.right : direction.normalized;
        moveSpeed = speed;
        lifetime = maxLifetime;
        damage = projectileDamage;
    }

    void Awake()
    {
        CircleCollider2D projectileCollider = GetComponent<CircleCollider2D>();
        projectileCollider.isTrigger = true;
    }

    void Update()
    {
        transform.position += (Vector3)(moveDirection * moveSpeed * Time.deltaTime);

        elapsedLifetime += Time.deltaTime;

        if (elapsedLifetime >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
        {
            return;
        }

        CombatEnemy enemy = other.GetComponent<CombatEnemy>();

        if (enemy == null)
        {
            return;
        }

        enemy.TakeDamage(damage, moveDirection);
        Destroy(gameObject);
    }
}
