using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class DroppedCraftedItemPickup : MonoBehaviour
{
    public string itemName = "Crafted Item";
    public string interactPrompt = "Press E to Pick Item";
    public Sprite assignedSprite;
    public Color tintColor = new Color(0.92f, 0.92f, 0.92f, 1f);

    static Sprite generatedSprite;

    public void Configure(string craftedItemName, Sprite itemSprite = null)
    {
        itemName = craftedItemName;
        interactPrompt = $"Press E to Pick {itemName}";
        assignedSprite = itemSprite;

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = assignedSprite != null ? assignedSprite : GetOrCreateSprite();
        spriteRenderer.color = assignedSprite != null ? Color.white : tintColor;
        spriteRenderer.sortingOrder = 3;

        Collider2D pickupCollider = GetComponent<Collider2D>();
        pickupCollider.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        FishingController fishingController = other.GetComponent<FishingController>();

        if (fishingController == null)
        {
            return;
        }

        fishingController.SetNearbyDroppedCraftedItem(this);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        FishingController fishingController = other.GetComponent<FishingController>();

        if (fishingController == null)
        {
            return;
        }

        fishingController.ClearNearbyDroppedCraftedItem(this);
    }

    public bool TryCollect(FishingController fishingController)
    {
        if (fishingController == null || !fishingController.TryAddCraftedItemToInventory(itemName))
        {
            return false;
        }

        Destroy(gameObject);
        return true;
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
