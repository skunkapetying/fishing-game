using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Collider2D))]
public class CraftingBench : MonoBehaviour
{
    public string interactPrompt = "Press E to Craft";
    public float uiScale = 2.5f;
    public bool createPlaceholderVisual = true;
    public Sprite benchSprite;
    public Vector2 placeholderBenchScale = new Vector2(0.8f, 0.8f);
    public Color placeholderBenchColor = new Color(0.45f, 0.31f, 0.14f, 1f);
    public CraftingRecipeData[] recipeAssets;

    private bool playerInside;
    private bool craftingOpen;
    private int selectedRecipeIndex;
    private PlayerMovement playerMovement;
    private FishingController fishingController;
    private CombatController combatController;
    private TextMeshPro promptLabel;
    private GameObject craftingPanel;
    private TMP_Text craftingText;
    private TMP_Text craftingFooterText;
    private Button craftButton;
    private readonly System.Collections.Generic.List<Button> recipeButtons = new System.Collections.Generic.List<Button>();
    private readonly System.Collections.Generic.List<TMP_Text> recipeButtonTexts = new System.Collections.Generic.List<TMP_Text>();

    static Sprite generatedUiSprite;

    void Awake()
    {
        Collider2D benchCollider = GetComponent<Collider2D>();
        benchCollider.isTrigger = true;
        EnsureBenchVisual();
        CreatePromptLabel();
    }

    void Update()
    {
        if (!playerInside)
        {
            if (craftingOpen)
            {
                CloseCrafting();
            }

            return;
        }

        if (!craftingOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                OpenCrafting();
            }

            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseCrafting();
            return;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        playerMovement = other.GetComponent<PlayerMovement>();

        if (playerMovement == null)
        {
            return;
        }

        fishingController = other.GetComponent<FishingController>();
        combatController = other.GetComponent<CombatController>();
        playerInside = true;

        if (!craftingOpen)
        {
            SetPromptVisible(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null)
        {
            return;
        }

        playerInside = false;
        SetPromptVisible(false);
        CloseCrafting();
    }

    void OpenCrafting()
    {
        craftingOpen = true;
        SetPromptVisible(false);
        CreateCraftingUiIfNeeded();
        RefreshCraftingUi("Select a recipe and click Craft");
    }

    void CloseCrafting()
    {
        craftingOpen = false;

        if (craftingPanel != null)
        {
            craftingPanel.SetActive(false);
        }

        if (playerInside)
        {
            SetPromptVisible(true);
        }
    }

    void ChangeRecipe(int direction)
    {
        CraftingRecipeData[] activeRecipes = GetRecipes();

        if (activeRecipes.Length == 0)
        {
            return;
        }

        selectedRecipeIndex = (selectedRecipeIndex + direction + activeRecipes.Length) % activeRecipes.Length;
        RefreshCraftingUi("Select a recipe and click Craft");
    }

    void CraftSelectedRecipe()
    {
        CraftingRecipeData recipe = GetSelectedRecipe();

        if (recipe == null || fishingController == null)
        {
            RefreshCraftingUi("No recipe available");
            return;
        }

        string validationError = ValidateRecipe(recipe);

        if (!string.IsNullOrEmpty(validationError))
        {
            RefreshCraftingUi(validationError);
            return;
        }

        if (recipe.coinCost > 0)
        {
            fishingController.TrySpendCoins(recipe.coinCost);
        }

        if (recipe.fishIngredients != null)
        {
            foreach (CraftingIngredient ingredient in recipe.fishIngredients)
            {
                fishingController.TryConsumeFish(ingredient.fishName, ingredient.count);
            }
        }

        if (recipe.resourceIngredients != null)
        {
            foreach (WorldResourceIngredient ingredient in recipe.resourceIngredients)
            {
                fishingController.TryConsumeResource(ingredient.resourceType, ingredient.count);
            }
        }

        if (recipe.outputsPebbleAmmo && combatController != null)
        {
            combatController.TryAddPebbleAmmo(recipe.ammoAmount);
            RefreshCraftingUi($"Crafted: {recipe.ammoAmount} Pebbles loaded");
            return;
        }

        GameSession.AddCraftedItem(recipe.craftedItemName);

        bool storedInInventory = fishingController.TryAddCraftedItemToInventory(recipe.craftedItemName);

        if (!storedInInventory)
        {
            CreateDroppedCraftedItem(recipe.craftedItemName, recipe.craftedItemSprite);
        }

        if (storedInInventory && recipe.equipOnCraft && combatController != null)
        {
            combatController.EquipCombatItem(recipe.craftedItemName);
        }

        RefreshCraftingUi(storedInInventory
            ? $"Crafted: {recipe.craftedItemName} added to bag"
            : $"Crafted: {recipe.craftedItemName} dropped on ground");
    }

    string ValidateRecipe(CraftingRecipeData recipe)
    {
        if (recipe.coinCost > fishingController.GetCoinCount())
        {
            return "Not enough coins";
        }

        if (recipe.fishIngredients != null)
        {
            foreach (CraftingIngredient ingredient in recipe.fishIngredients)
            {
                if (!fishingController.HasFishCount(ingredient.fishName, ingredient.count))
                {
                    return $"Need {ingredient.count}x {ingredient.fishName}";
                }
            }
        }

        if (recipe.resourceIngredients != null)
        {
            foreach (WorldResourceIngredient ingredient in recipe.resourceIngredients)
            {
                if (!fishingController.HasResourceCount(ingredient.resourceType, ingredient.count))
                {
                    return $"Need {ingredient.count}x {ingredient.resourceType}";
                }
            }
        }

        if (recipe.outputsPebbleAmmo)
        {
            if (combatController == null)
            {
                return "No ammo slot found";
            }

            if (!combatController.CanAddPebbleAmmo(recipe.ammoAmount))
            {
                return "Ammo slot full";
            }
        }

        return null;
    }

    public CraftingRecipeData[] GetRecipes()
    {
        return CraftingRecipeLibrary.GetRecipes(recipeAssets);
    }

    CraftingRecipeData GetSelectedRecipe()
    {
        CraftingRecipeData[] activeRecipes = GetRecipes();

        if (activeRecipes.Length == 0)
        {
            return null;
        }

        selectedRecipeIndex = Mathf.Clamp(selectedRecipeIndex, 0, activeRecipes.Length - 1);
        return activeRecipes[selectedRecipeIndex];
    }

    void CreatePromptLabel()
    {
        GameObject labelObject = new GameObject("CraftPrompt");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1f, 0f);

        promptLabel = labelObject.AddComponent<TextMeshPro>();
        promptLabel.text = interactPrompt;
        promptLabel.fontSize = 4f;
        promptLabel.alignment = TextAlignmentOptions.Center;
        promptLabel.color = Color.white;
        promptLabel.outlineWidth = 0.15f;
        promptLabel.outlineColor = Color.black;
        promptLabel.sortingOrder = 10;
        promptLabel.gameObject.SetActive(false);
    }

