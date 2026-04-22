using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinimapController : MonoBehaviour
{
    public float mapRange = 18f;
    public Vector2 mapSize = new Vector2(360f, 360f);
    public Vector2 mapScreenOffset = new Vector2(-24f, -24f);

    private FishingController fishingController;
    private RectTransform mapPanelRect;
    private RectTransform mapContentRect;
    private Image playerBlip;
    private readonly List<Image> resourceBlips = new List<Image>();

    static Sprite generatedSquareSprite;
    static Sprite generatedCircleSprite;

    void Start()
    {
        fishingController = GetComponent<FishingController>();
        CreateMinimapUi();
    }

    void LateUpdate()
    {
        if (mapPanelRect == null)
        {
            if (fishingController == null)
            {
                fishingController = GetComponent<FishingController>();
            }

            CreateMinimapUi();
            return;
        }

        UpdateMinimapBlips();
    }

    void CreateMinimapUi()
    {
        if (fishingController == null || fishingController.statusText == null)
        {
            return;
        }

        Canvas canvas = fishingController.statusText.canvas;

        if (canvas == null)
        {
            return;
        }

        GameObject panelObject = new GameObject("MinimapPanel");
        panelObject.transform.SetParent(canvas.transform, false);

        mapPanelRect = panelObject.AddComponent<RectTransform>();
        mapPanelRect.anchorMin = new Vector2(1f, 1f);
        mapPanelRect.anchorMax = new Vector2(1f, 1f);
        mapPanelRect.pivot = new Vector2(1f, 1f);
        mapPanelRect.anchoredPosition = mapScreenOffset;
        mapPanelRect.sizeDelta = mapSize;

        GameObject frameObject = new GameObject("Frame");
        frameObject.transform.SetParent(panelObject.transform, false);

        RectTransform frameRect = frameObject.AddComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = new Vector2(0f, -6f);
        frameRect.sizeDelta = mapSize;

        Image frameImage = frameObject.AddComponent<Image>();
        frameImage.sprite = GetOrCreateCircleSprite();
        frameImage.color = new Color(0.8f, 0.78f, 0.6f, 0.88f);

        GameObject clipObject = new GameObject("Clip");
        clipObject.transform.SetParent(frameObject.transform, false);

        mapContentRect = clipObject.AddComponent<RectTransform>();
        mapContentRect.anchorMin = new Vector2(0.5f, 0.5f);
        mapContentRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapContentRect.pivot = new Vector2(0.5f, 0.5f);
        mapContentRect.anchoredPosition = Vector2.zero;
        mapContentRect.sizeDelta = mapSize - new Vector2(14f, 14f);

        Image clipImage = clipObject.AddComponent<Image>();
        clipImage.sprite = GetOrCreateCircleSprite();
        clipImage.color = new Color(0.05f, 0.09f, 0.11f, 0.84f);

        Mask clipMask = clipObject.AddComponent<Mask>();
        clipMask.showMaskGraphic = true;

        GameObject titleObject = new GameObject("Title");
        titleObject.transform.SetParent(panelObject.transform, false);

        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -6f);
        titleRect.sizeDelta = new Vector2(120f, 20f);

        TMP_Text titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Minimap";
        titleText.fontSize = 16f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.85f, 1f);

        playerBlip = CreateBlip(mapContentRect, "PlayerBlip", new Color(0.94f, 0.83f, 0.24f, 1f), new Vector2(8f, 8f));
        playerBlip.rectTransform.anchoredPosition = Vector2.zero;
    }

    void UpdateMinimapBlips()
    {
        List<MinimapEntry> entries = GatherEntries();
        EnsureBlipPool(entries.Count);

        for (int i = 0; i < resourceBlips.Count; i++)
        {
            if (i >= entries.Count)
            {
                resourceBlips[i].gameObject.SetActive(false);
                continue;
            }

            MinimapEntry entry = entries[i];
            Image blip = resourceBlips[i];
            blip.gameObject.SetActive(true);
            blip.color = entry.color;
            blip.rectTransform.sizeDelta = entry.size;
            blip.rectTransform.anchoredPosition = WorldOffsetToMap(entry.worldPosition - (Vector2)transform.position);
        }

        if (playerBlip != null)
        {
            playerBlip.rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    List<MinimapEntry> GatherEntries()
    {
        List<MinimapEntry> entries = new List<MinimapEntry>();
        WorldResourcePickup[] resourcePickups = FindObjectsByType<WorldResourcePickup>(FindObjectsSortMode.None);

        foreach (WorldResourcePickup pickup in resourcePickups)
        {
            if (pickup == null)
            {
                continue;
            }

            Vector2 offset = (Vector2)pickup.transform.position - (Vector2)transform.position;

            if (offset.sqrMagnitude > mapRange * mapRange)
            {
                continue;
            }

            entries.Add(new MinimapEntry
            {
                worldPosition = pickup.transform.position,
                color = pickup.resourceType == WorldResourceType.Rock
                    ? new Color(0.72f, 0.74f, 0.78f, 1f)
                    : new Color(0.64f, 0.44f, 0.24f, 1f),
                size = pickup.resourceType == WorldResourceType.Rock
                    ? new Vector2(6f, 6f)
                    : new Vector2(5f, 5f)
            });
        }

        DroppedCraftedItemPickup[] droppedItems = FindObjectsByType<DroppedCraftedItemPickup>(FindObjectsSortMode.None);

        foreach (DroppedCraftedItemPickup droppedItem in droppedItems)
        {
            if (droppedItem == null)
            {
                continue;
            }

            Vector2 offset = (Vector2)droppedItem.transform.position - (Vector2)transform.position;

            if (offset.sqrMagnitude > mapRange * mapRange)
            {
                continue;
            }

            entries.Add(new MinimapEntry
            {
                worldPosition = droppedItem.transform.position,
                color = new Color(0.96f, 0.96f, 0.96f, 1f),
                size = new Vector2(7f, 7f)
            });
        }

        CraftingBench[] craftingBenches = FindObjectsByType<CraftingBench>(FindObjectsSortMode.None);

        foreach (CraftingBench craftingBench in craftingBenches)
        {
            if (craftingBench == null)
            {
                continue;
            }

            Vector2 offset = (Vector2)craftingBench.transform.position - (Vector2)transform.position;

            if (offset.sqrMagnitude > mapRange * mapRange)
            {
                continue;
            }

            entries.Add(new MinimapEntry
            {
                worldPosition = craftingBench.transform.position,
                color = new Color(0.43f, 0.86f, 0.47f, 1f),
                size = new Vector2(8f, 8f)
            });
        }

        Collider2D[] colliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);

        foreach (Collider2D collider2D in colliders)
        {
            if (collider2D == null || !collider2D.CompareTag("Water"))
            {
                continue;
            }

            Vector2 closestPoint = collider2D.ClosestPoint(transform.position);
            Vector2 offset = closestPoint - (Vector2)transform.position;

            if (offset.sqrMagnitude > mapRange * mapRange)
            {
                continue;
            }

            entries.Add(new MinimapEntry
            {
                worldPosition = closestPoint,
                color = new Color(0.25f, 0.56f, 0.92f, 1f),
                size = new Vector2(6f, 6f)
            });
        }

        return entries;
    }

    void EnsureBlipPool(int requiredCount)
    {
        if (mapContentRect == null)
        {
            return;
        }

        while (resourceBlips.Count < requiredCount)
        {
            resourceBlips.Add(CreateBlip(mapContentRect, $"ResourceBlip{resourceBlips.Count + 1}", Color.white, new Vector2(6f, 6f)));
        }
    }

    Image CreateBlip(Transform parent, string objectName, Color color, Vector2 size)
    {
        GameObject blipObject = new GameObject(objectName);
        blipObject.transform.SetParent(parent, false);

        RectTransform blipRect = blipObject.AddComponent<RectTransform>();
        blipRect.anchorMin = new Vector2(0.5f, 0.5f);
        blipRect.anchorMax = new Vector2(0.5f, 0.5f);
        blipRect.pivot = new Vector2(0.5f, 0.5f);
        blipRect.sizeDelta = size;

        Image blipImage = blipObject.AddComponent<Image>();
        blipImage.sprite = GetOrCreateSquareSprite();
        blipImage.color = color;
        return blipImage;
    }

    Vector2 WorldOffsetToMap(Vector2 worldOffset)
    {
        float normalizedX = Mathf.Clamp(worldOffset.x / mapRange, -1f, 1f);
        float normalizedY = Mathf.Clamp(worldOffset.y / mapRange, -1f, 1f);

        return new Vector2(
            normalizedX * (mapSize.x * 0.45f),
            normalizedY * (mapSize.y * 0.45f)
        );
    }

    Sprite GetOrCreateSquareSprite()
    {
        if (generatedSquareSprite != null)
        {
            return generatedSquareSprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedSquareSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedSquareSprite;
    }

    Sprite GetOrCreateCircleSprite()
    {
        if (generatedCircleSprite != null)
        {
            return generatedCircleSprite;
        }

        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = distance <= radius ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        generatedCircleSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedCircleSprite;
    }

    struct MinimapEntry
    {
        public Vector2 worldPosition;
        public Color color;
        public Vector2 size;
    }
}
