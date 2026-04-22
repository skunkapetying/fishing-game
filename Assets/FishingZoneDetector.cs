using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FishingZoneDetector : MonoBehaviour
{
    public float waterDetectionPadding = 0.2f;

    public bool isNearWater;

    private Collider2D bodyCollider;
    private Collider2D currentWaterCollider;

    void Awake()
    {
        bodyCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        RefreshNearbyWater();
    }

    public Vector2 GetDirectionToWater(Vector2 fromPosition)
    {
        if (currentWaterCollider == null)
        {
            return Vector2.zero;
        }

        Vector2 closestPoint = currentWaterCollider.ClosestPoint(fromPosition);
        Vector2 direction = closestPoint - fromPosition;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return Vector2.zero;
        }

        return direction.normalized;
    }

    void RefreshNearbyWater()
    {
        if (bodyCollider == null)
        {
            isNearWater = false;
            currentWaterCollider = null;
            return;
        }

        Vector2 boxCenter = bodyCollider.bounds.center;
        Vector2 boxSize = bodyCollider.bounds.size + Vector3.one * (waterDetectionPadding * 2f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        Collider2D closestWater = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit == bodyCollider || !hit.CompareTag("Water"))
            {
                continue;
            }

            float distance = Vector2.Distance(boxCenter, hit.ClosestPoint(boxCenter));

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestWater = hit;
            }
        }

        currentWaterCollider = closestWater;
        isNearWater = currentWaterCollider != null;
    }
}