    void EnsureBenchVisual()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            if (benchSprite != null)
            {
                spriteRenderer.sprite = benchSprite;
            }

            return;
        }

        if (!createPlaceholderVisual && benchSprite == null)
        {
            return;
        }

        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = benchSprite != null ? benchSprite : GetOrCreateUiSprite();
        spriteRenderer.color = benchSprite != null ? Color.white : placeholderBenchColor;
        spriteRenderer.sortingOrder = 2;
        transform.localScale = new Vector3(placeholderBenchScale.x, placeholderBenchScale.y, 1f);
    }

    void SetPromptVisible(bool isVisible)
    {
        if (promptLabel == null)
        {
            return;
        }

        promptLabel.text = interactPrompt;
        promptLabel.gameObject.SetActive(isVisible);
    }

    void CreateCraftingUiIfNeeded()
    {
        if (craftingPanel != null)
        {
            craftingPanel.transform.localScale = Vector3.one * Mathf.Max(0.5f, uiScale);
            craftingPanel.SetActive(true);
            return;
        }

        if (fishingController == null || fishingController.statusText == null)
        {
            return;
        }

        Canvas canvas = fishingController.statusText.canvas;

        if (canvas == null)
        {
            return;
        }

        craftingPanel = new GameObject("CraftingPanel");
        craftingPanel.transform.SetParent(canvas.transform, false);
        craftingPanel.transform.localScale = Vector3.one * Mathf.Max(0.5f, uiScale);

        RectTransform panelRect = craftingPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(680f, 360f);

        Image panelImage = craftingPanel.AddComponent<Image>();
        panelImage.sprite = GetOrCreateUiSprite();
        panelImage.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);

        CreateTitle(craftingPanel.transform);
        CreateRecipeList(craftingPanel.transform);
        CreateDetailsPanel(craftingPanel.transform);
        CreateFooter(craftingPanel.transform);
        CreateCraftButton(craftingPanel.transform);
        CreateCloseButton(craftingPanel.transform);
    }

    void CreateTitle(Transform parent)
    {
        GameObject titleObject = new GameObject("CraftingTitle");
        titleObject.transform.SetParent(parent, false);

        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);
        titleRect.sizeDelta = new Vector2(0f, 30f);

        TMP_Text titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Crafting Bench";
        titleText.fontSize = 24f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.8f, 1f);
    }

    void CreateRecipeList(Transform parent)
    {
        GameObject listPanel = new GameObject("RecipeList");
        listPanel.transform.SetParent(parent, false);

        RectTransform listRect = listPanel.AddComponent<RectTransform>();
        listRect.anchorMin = new Vector2(0f, 0f);
        listRect.anchorMax = new Vector2(0f, 1f);
        listRect.pivot = new Vector2(0f, 1f);
        listRect.anchoredPosition = new Vector2(16f, -52f);
        listRect.sizeDelta = new Vector2(210f, -110f);

        Image listImage = listPanel.AddComponent<Image>();
        listImage.sprite = GetOrCreateUiSprite();
        listImage.color = new Color(0.1f, 0.14f, 0.18f, 0.95f);

        recipeButtons.Clear();
        recipeButtonTexts.Clear();

        CraftingRecipeData[] activeRecipes = GetRecipes();

        for (int i = 0; i < activeRecipes.Length; i++)
        {
            int recipeIndex = i;
            GameObject buttonObject = new GameObject($"RecipeButton{i + 1}");
            buttonObject.transform.SetParent(listPanel.transform, false);

            RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = new Vector2(0f, -12f - (i * 56f));
            buttonRect.sizeDelta = new Vector2(-16f, 44f);

            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.sprite = GetOrCreateUiSprite();
            buttonImage.color = new Color(0.2f, 0.24f, 0.28f, 1f);

            Button recipeButton = buttonObject.AddComponent<Button>();
            recipeButton.targetGraphic = buttonImage;
            recipeButton.onClick.AddListener(() =>
            {
                selectedRecipeIndex = recipeIndex;
                RefreshCraftingUi("Select a recipe and click Craft");
            });

            GameObject labelObject = new GameObject("Label");
            labelObject.transform.SetParent(buttonObject.transform, false);

            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);

            TMP_Text labelText = labelObject.AddComponent<TextMeshProUGUI>();
            labelText.text = activeRecipes[i].recipeName;
            labelText.fontSize = 18f;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = Color.white;

            recipeButtons.Add(recipeButton);
            recipeButtonTexts.Add(labelText);
        }
    }

    void CreateDetailsPanel(Transform parent)
    {
        GameObject textObject = new GameObject("CraftingDetails");
        textObject.transform.SetParent(parent, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(246f, 68f);
        textRect.offsetMax = new Vector2(-20f, -44f);

        craftingText = textObject.AddComponent<TextMeshProUGUI>();
        craftingText.fontSize = 22f;
        craftingText.alignment = TextAlignmentOptions.TopLeft;
        craftingText.enableWordWrapping = true;
        craftingText.color = Color.white;
    }

    void CreateFooter(Transform parent)
    {
        GameObject footerObject = new GameObject("CraftingFooter");
        footerObject.transform.SetParent(parent, false);

        RectTransform footerRect = footerObject.AddComponent<RectTransform>();
        footerRect.anchorMin = new Vector2(0f, 0f);
        footerRect.anchorMax = new Vector2(0f, 0f);
        footerRect.pivot = new Vector2(0f, 0f);
        footerRect.anchoredPosition = new Vector2(16f, 12f);
        footerRect.sizeDelta = new Vector2(210f, 52f);

        craftingFooterText = footerObject.AddComponent<TextMeshProUGUI>();
        craftingFooterText.fontSize = 18f;
        craftingFooterText.alignment = TextAlignmentOptions.MidlineLeft;
        craftingFooterText.color = new Color(0.88f, 0.91f, 0.95f, 1f);
        craftingFooterText.enableWordWrapping = true;
    }

    void CreateCraftButton(Transform parent)
    {
        GameObject buttonObject = new GameObject("CraftButton");
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 0f);
        buttonRect.anchorMax = new Vector2(1f, 0f);
        buttonRect.pivot = new Vector2(1f, 0f);
        buttonRect.anchoredPosition = new Vector2(-20f, 16f);
        buttonRect.sizeDelta = new Vector2(120f, 44f);

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.sprite = GetOrCreateUiSprite();
        buttonImage.color = new Color(0.76f, 0.61f, 0.21f, 1f);

        craftButton = buttonObject.AddComponent<Button>();
        craftButton.targetGraphic = buttonImage;
        craftButton.onClick.AddListener(CraftSelectedRecipe);

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TMP_Text labelText = labelObject.AddComponent<TextMeshProUGUI>();
        labelText.text = "Craft";
        labelText.fontSize = 20f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.black;
    }

    void CreateCloseButton(Transform parent)
    {
        GameObject buttonObject = new GameObject("CloseButton");
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.anchoredPosition = new Vector2(-12f, -12f);
        buttonRect.sizeDelta = new Vector2(32f, 32f);

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.sprite = GetOrCreateUiSprite();
        buttonImage.color = new Color(0.35f, 0.14f, 0.14f, 1f);

        Button closeButton = buttonObject.AddComponent<Button>();
        closeButton.targetGraphic = buttonImage;
        closeButton.onClick.AddListener(CloseCrafting);

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TMP_Text labelText = labelObject.AddComponent<TextMeshProUGUI>();
        labelText.text = "X";
        labelText.fontSize = 20f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;
    }

    void RefreshCraftingUi(string footerMessage)
    {
        if (craftingText == null || craftingFooterText == null)
        {
            return;
        }

        CraftingRecipeData recipe = GetSelectedRecipe();

        if (recipe == null)
        {
            craftingText.text = "No recipes configured";
            return;
        }

        StringBuilder builder = new StringBuilder();
        builder.AppendLine(recipe.recipeName);
        builder.AppendLine(recipe.description);
        builder.AppendLine();
        builder.AppendLine($"Makes: {recipe.craftedItemName}");
        builder.AppendLine(recipe.outputsPebbleAmmo
            ? $"Loads ammo slot ({recipe.ammoAmount})"
            : recipe.equipOnCraft ? "Auto-equips on craft" : "Stored as crafted item");
        builder.AppendLine();
        builder.AppendLine("Costs:");
        builder.AppendLine($"- Coins: {recipe.coinCost}");

        if (recipe.fishIngredients != null && recipe.fishIngredients.Length > 0)
        {
            foreach (CraftingIngredient ingredient in recipe.fishIngredients)
            {
                int ownedCount = fishingController != null
                    ? fishingController.GetFishCount(ingredient.fishName)
                    : 0;

                builder.AppendLine($"- {ingredient.fishName}: {ownedCount}/{ingredient.count}");
            }
        }
        else
        {
            builder.AppendLine("- None");
        }

        if (recipe.resourceIngredients != null && recipe.resourceIngredients.Length > 0)
        {
            foreach (WorldResourceIngredient ingredient in recipe.resourceIngredients)
            {
                int ownedCount = fishingController != null
                    ? fishingController.GetResourceCount(ingredient.resourceType)
                    : 0;

                builder.AppendLine($"- {ingredient.resourceType}: {ownedCount}/{ingredient.count}");
            }
        }

        craftingText.text = builder.ToString();
        craftingFooterText.text = footerMessage;
        craftingPanel.SetActive(true);
        RefreshRecipeButtonState();
    }

    void RefreshRecipeButtonState()
    {
        for (int i = 0; i < recipeButtons.Count; i++)
        {
            Image buttonImage = recipeButtons[i].GetComponent<Image>();
            bool isSelected = i == selectedRecipeIndex;

            if (buttonImage != null)
            {
                buttonImage.color = isSelected
                    ? new Color(0.76f, 0.61f, 0.21f, 1f)
                    : new Color(0.2f, 0.24f, 0.28f, 1f);
            }

            if (i < recipeButtonTexts.Count)
            {
                recipeButtonTexts[i].color = isSelected ? Color.black : Color.white;
            }
        }
    }

    void CreateDroppedCraftedItem(string craftedItemName, Sprite craftedItemSprite)
    {
        GameObject droppedItem = new GameObject($"{craftedItemName} Drop");
        droppedItem.transform.position = transform.position + new Vector3(1f, 0f, 0f);
        droppedItem.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

        SpriteRenderer spriteRenderer = droppedItem.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetOrCreateUiSprite();

        CircleCollider2D pickupCollider = droppedItem.AddComponent<CircleCollider2D>();
        pickupCollider.radius = 0.8f;

        DroppedCraftedItemPickup pickup = droppedItem.AddComponent<DroppedCraftedItemPickup>();
        pickup.Configure(craftedItemName, craftedItemSprite);
    }

    Sprite GetOrCreateUiSprite()
    {
        if (generatedUiSprite != null)
        {
            return generatedUiSprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedUiSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedUiSprite;
    }
}
