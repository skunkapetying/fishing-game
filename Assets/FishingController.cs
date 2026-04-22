using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class FishingController : MonoBehaviour
{
    public TMP_Text statusText;
    public bool enableMarketArea = true;
    public int inventoryCapacity = 10;
    public int resourceStackLimit = 20;
    public float commonBiteWindowMultiplier = 1.2f;
    public float uncommonBiteWindowMultiplier = 1f;
    public float rareBiteWindowMultiplier = 0.75f;
    public Vector2 sellSpotOffset = new Vector2(-3f, 1.5f);
    public Vector2 sellSpotScale = new Vector2(0.8f, 0.8f);
    public float sellInteractDistance = 1.2f;
    public float castFreezeDuration = 0.18f;
    public float castCooldownDuration = 0.5f;
    public float biteDelay = 2f;
    public float biteWindow = 1.5f;
    public float fishingMoveMultiplier = 0.1f;
    public int recentCatchLimit = 3;
    public float fishOnShakeDistance = 0.08f;
    public float fishOnShakeSpeed = 18f;
    public Vector2 bobberOffset = new Vector2(1.2f, 0f);
    public Vector2 bobberScale = new Vector2(0.2f, 0.2f);
    public Color bobberColor = Color.red;
    public Color lineColor = new Color(0.95f, 0.95f, 0.95f, 1f);
    public float lineWidth = 0.04f;
    public Color sellSpotColor = new Color(0.55f, 0.32f, 0.12f, 1f);
    public FishData[] availableFish =
    {
        new FishData
        {
            fishName = "Bluegill",
            sellValue = 8,
            rarity = FishRarity.Common,
            preferredHook = HookType.Simple
        },
        new FishData
        {
            fishName = "Perch",
            sellValue = 11,
            rarity = FishRarity.Uncommon,
            preferredHook = HookType.Simple
        },
        new FishData
        {
            fishName = "Bass",
            sellValue = 16,
            rarity = FishRarity.Rare,
            preferredHook = HookType.Barbed
        }
    };

    private FishingZoneDetector zoneDetector;
    private bool isFishing;
    private bool fishBiting;
    private bool showingTemporaryMessage;
    private Coroutine clearMessageCoroutine;
    private int totalFishCaught;
    private int totalCoins;
    private readonly List<string> recentCatches = new List<string>();
    private readonly List<FishData> inventoryFish = new List<FishData>();
    private readonly List<string> inventoryItems = new List<string>();
    private readonly List<WorldResourceStack> inventoryResources = new List<WorldResourceStack>();
    private readonly List<TMP_Text> inventorySlotTexts = new List<TMP_Text>();
    private readonly List<Image> hookSlotImages = new List<Image>();
    private readonly List<TMP_Text> hookSlotTexts = new List<TMP_Text>();
    private GameObject bobberVisual;
    private LineRenderer fishingLine;
    private GameObject sellSpotVisual;
    private TextMeshPro overheadPromptText;
    private PlayerMovement playerMovement;
    private Vector2 currentCastDirection = Vector2.right;
    private Vector2 bobberBasePosition;
    private float castCooldownTimer;
    private Coroutine fishOnShakeCoroutine;
    private Vector2 sellSpotPosition;
    private HookType selectedHook = HookType.Simple;
    private FishData currentHookedFish;
    private WorldResourcePickup nearbyResourcePickup;
    private DroppedCraftedItemPickup nearbyDroppedCraftedItem;

    static Sprite generatedBobberSprite;

    void Awake()
    {
        zoneDetector = GetComponent<FishingZoneDetector>();
        playerMovement = GetComponent<PlayerMovement>();
        if (GetComponent<PlayerCraftingMenu>() == null)
        {
            gameObject.AddComponent<PlayerCraftingMenu>();
        }
        CreateBobberVisual();
        CreateFishingLineVisual();
    }

    void Start()
    {
        LoadSessionState();
        PositionStatusTextTopLeft();
        CreateInventoryUI();
        CreateHookUI();
        RefreshInventoryUI();
        RefreshHookUI();
        if (enableMarketArea)
        {
            CreateSellSpotVisual();
        }
        CreateOverheadPrompt();
    }

    void Update()
    {
        if (zoneDetector == null || statusText == null) return;

        if (castCooldownTimer > 0f)
        {
            castCooldownTimer -= Time.deltaTime;
        }

        if (showingTemporaryMessage)
        {
            HideOverheadPrompt();
            return;
        }

        if (!isFishing && Keyboard.current.qKey.wasPressedThisFrame)
        {
            CycleHook();
        }

        if (!isFishing)
        {
            if (nearbyDroppedCraftedItem != null)
            {
                ApplyFishingMovementState(false);
                ShowOverheadPrompt(nearbyDroppedCraftedItem.interactPrompt);
                SetStatus("Crafted Item Nearby");

                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    if (nearbyDroppedCraftedItem.TryCollect(this))
                    {
                        nearbyDroppedCraftedItem = null;
                        SetStatus("Picked up crafted item");
                    }
                    else
                    {
                        SetStatus("Bag Full");
                    }
                }
            }
            else if (nearbyResourcePickup != null)
            {
                ApplyFishingMovementState(false);
                ShowOverheadPrompt(nearbyResourcePickup.interactPrompt);
                SetStatus("Foraging");

                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    WorldResourceType pickedResourceType = nearbyResourcePickup.resourceType;

                    if (nearbyResourcePickup.TryCollect(this))
                    {
                        nearbyResourcePickup = null;
                        SetStatus($"Picked up {pickedResourceType}");
                    }
                    else
                    {
                        SetStatus("Bag Full");
                    }
                }
            }
            else if (enableMarketArea && IsNearSellSpot())
            {
                ApplyFishingMovementState(false);

                if (inventoryFish.Count > 0)
                {
                    ShowOverheadPrompt($"Press E to Sell\n${GetInventorySellValue()}");
                    SetStatus("At Fish Market");

                    if (Keyboard.current.eKey.wasPressedThisFrame)
                    {
                        SellInventory();
                    }
                }
                else
                {
                    ShowOverheadPrompt("Bag Empty");
                    SetStatus("At Fish Market");
                }
            }
            else if (zoneDetector.isNearWater)
            {
                if (castCooldownTimer > 0f)
                {
                    HideOverheadPrompt();
                    SetStatus("Reeling in...");
                    return;
                }

                ShowOverheadPrompt("Press E to Fish");
                SetStatus("At Shore");

                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    currentCastDirection = GetCastDirection();
                    ApplyFishingMovementState(true);
                    StartCoroutine(FishingRoutine());
                }
            }
            else
            {
                ApplyFishingMovementState(false);
                HideOverheadPrompt();
                SetStatus("Ready");
            }

            return;
        }

        if (fishBiting)
        {
            ShowOverheadPrompt("Fish On!\nPress E!");
            SetStatus("Fish On!");

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                fishBiting = false;
                isFishing = false;
                FishData caughtFish = currentHookedFish ?? GetRandomFish();
                currentHookedFish = null;

                if (TryAddFishToInventory(caughtFish))
                {
                    totalFishCaught++;
                    AddRecentCatch(caughtFish.fishName);
                    ShowTemporaryStatus($"Caught: {caughtFish.fishName}");
                }
                else
                {
                    ShowTemporaryStatus("Inventory Full");
                }
            }
        }
        else
        {
            HideOverheadPrompt();
            SetStatus("Waiting for a bite...");
        }
    }

    void LateUpdate()
    {
        UpdateFishingLineVisual();
    }

    IEnumerator FishingRoutine()
    {
        isFishing = true;
        fishBiting = false;
        currentHookedFish = null;
        playerMovement?.StopMovementForSeconds(castFreezeDuration);
        ShowBobber();

        yield return new WaitForSeconds(biteDelay);

        currentHookedFish = GetRandomFish();
        fishBiting = true;
        StartFishOnShake();
        StartCoroutine(BiteWindowRoutine());
    }

    IEnumerator BiteWindowRoutine()
    {
        float activeBiteWindow = GetActiveBiteWindow();
        yield return new WaitForSeconds(activeBiteWindow);

        if (!fishBiting)
        {
            yield break;
        }

        fishBiting = false;
        isFishing = false;
        currentHookedFish = null;
        StopFishOnShake();
        ApplyFishingMovementState(false);
        HideBobber();
        ShowTemporaryStatus("Missed it!");
    }

    IEnumerator ClearTemporaryMessage()
    {
        yield return new WaitForSeconds(2f);
        showingTemporaryMessage = false;
        clearMessageCoroutine = null;
    }

    FishData GetRandomFish()
    {
        if (availableFish == null || availableFish.Length == 0)
        {
            return new FishData
            {
                fishName = "Bluegill",
                sellValue = 8,
                rarity = FishRarity.Common,
                preferredHook = HookType.Simple
            };
        }

        float totalWeight = 0f;
        List<float> fishWeights = new List<float>(availableFish.Length);

        for (int i = 0; i < availableFish.Length; i++)
        {
            FishData fish = availableFish[i];
            float weight = GetFishWeight(fish);
            fishWeights.Add(weight);
            totalWeight += weight;
        }

        if (totalWeight <= 0f)
        {
            return availableFish[0];
        }

        float roll = Random.Range(0f, totalWeight);

        for (int i = 0; i < availableFish.Length; i++)
        {
            roll -= fishWeights[i];

            if (roll <= 0f)
            {
                return availableFish[i];
            }
        }

        return availableFish[availableFish.Length - 1];
    }

    void ShowTemporaryStatus(string message)
    {
        showingTemporaryMessage = true;
        castCooldownTimer = castCooldownDuration;
        StopFishOnShake();
        ApplyFishingMovementState(false);
        HideBobber();
        SetStatus(message);

        if (clearMessageCoroutine != null)
        {
            StopCoroutine(clearMessageCoroutine);
        }

        clearMessageCoroutine = StartCoroutine(ClearTemporaryMessage());
    }

    void SetStatus(string message)
    {
        string recentCatchesText = recentCatches.Count > 0
            ? string.Join(", ", recentCatches)
            : "None";

        statusText.text =
            $"{message}\nCoins: {totalCoins}\nFish Caught: {totalFishCaught}\nRocks: {GetResourceCount(WorldResourceType.Rock)}  Twigs: {GetResourceCount(WorldResourceType.Twig)}\nRecent: {recentCatchesText}";
    }

    void AddRecentCatch(string fishName)
    {
        recentCatches.Insert(0, fishName);

        if (recentCatches.Count > recentCatchLimit)
        {
            recentCatches.RemoveAt(recentCatches.Count - 1);
        }

        SaveSessionState();
    }

    bool TryAddFishToInventory(FishData fish)
    {
        if (fish == null || GetUsedInventorySlots() >= inventoryCapacity)
        {
            return false;
        }

        inventoryFish.Add(GameSession.CloneFish(fish));
        RefreshInventoryUI();
        SaveSessionState();
        return true;
    }

    void SellInventory()
    {
        int sellValue = GetInventorySellValue();

        if (sellValue <= 0)
        {
            ShowTemporaryStatus("Bag Empty");
            return;
        }

        totalCoins += sellValue;
        inventoryFish.Clear();
        RefreshInventoryUI();
        SaveSessionState();
        ShowTemporaryStatus($"Sold Fish for ${sellValue}");
    }

    int GetInventorySellValue()
    {
        int totalValue = 0;

        foreach (FishData fish in inventoryFish)
        {
            if (fish != null)
            {
                totalValue += Mathf.Max(0, fish.sellValue);
            }
        }

        return totalValue;
    }

    void ApplyFishingMovementState(bool fishingActive)
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.SetMoveMultiplier(fishingActive ? fishingMoveMultiplier : 1f);
    }

    void CreateInventoryUI()
    {
        if (statusText == null || statusText.canvas == null || inventorySlotTexts.Count > 0)
        {
            return;
        }

        RectTransform canvasRect = statusText.canvas.GetComponent<RectTransform>();
        GameObject panelObject = new GameObject("InventoryPanel");
        panelObject.transform.SetParent(canvasRect, false);

        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 24f);
        panelRect.sizeDelta = new Vector2(520f, 236f);

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.sprite = GetOrCreateBobberSprite();
        panelImage.color = new Color(0f, 0f, 0f, 0.45f);

        CreateInventoryTitle(panelObject.transform);

        for (int i = 0; i < inventoryCapacity; i++)
        {
            GameObject slotObject = new GameObject($"InventorySlot{i + 1}");
            slotObject.transform.SetParent(panelObject.transform, false);

            RectTransform slotRect = slotObject.AddComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0f, 1f);
            slotRect.anchorMax = new Vector2(0f, 1f);
            slotRect.pivot = new Vector2(0f, 1f);
            slotRect.sizeDelta = new Vector2(88f, 88f);
            int column = i % 5;
            int row = i / 5;
            slotRect.anchoredPosition = new Vector2(18f + (column * 98f), -34f - (row * 98f));

            Image slotImage = slotObject.AddComponent<Image>();
            slotImage.sprite = GetOrCreateBobberSprite();
            slotImage.color = new Color(0.18f, 0.22f, 0.26f, 0.95f);

            GameObject labelObject = new GameObject("Label");
            labelObject.transform.SetParent(slotObject.transform, false);

            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(6f, 6f);
            labelRect.offsetMax = new Vector2(-6f, -6f);

            TMP_Text labelText = labelObject.AddComponent<TextMeshProUGUI>();
            labelText.text = "-";
            labelText.fontSize = 16f;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.enableWordWrapping = true;
            labelText.color = Color.white;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 10f;
            labelText.fontSizeMax = 16f;

            inventorySlotTexts.Add(labelText);
        }
    }

    void CreateInventoryTitle(Transform panelTransform)
    {
        GameObject titleObject = new GameObject("InventoryTitle");
        titleObject.transform.SetParent(panelTransform, false);

        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -6f);
        titleRect.sizeDelta = new Vector2(200f, 24f);

        TMP_Text titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Bag";
        titleText.fontSize = 18f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.8f, 1f);
    }

    void PositionStatusTextTopLeft()
    {
        if (statusText == null)
        {
            return;
        }

        RectTransform statusRect = statusText.GetComponent<RectTransform>();

        if (statusRect == null)
        {
            return;
        }

        statusRect.anchorMin = new Vector2(0f, 1f);
        statusRect.anchorMax = new Vector2(0f, 1f);
        statusRect.pivot = new Vector2(0f, 1f);
        statusRect.anchoredPosition = new Vector2(24f, -24f);
        statusRect.sizeDelta = new Vector2(320f, 120f);
    }

    void RefreshInventoryUI()
    {
        List<string> slotLabels = new List<string>(inventoryCapacity);

        for (int i = 0; i < inventoryFish.Count; i++)
        {
            slotLabels.Add($"{inventoryFish[i].fishName}\n{inventoryFish[i].rarity}");
        }

        for (int i = 0; i < inventoryItems.Count; i++)
        {
            slotLabels.Add($"{inventoryItems[i]}\nItem");
        }

        for (int i = 0; i < inventoryResources.Count; i++)
        {
            WorldResourceStack stack = inventoryResources[i];

            if (stack == null)
            {
                continue;
            }

            slotLabels.Add($"{stack.resourceType}\nx{stack.count}");
        }

        for (int i = 0; i < inventorySlotTexts.Count; i++)
        {
            if (i < slotLabels.Count)
            {
                inventorySlotTexts[i].text = slotLabels[i];
            }
            else
            {
                inventorySlotTexts[i].text = "-";
            }
        }
    }

    void CreateHookUI()
    {
        if (statusText == null || statusText.canvas == null || hookSlotTexts.Count > 0)
        {
            return;
        }

        RectTransform canvasRect = statusText.canvas.GetComponent<RectTransform>();
        GameObject panelObject = new GameObject("HookPanel");
        panelObject.transform.SetParent(canvasRect, false);

        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0f, 0f);
        panelRect.anchoredPosition = new Vector2(280f, 24f);
        panelRect.sizeDelta = new Vector2(190f, 120f);

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.sprite = GetOrCreateBobberSprite();
        panelImage.color = new Color(0f, 0f, 0f, 0.45f);

        GameObject titleObject = new GameObject("HookTitle");
        titleObject.transform.SetParent(panelObject.transform, false);

        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -6f);
        titleRect.sizeDelta = new Vector2(160f, 24f);

        TMP_Text titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Hooks (Q)";
        titleText.fontSize = 18f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.8f, 1f);

        CreateHookSlot(panelObject.transform, 0, "Simple");
        CreateHookSlot(panelObject.transform, 1, "Barbed");
    }

    void CreateHookSlot(Transform parent, int index, string label)
    {
        GameObject slotObject = new GameObject($"HookSlot{index + 1}");
        slotObject.transform.SetParent(parent, false);

        RectTransform slotRect = slotObject.AddComponent<RectTransform>();
        slotRect.anchorMin = new Vector2(0f, 0.5f);
        slotRect.anchorMax = new Vector2(0f, 0.5f);
        slotRect.pivot = new Vector2(0f, 0.5f);
        slotRect.sizeDelta = new Vector2(78f, 78f);
        slotRect.anchoredPosition = new Vector2(16f + (index * 90f), -6f);

        Image slotImage = slotObject.AddComponent<Image>();
        slotImage.sprite = GetOrCreateBobberSprite();
        hookSlotImages.Add(slotImage);

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(slotObject.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6f, 6f);
        labelRect.offsetMax = new Vector2(-6f, -6f);

        TMP_Text labelText = labelObject.AddComponent<TextMeshProUGUI>();
        labelText.text = label;
        labelText.fontSize = 15f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.enableWordWrapping = true;
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 9f;
        labelText.fontSizeMax = 15f;
        labelText.color = Color.white;

        hookSlotTexts.Add(labelText);
    }

    void RefreshHookUI()
    {
        for (int i = 0; i < hookSlotImages.Count; i++)
        {
            HookType hook = (HookType)i;
            bool isSelected = hook == selectedHook;

            hookSlotImages[i].color = isSelected
                ? new Color(0.8f, 0.62f, 0.18f, 1f)
                : new Color(0.18f, 0.22f, 0.26f, 0.95f);

            hookSlotTexts[i].color = isSelected ? Color.black : Color.white;
        }
    }

    void CycleHook()
    {
        selectedHook = selectedHook == HookType.Simple ? HookType.Barbed : HookType.Simple;
        RefreshHookUI();
        SaveSessionState();
    }

    void CreateOverheadPrompt()
    {
        if (overheadPromptText != null)
        {
            return;
        }

        GameObject promptObject = new GameObject("OverheadPrompt");
        promptObject.transform.SetParent(transform, false);
        promptObject.transform.localPosition = new Vector3(0f, 1.1f, 0f);

        overheadPromptText = promptObject.AddComponent<TextMeshPro>();
        overheadPromptText.text = string.Empty;
        overheadPromptText.fontSize = 4f;
        overheadPromptText.alignment = TextAlignmentOptions.Center;
        overheadPromptText.color = Color.white;
        overheadPromptText.outlineWidth = 0.15f;
        overheadPromptText.outlineColor = Color.black;
        overheadPromptText.sortingOrder = 10;
        overheadPromptText.gameObject.SetActive(false);
    }

    void ShowOverheadPrompt(string message)
    {
        if (overheadPromptText == null)
        {
            return;
        }

        overheadPromptText.text = message;
        overheadPromptText.gameObject.SetActive(true);
    }

    void HideOverheadPrompt()
    {
        if (overheadPromptText == null)
        {
            return;
        }

        overheadPromptText.gameObject.SetActive(false);
    }

    void CreateSellSpotVisual()
    {
        if (!enableMarketArea || sellSpotVisual != null)
        {
            return;
        }

        sellSpotPosition = (Vector2)transform.position + sellSpotOffset;

        sellSpotVisual = new GameObject("SellSpot");
        sellSpotVisual.transform.position = sellSpotPosition;
        sellSpotVisual.transform.localScale = sellSpotScale;

        SpriteRenderer sellRenderer = sellSpotVisual.AddComponent<SpriteRenderer>();
        sellRenderer.sprite = GetOrCreateBobberSprite();
        sellRenderer.color = sellSpotColor;
        sellRenderer.sortingOrder = 2;

        GameObject labelObject = new GameObject("SellLabel");
        labelObject.transform.SetParent(sellSpotVisual.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);

        TextMeshPro labelText = labelObject.AddComponent<TextMeshPro>();
        labelText.text = "SELL";
        labelText.fontSize = 4f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;
        labelText.outlineWidth = 0.15f;
        labelText.outlineColor = Color.black;
    }

    void CreateBobberVisual()
    {
        bobberVisual = new GameObject("BobberVisual");
        bobberVisual.transform.position = GetBobberWorldPosition();
        bobberVisual.transform.localScale = bobberScale;

        SpriteRenderer bobberRenderer = bobberVisual.AddComponent<SpriteRenderer>();
        bobberRenderer.sprite = GetOrCreateBobberSprite();
        bobberRenderer.color = bobberColor;
        bobberRenderer.sortingOrder = 3;

        bobberVisual.SetActive(false);
    }

    void CreateFishingLineVisual()
    {
        GameObject lineObject = new GameObject("FishingLine");
        fishingLine = lineObject.AddComponent<LineRenderer>();
        fishingLine.positionCount = 2;
        fishingLine.startWidth = lineWidth;
        fishingLine.endWidth = lineWidth;
        fishingLine.useWorldSpace = true;
        fishingLine.numCapVertices = 4;
        fishingLine.sortingOrder = 2;
        fishingLine.startColor = lineColor;
        fishingLine.endColor = lineColor;

        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            fishingLine.material = new Material(spriteShader);
        }

        fishingLine.enabled = false;
    }

    void ShowBobber()
    {
        if (bobberVisual == null)
        {
            return;
        }

        bobberBasePosition = GetBobberWorldPosition();
        bobberVisual.transform.position = bobberBasePosition;
        bobberVisual.SetActive(true);

        if (fishingLine != null)
        {
            fishingLine.enabled = true;
        }
    }

    void HideBobber()
    {
        if (bobberVisual == null)
        {
            return;
        }

        bobberVisual.SetActive(false);

        if (fishingLine != null)
        {
            fishingLine.enabled = false;
        }
    }

    Vector2 GetCastDirection()
    {
        if (zoneDetector != null)
        {
            Vector2 waterDirection = zoneDetector.GetDirectionToWater(transform.position);

            if (waterDirection != Vector2.zero)
            {
                return waterDirection;
            }
        }

        if (playerMovement == null)
        {
            return Vector2.right;
        }

        Vector2 moveDirection = playerMovement.LastMoveDirection;

        if (moveDirection == Vector2.zero)
        {
            return Vector2.right;
        }

        return moveDirection.normalized;
    }

    bool IsNearSellSpot()
    {
        if (!enableMarketArea)
        {
            return false;
        }

        return Vector2.Distance(transform.position, sellSpotPosition) <= sellInteractDistance;
    }

    Vector2 GetBobberWorldPosition()
    {
        Vector2 castOffset = new Vector2(
            currentCastDirection.x * bobberOffset.x,
            currentCastDirection.y * bobberOffset.x
        );

        if (currentCastDirection.x == 0f && currentCastDirection.y == 0f)
        {
            castOffset = bobberOffset;
        }

        return (Vector2)transform.position + castOffset;
    }

    float GetFishWeight(FishData fish)
    {
        if (fish == null || string.IsNullOrWhiteSpace(fish.fishName))
        {
            return 0f;
        }

        float rarityWeight = fish.rarity switch
        {
            FishRarity.Common => 55f,
            FishRarity.Uncommon => 30f,
            FishRarity.Rare => 15f,
            _ => 10f
        };

        float hookMultiplier = fish.preferredHook == selectedHook ? 1.7f : 0.65f;
        return rarityWeight * hookMultiplier;
    }

    float GetActiveBiteWindow()
    {
        if (currentHookedFish == null)
        {
            return biteWindow;
        }

        float rarityMultiplier = currentHookedFish.rarity switch
        {
            FishRarity.Common => commonBiteWindowMultiplier,
            FishRarity.Uncommon => uncommonBiteWindowMultiplier,
            FishRarity.Rare => rareBiteWindowMultiplier,
            _ => 1f
        };

        float hookBonus = currentHookedFish.preferredHook == selectedHook ? 1.1f : 0.9f;
        return biteWindow * rarityMultiplier * hookBonus;
    }

    void StartFishOnShake()
    {
        if (bobberVisual == null)
        {
            return;
        }

        StopFishOnShake();
        fishOnShakeCoroutine = StartCoroutine(FishOnShakeRoutine());
    }

    void StopFishOnShake()
    {
        if (fishOnShakeCoroutine != null)
        {
            StopCoroutine(fishOnShakeCoroutine);
            fishOnShakeCoroutine = null;
        }

        if (bobberVisual != null && bobberVisual.activeSelf)
        {
            bobberVisual.transform.position = bobberBasePosition;
        }
    }

    IEnumerator FishOnShakeRoutine()
    {
        Vector2 shakeDirection = currentCastDirection != Vector2.zero
            ? currentCastDirection.normalized
            : Vector2.right;

        while (fishBiting)
        {
            float shakeAmount = Mathf.Sin(Time.time * fishOnShakeSpeed) * fishOnShakeDistance;
            bobberVisual.transform.position = bobberBasePosition + (shakeDirection * shakeAmount);
            yield return null;
        }

        if (bobberVisual != null && bobberVisual.activeSelf)
        {
            bobberVisual.transform.position = bobberBasePosition;
        }

        fishOnShakeCoroutine = null;
    }

    Sprite GetOrCreateBobberSprite()
    {
        if (generatedBobberSprite != null)
        {
            return generatedBobberSprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedBobberSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedBobberSprite;
    }

    void UpdateFishingLineVisual()
    {
        if (fishingLine == null || bobberVisual == null || !bobberVisual.activeSelf)
        {
            return;
        }

        Vector3 startPosition = transform.position + new Vector3(0f, 0.15f, 0f);
        Vector3 endPosition = bobberVisual.transform.position;

        fishingLine.SetPosition(0, startPosition);
        fishingLine.SetPosition(1, endPosition);
    }

    void LoadSessionState()
    {
        if (!GameSession.HasState)
        {
            SaveSessionState();
            return;
        }

        totalCoins = GameSession.TotalCoins;
        totalFishCaught = GameSession.TotalFishCaught;
        selectedHook = GameSession.SelectedHook;

        recentCatches.Clear();
        recentCatches.AddRange(GameSession.RecentCatches);

        inventoryFish.Clear();
        inventoryItems.Clear();
        inventoryResources.Clear();

        foreach (FishData fish in GameSession.InventoryFish)
        {
            inventoryFish.Add(GameSession.CloneFish(fish));
        }

        inventoryItems.AddRange(GameSession.InventoryItems);

        foreach (WorldResourceStack stack in GameSession.InventoryResources)
        {
            inventoryResources.Add(GameSession.CloneResourceStack(stack));
        }
    }

    void SaveSessionState()
    {
        GameSession.SaveState(
            totalCoins,
            totalFishCaught,
            selectedHook,
            recentCatches,
            inventoryFish,
            inventoryItems,
            inventoryResources
        );
    }

    public int GetCoinCount()
    {
        return totalCoins;
    }

    public int GetFishCount(string fishName)
    {
        if (string.IsNullOrWhiteSpace(fishName))
        {
            return 0;
        }

        int count = 0;

        foreach (FishData fish in inventoryFish)
        {
            if (fish != null && fish.fishName == fishName)
            {
                count++;
            }
        }

        return count;
    }

    public bool HasFishCount(string fishName, int requiredCount)
    {
        if (requiredCount <= 0)
        {
            return true;
        }

        return GetFishCount(fishName) >= requiredCount;
    }

    public bool HasResourceCount(WorldResourceType resourceType, int requiredCount)
    {
        if (requiredCount <= 0)
        {
            return true;
        }

        return GetResourceCount(resourceType) >= requiredCount;
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (totalCoins < amount)
        {
            return false;
        }

        totalCoins -= amount;
        SaveSessionState();
        return true;
    }

    public bool TryConsumeFish(string fishName, int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (!HasFishCount(fishName, amount))
        {
            return false;
        }

        int removed = 0;

        for (int i = inventoryFish.Count - 1; i >= 0 && removed < amount; i--)
        {
            FishData fish = inventoryFish[i];

            if (fish != null && fish.fishName == fishName)
            {
                inventoryFish.RemoveAt(i);
                removed++;
            }
        }

        RefreshInventoryUI();
        SaveSessionState();
        return true;
    }

    public bool TryConsumeResource(WorldResourceType resourceType, int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (!HasResourceCount(resourceType, amount))
        {
            return false;
        }

        int remainingToRemove = amount;

        for (int i = inventoryResources.Count - 1; i >= 0 && remainingToRemove > 0; i--)
        {
            WorldResourceStack stack = inventoryResources[i];

            if (stack == null || stack.resourceType != resourceType)
            {
                continue;
            }

            int removedFromStack = Mathf.Min(stack.count, remainingToRemove);
            stack.count -= removedFromStack;
            remainingToRemove -= removedFromStack;

            if (stack.count <= 0)
            {
                inventoryResources.RemoveAt(i);
            }
        }

        RefreshInventoryUI();
        SaveSessionState();
        return true;
    }

    public bool TryAddCraftedItemToInventory(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName) || GetUsedInventorySlots() >= inventoryCapacity)
        {
            return false;
        }

        inventoryItems.Add(itemName);
        RefreshInventoryUI();
        SaveSessionState();
        return true;
    }

    public bool HasInventoryItem(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return false;
        }

        foreach (string inventoryItem in inventoryItems)
        {
            if (inventoryItem == itemName)
            {
                return true;
            }
        }

        return false;
    }

    public bool TryAddResourceToInventory(WorldResourceType resourceType, int amount = 1)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (!CanFitResourceAmount(resourceType, amount))
        {
            return false;
        }

        for (int i = 0; i < amount; i++)
        {
            WorldResourceStack existingStack = FindResourceStackWithSpace(resourceType);

            if (existingStack != null)
            {
                existingStack.count++;
                continue;
            }

            inventoryResources.Add(new WorldResourceStack
            {
                resourceType = resourceType,
                count = 1
            });
        }

        RefreshInventoryUI();
        SaveSessionState();
        return true;
    }

    bool CanFitResourceAmount(WorldResourceType resourceType, int amount)
    {
        int remainingAmount = amount;

        foreach (WorldResourceStack stack in inventoryResources)
        {
            if (stack == null || stack.resourceType != resourceType)
            {
                continue;
            }

            remainingAmount -= Mathf.Max(0, resourceStackLimit - stack.count);

            if (remainingAmount <= 0)
            {
                return true;
            }
        }

        int freeSlots = inventoryCapacity - GetUsedInventorySlots();
        return freeSlots * resourceStackLimit >= remainingAmount;
    }

    WorldResourceStack FindResourceStackWithSpace(WorldResourceType resourceType)
    {
        foreach (WorldResourceStack stack in inventoryResources)
        {
            if (stack != null && stack.resourceType == resourceType && stack.count < resourceStackLimit)
            {
                return stack;
            }
        }

        return null;
    }

    public int GetResourceCount(WorldResourceType resourceType)
    {
        int total = 0;

        foreach (WorldResourceStack stack in inventoryResources)
        {
            if (stack != null && stack.resourceType == resourceType)
            {
                total += stack.count;
            }
        }

        return total;
    }

    public int GetUsedInventorySlots()
    {
        return inventoryFish.Count + inventoryItems.Count + inventoryResources.Count;
    }

    public int GetAvailableInventorySlots()
    {
        return Mathf.Max(0, inventoryCapacity - GetUsedInventorySlots());
    }

    public void SetNearbyResourcePickup(WorldResourcePickup pickup)
    {
        nearbyResourcePickup = pickup;
    }

    public void ClearNearbyResourcePickup(WorldResourcePickup pickup)
    {
        if (nearbyResourcePickup == pickup)
        {
            nearbyResourcePickup = null;
        }
    }

    public void SetNearbyDroppedCraftedItem(DroppedCraftedItemPickup pickup)
    {
        nearbyDroppedCraftedItem = pickup;
    }

    public void ClearNearbyDroppedCraftedItem(DroppedCraftedItemPickup pickup)
    {
        if (nearbyDroppedCraftedItem == pickup)
        {
            nearbyDroppedCraftedItem = null;
        }
    }
}
