using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float waterCollisionInset = 0.75f;
    public float waterEscapePadding = 0.02f;
    public float currentMoveMultiplier { get; private set; } = 1f;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private Vector2 input;
    private float movementLockTimer;
    private Transform visualRoot;

    public Vector2 LastMoveDirection { get; private set; } = Vector2.down;

    void Awake()
    {
        gameObject.tag = "Player";
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        CreateVisualRoot();

        if (GetComponent<CombatController>() == null)
        {
            gameObject.AddComponent<CombatController>();
        }

        if (GetComponent<MinimapController>() == null)
        {
            gameObject.AddComponent<MinimapController>();
        }
    }

    void Update()
    {
        if (movementLockTimer > 0f)
        {
            movementLockTimer -= Time.deltaTime;
            input = Vector2.zero;
            return;
        }

        Vector2 moveInput = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) moveInput.y += 1;
        if (Keyboard.current.sKey.isPressed) moveInput.y -= 1;
        if (Keyboard.current.aKey.isPressed) moveInput.x -= 1;
        if (Keyboard.current.dKey.isPressed) moveInput.x += 1;

        if (moveInput == Vector2.zero)
        {
            if (Keyboard.current.upArrowKey.isPressed) moveInput.y += 1;
            if (Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1;
            if (Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1;
            if (Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1;
        }

        input = moveInput.normalized;

        if (input != Vector2.zero)
        {
            LastMoveDirection = input;
        }
    }

    void FixedUpdate()
    {
        ResolveWaterOverlap();

        Vector2 desiredVelocity = input * moveSpeed * currentMoveMultiplier;

        if (desiredVelocity == Vector2.zero)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 resolvedVelocity = Vector2.zero;
        Vector2 xVelocity = new Vector2(desiredVelocity.x, 0f);
        Vector2 yVelocity = new Vector2(0f, desiredVelocity.y);

        if (!WouldHitWater(xVelocity))
        {
            resolvedVelocity.x = desiredVelocity.x;
        }

        if (!WouldHitWater(yVelocity))
        {
            resolvedVelocity.y = desiredVelocity.y;
        }

        rb.linearVelocity = resolvedVelocity;
    }

    public void SetMoveMultiplier(float multiplier)
    {
        currentMoveMultiplier = Mathf.Max(0f, multiplier);
    }

    public void StopMovementForSeconds(float duration)
    {
        movementLockTimer = Mathf.Max(0f, duration);
        input = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
    }

    public void SetVisualOffset(Vector2 offset)
    {
        if (visualRoot == null)
        {
            return;
        }

        visualRoot.localPosition = offset;
    }

    public void ResetVisualOffset()
    {
        SetVisualOffset(Vector2.zero);
    }

    void CreateVisualRoot()
    {
        SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
        Transform existingVisual = transform.Find("PlayerVisual");

        if (existingVisual != null && existingVisual.GetComponent<SpriteRenderer>() != null)
        {
            visualRoot = existingVisual;

            if (rootRenderer != null)
            {
                rootRenderer.enabled = false;
            }

            return;
        }

        if (rootRenderer == null)
        {
            return;
        }

        GameObject visualObject = new GameObject("PlayerVisual");
        visualObject.transform.SetParent(transform, false);
        visualRoot = visualObject.transform;

        SpriteRenderer visualRenderer = visualObject.AddComponent<SpriteRenderer>();
        visualRenderer.sprite = rootRenderer.sprite;
        visualRenderer.color = rootRenderer.color;
        visualRenderer.flipX = rootRenderer.flipX;
        visualRenderer.flipY = rootRenderer.flipY;
        visualRenderer.sortingLayerID = rootRenderer.sortingLayerID;
        visualRenderer.sortingOrder = rootRenderer.sortingOrder;
        visualRenderer.material = rootRenderer.sharedMaterial;

        rootRenderer.enabled = false;
    }

    bool WouldHitWater(Vector2 velocity)
    {
        if (bodyCollider == null || velocity == Vector2.zero)
        {
            return false;
        }

        Vector2 nextCenter = (Vector2)bodyCollider.bounds.center + (velocity * Time.fixedDeltaTime);
        Vector2 overlapSize = bodyCollider.bounds.size * waterCollisionInset;

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            nextCenter,
            overlapSize,
            0f
        );

        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit == bodyCollider)
            {
                continue;
            }

            if (hit.CompareTag("Water"))
            {
                return true;
            }
        }

        return false;
    }

    void ResolveWaterOverlap()
    {
        if (bodyCollider == null)
        {
            return;
        }

        Collider2D[] overlaps = Physics2D.OverlapBoxAll(
            bodyCollider.bounds.center,
            bodyCollider.bounds.size * waterCollisionInset,
            0f
        );

        Vector2 totalCorrection = Vector2.zero;

        foreach (Collider2D overlap in overlaps)
        {
            if (overlap == null || overlap == bodyCollider || !overlap.CompareTag("Water"))
            {
                continue;
            }

            Bounds playerBounds = bodyCollider.bounds;
            Bounds waterBounds = overlap.bounds;

            if (!playerBounds.Intersects(waterBounds))
            {
                continue;
            }

            Vector2 pushLeft = new Vector2((waterBounds.min.x - playerBounds.max.x) - waterEscapePadding, 0f);
            Vector2 pushRight = new Vector2((waterBounds.max.x - playerBounds.min.x) + waterEscapePadding, 0f);
            Vector2 pushDown = new Vector2(0f, (waterBounds.min.y - playerBounds.max.y) - waterEscapePadding);
            Vector2 pushUp = new Vector2(0f, (waterBounds.max.y - playerBounds.min.y) + waterEscapePadding);

            Vector2 bestCorrection = pushLeft;

            if (Mathf.Abs(pushRight.x) < Mathf.Abs(bestCorrection.x))
            {
                bestCorrection = pushRight;
            }

            if (Mathf.Abs(pushDown.y) < Mathf.Abs(bestCorrection.x == 0f ? bestCorrection.y : bestCorrection.x))
            {
                bestCorrection = pushDown;
            }

            if (Mathf.Abs(pushUp.y) < Mathf.Abs(bestCorrection.x == 0f ? bestCorrection.y : bestCorrection.x))
            {
                bestCorrection = pushUp;
            }

            totalCorrection += bestCorrection;
        }

        if (totalCorrection != Vector2.zero)
        {
            rb.position += totalCorrection;
            rb.linearVelocity = Vector2.zero;
        }
    }
}
