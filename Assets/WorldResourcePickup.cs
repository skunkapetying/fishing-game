using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WorldResourcePickup : MonoBehaviour
{
    public WorldResourceType resourceType;
    public int amount = 1;
    public string interactPrompt;
    public Sprite assignedSprite;
    public Color tintColor = Color.white;

    static Sprite generatedSprite;

    void Awake()
    {
        Collider2D pickupCollider = GetComponent<Collider2D>();
        pickupCollider.isTrigger = true;
        ApplyDefaultPrompt();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        FishingController fishingController = other.GetComponent<FishingController>();

        if (fishingController == null)
        {
            return;
        }

        fishingController.SetNearbyResourcePickup(this);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        FishingController fishingController = other.GetComponent<FishingController>();

        if (fishingController == null)
        {
            return;
        }

        fishingController.ClearNearbyResourcePickup(this);
    }

    public void Configure(WorldResourceType type, Vector2 scale, Sprite customSprite, Color customColor)
    {
        resourceType = type;
        ApplyDefaultPrompt();
        transform.localScale = new Vector3(scale.x, scale.y, 1f);
        assignedSprite = customSprite;
        tintColor = customColor;

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite = assignedSprite != null ? assignedSprite : GetOrCreateSprite();
        spriteRenderer.color = assignedSprite != null ? Color.white : tintColor;
        spriteRenderer.sortingOrder = 1;

        if (type == WorldResourceType.Twig)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
        }
    }

    public bool TryCollect(FishingController fishingController)
    {
        if (fishingController == null || !fishingController.TryAddResourceToInventory(resourceType, amount))
        {
            return false;
        }

        Destroy(gameObject);
        return true;
    }

    void ApplyDefaultPrompt()
    {
        interactPrompt = $"Press E to Pick {resourceType}";
    }

    Sprite GetOrCreateSprite()
    {
        if (generatedSprite != null)
        {
            return generatedSprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedSprite;
    }
}
