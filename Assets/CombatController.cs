using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(PlayerMovement))]
public class CombatController : MonoBehaviour
{
    public string equippedCombatItemName = "Sword";
    public int maxHealth = 5;
    public float attackRange = 0.9f;
    public float attackRadius = 0.55f;
    public int attackDamage = 1;
    public float attackCooldown = 0.35f;
    public float attackFreezeDuration = 0.08f;
    public float slingshotFireDelay = 0.12f;
    public float pebbleProjectileSpeed = 8f;
    public float pebbleProjectileLifetime = 1.5f;
    public float pebbleSpawnOffset = 0.55f;
    public float pebbleVisualScale = 0.18f;
    public float swordVisualLength = 0.9f;
    public float swordVisualWidth = 0.18f;
    public float swordSwingDuration = 0.12f;
    public Color swordColor = new Color(0.92f, 0.92f, 0.98f, 0.95f);
    public Color pebbleColor = new Color(0.7f, 0.7f, 0.7f, 1f);
    public Color combatSlotHighlightColor = Color.white;
    public bool autoCreateCombatSpawner = true;
    public Sprite enemyPlaceholderSprite;
    public int maxPebbleAmmo = 20;

    private PlayerMovement playerMovement;
    private FishingController fishingController;
    private TMP_Text healthText;
    private TMP_Text combatSlotLabelText;
    private TMP_Text ammoSlotLabelText;
    private Image ammoSlotIconImage;
    private Image combatSlotIconImage;
    private int currentHealth;
    private int pebbleAmmoCount;
    private float attackCooldownTimer;

    static Sprite generatedCombatSprite;

    void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        fishingController = GetComponent<FishingController>();
        equippedCombatItemName = string.IsNullOrWhiteSpace(GameSession.EquippedCombatItemName)
            ? equippedCombatItemName
            : GameSession.EquippedCombatItemName;
        pebbleAmmoCount = GameSession.PebbleAmmoCount;
        currentHealth = maxHealth;
    }

    void Start()
    {
        CreateHealthUI();
        CreateCombatSlotUI();
        RefreshHealthUI();
        RefreshCombatSlotUI();

        bool isTownScene = fishingController != null && fishingController.enableMarketArea;

        if (autoCreateCombatSpawner && !isTownScene)
        {
            CreateCombatSpawnerIfNeeded();
        }
    }

    void Update()
    {
        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            CycleCombatItem();
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TryAttack();
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth = Mathf.Max(0, currentHealth - damage);
        RefreshHealthUI();

        if (currentHealth <= 0)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void EquipCombatItem(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return;
        }

        equippedCombatItemName = itemName;
        GameSession.SetEquippedCombatItem(itemName);
        RefreshCombatSlotUI();
    }

    public bool CanAddPebbleAmmo(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        return pebbleAmmoCount + amount <= maxPebbleAmmo;
    }

    public bool TryAddPebbleAmmo(int amount)
    {
        if (!CanAddPebbleAmmo(amount))
        {
            return false;
        }

        pebbleAmmoCount += amount;
        GameSession.SetPebbleAmmoCount(pebbleAmmoCount);
        RefreshAmmoSlotUI();
        return true;
    }

    public int GetPebbleAmmoCount()
    {
        return pebbleAmmoCount;
    }

    void CycleCombatItem()
    {
        bool hasSlingshot = fishingController != null && fishingController.HasInventoryItem("Slingshot");

        if (equippedCombatItemName == "Sword")
        {
            if (hasSlingshot)
            {
                EquipCombatItem("Slingshot");
            }

            return;
        }

        EquipCombatItem("Sword");
    }

    void TryAttack()
    {
        if (attackCooldownTimer > 0f)
        {
            return;
        }

        Vector2 attackDirection = playerMovement.LastMoveDirection == Vector2.zero
            ? Vector2.down
            : playerMovement.LastMoveDirection.normalized;

        if (equippedCombatItemName == "Slingshot")
        {
            TrySlingshotAttack(attackDirection);
            return;
        }

        attackCooldownTimer = attackCooldown;
        playerMovement.StopMovementForSeconds(attackFreezeDuration);

        Vector2 attackCenter = (Vector2)transform.position + (attackDirection * attackRange);
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackCenter, attackRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
            {
                continue;
            }

            CombatEnemy enemy = hit.GetComponent<CombatEnemy>();

            if (enemy != null)
            {
                enemy.TakeDamage(attackDamage, attackDirection);
            }
        }

        StartCoroutine(SwordSwingRoutine(attackDirection));
        StartCoroutine(AttackFlashRoutine(attackCenter));
    }

    void TrySlingshotAttack(Vector2 attackDirection)
    {
        if (pebbleAmmoCount <= 0)
        {
            return;
        }

        attackCooldownTimer = attackCooldown;
        playerMovement.StopMovementForSeconds(attackFreezeDuration);
        pebbleAmmoCount--;
        GameSession.SetPebbleAmmoCount(pebbleAmmoCount);
        RefreshAmmoSlotUI();
        StartCoroutine(SlingshotShotRoutine(attackDirection));
    }

    System.Collections.IEnumerator SlingshotShotRoutine(Vector2 attackDirection)
    {
        yield return new WaitForSeconds(slingshotFireDelay);
        SpawnPebbleProjectile(attackDirection);
    }

    void SpawnPebbleProjectile(Vector2 attackDirection)
    {
        GameObject pebbleObject = new GameObject("PebbleProjectile");
        pebbleObject.transform.position = (Vector2)transform.position + (attackDirection * pebbleSpawnOffset);
        pebbleObject.transform.localScale = new Vector3(pebbleVisualScale, pebbleVisualScale, 1f);

        SpriteRenderer pebbleRenderer = pebbleObject.AddComponent<SpriteRenderer>();
        pebbleRenderer.sprite = GetOrCreateCombatSprite();
        pebbleRenderer.color = pebbleColor;
        pebbleRenderer.sortingOrder = 9;

        PebbleProjectile pebbleProjectile = pebbleObject.AddComponent<PebbleProjectile>();
        pebbleProjectile.Configure(attackDirection, pebbleProjectileSpeed, pebbleProjectileLifetime, attackDamage);
    }

    System.Collections.IEnumerator SwordSwingRoutine(Vector2 attackDirection)
    {
        GameObject swordObject = new GameObject("SwordSwing");
        swordObject.transform.position = transform.position;

        SpriteRenderer swordRenderer = swordObject.AddComponent<SpriteRenderer>();
        swordRenderer.sprite = GetOrCreateCombatSprite();
        swordRenderer.color = swordColor;
        swordRenderer.sortingOrder = 9;

        Vector3 baseDirection = new Vector3(attackDirection.x, attackDirection.y, 0f).normalized;
        if (baseDirection == Vector3.zero)
        {
            baseDirection = Vector3.down;
        }

        Vector3 swordOffset = baseDirection * (attackRange * 0.65f);
        swordObject.transform.localScale = new Vector3(swordVisualWidth, swordVisualLength, 1f);

        float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg - 90f;
        float startAngle = baseAngle - 55f;
        float endAngle = baseAngle + 55f;
        float elapsed = 0f;

        while (elapsed < swordSwingDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / swordSwingDuration);
            float currentAngle = Mathf.Lerp(startAngle, endAngle, t);

            swordObject.transform.position = transform.position + swordOffset;
            swordObject.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);
            swordRenderer.color = new Color(swordColor.r, swordColor.g, swordColor.b, Mathf.Lerp(swordColor.a, 0.25f, t));

            yield return null;
        }

        Destroy(swordObject);
    }

    System.Collections.IEnumerator AttackFlashRoutine(Vector2 attackCenter)
    {
        GameObject flashObject = new GameObject("AttackFlash");
        flashObject.transform.position = attackCenter;
        flashObject.transform.localScale = new Vector3(attackRadius * 1.5f, attackRadius * 1.5f, 1f);

        SpriteRenderer flashRenderer = flashObject.AddComponent<SpriteRenderer>();
        flashRenderer.sprite = GetOrCreateCombatSprite();
        flashRenderer.color = new Color(1f, 0.9f, 0.35f, 0.8f);
        flashRenderer.sortingOrder = 8;

        yield return new WaitForSeconds(0.08f);
        Destroy(flashObject);
    }

    void CreateHealthUI()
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

        GameObject healthObject = new GameObject("CombatHealthText");
        healthObject.transform.SetParent(canvas.transform, false);

        RectTransform healthRect = healthObject.AddComponent<RectTransform>();
        healthRect.anchorMin = new Vector2(1f, 1f);
        healthRect.anchorMax = new Vector2(1f, 1f);
        healthRect.pivot = new Vector2(1f, 1f);
        healthRect.anchoredPosition = new Vector2(-24f, -24f);
        healthRect.sizeDelta = new Vector2(180f, 40f);

        healthText = healthObject.AddComponent<TextMeshProUGUI>();
        healthText.fontSize = 24f;
        healthText.alignment = TextAlignmentOptions.Right;
        healthText.color = new Color(1f, 0.85f, 0.85f, 1f);
    }

    void RefreshHealthUI()
    {
        if (healthText == null)
        {
            return;
        }

        healthText.text = $"HP: {currentHealth}/{maxHealth}";
    }

    void CreateCombatSlotUI()
    {
        if (fishingController == null || fishingController.statusText == null)
        {
            return;
        }

        Canvas canvas = fishingController.statusText.canvas;

        if (canvas == null || combatSlotLabelText != null)
        {
            return;
        }

        GameObject panelObject = new GameObject("CombatSlotPanel");
        panelObject.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-24f, 24f);
        panelRect.sizeDelta = new Vector2(260f, 120f);

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.sprite = GetOrCreateCombatSprite();
        panelImage.color = new Color(0f, 0f, 0f, 0.45f);

        GameObject titleObject = new GameObject("CombatSlotTitle");
        titleObject.transform.SetParent(panelObject.transform, false);

        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -6f);
        titleRect.sizeDelta = new Vector2(100f, 24f);

        TMP_Text titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Combat";
        titleText.fontSize = 18f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.8f, 1f);

        GameObject slotObject = new GameObject("CombatSlot");
        slotObject.transform.SetParent(panelObject.transform, false);

        RectTransform slotRect = slotObject.AddComponent<RectTransform>();
        slotRect.anchorMin = new Vector2(0.5f, 0.5f);
        slotRect.anchorMax = new Vector2(0.5f, 0.5f);
        slotRect.pivot = new Vector2(0.5f, 0.5f);
        slotRect.anchoredPosition = new Vector2(0f, -4f);
        slotRect.sizeDelta = new Vector2(76f, 76f);

        Image slotImage = slotObject.AddComponent<Image>();
        slotImage.sprite = GetOrCreateCombatSprite();
        slotImage.color = new Color(0.18f, 0.22f, 0.26f, 0.95f);

        GameObject iconObject = new GameObject("CombatItemIcon");
        iconObject.transform.SetParent(slotObject.transform, false);

        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, 4f);
        iconRect.sizeDelta = new Vector2(14f, 46f);
        iconRect.localRotation = Quaternion.Euler(0f, 0f, 35f);

        combatSlotIconImage = iconObject.AddComponent<Image>();
        combatSlotIconImage.sprite = GetOrCreateCombatSprite();

        GameObject labelObject = new GameObject("CombatItemLabel");
        labelObject.transform.SetParent(slotObject.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0f);
        labelRect.anchorMax = new Vector2(0.5f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 4f);
        labelRect.sizeDelta = new Vector2(68f, 18f);

        combatSlotLabelText = labelObject.AddComponent<TextMeshProUGUI>();
        combatSlotLabelText.fontSize = 12f;
        combatSlotLabelText.alignment = TextAlignmentOptions.Center;
        combatSlotLabelText.enableAutoSizing = true;
        combatSlotLabelText.fontSizeMin = 8f;
        combatSlotLabelText.fontSizeMax = 12f;
        combatSlotLabelText.color = Color.white;

        GameObject ammoObject = new GameObject("AmmoSlot");
        ammoObject.transform.SetParent(panelObject.transform, false);

        RectTransform ammoRect = ammoObject.AddComponent<RectTransform>();
        ammoRect.anchorMin = new Vector2(0.5f, 0.5f);
        ammoRect.anchorMax = new Vector2(0.5f, 0.5f);
        ammoRect.pivot = new Vector2(0.5f, 0.5f);
        ammoRect.anchoredPosition = new Vector2(-88f, -4f);
        ammoRect.sizeDelta = new Vector2(76f, 76f);

        Image ammoBackground = ammoObject.AddComponent<Image>();
        ammoBackground.sprite = GetOrCreateCombatSprite();
        ammoBackground.color = new Color(0.18f, 0.22f, 0.26f, 0.95f);

        GameObject ammoIconObject = new GameObject("AmmoIcon");
        ammoIconObject.transform.SetParent(ammoObject.transform, false);

        RectTransform ammoIconRect = ammoIconObject.AddComponent<RectTransform>();
        ammoIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        ammoIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        ammoIconRect.pivot = new Vector2(0.5f, 0.5f);
        ammoIconRect.anchoredPosition = new Vector2(0f, 6f);
        ammoIconRect.sizeDelta = new Vector2(26f, 26f);

        ammoSlotIconImage = ammoIconObject.AddComponent<Image>();
        ammoSlotIconImage.sprite = GetOrCreateCombatSprite();
        ammoSlotIconImage.color = new Color(0.72f, 0.72f, 0.72f, 1f);

        GameObject ammoLabelObject = new GameObject("AmmoLabel");
        ammoLabelObject.transform.SetParent(ammoObject.transform, false);

        RectTransform ammoLabelRect = ammoLabelObject.AddComponent<RectTransform>();
        ammoLabelRect.anchorMin = new Vector2(0.5f, 0f);
        ammoLabelRect.anchorMax = new Vector2(0.5f, 0f);
        ammoLabelRect.pivot = new Vector2(0.5f, 0f);
        ammoLabelRect.anchoredPosition = new Vector2(0f, 4f);
        ammoLabelRect.sizeDelta = new Vector2(68f, 24f);

        ammoSlotLabelText = ammoLabelObject.AddComponent<TextMeshProUGUI>();
        ammoSlotLabelText.fontSize = 12f;
        ammoSlotLabelText.alignment = TextAlignmentOptions.Center;
        ammoSlotLabelText.enableAutoSizing = true;
        ammoSlotLabelText.fontSizeMin = 8f;
        ammoSlotLabelText.fontSizeMax = 12f;
        ammoSlotLabelText.color = Color.white;
    }

    void RefreshCombatSlotUI()
    {
        if (combatSlotLabelText != null)
        {
            combatSlotLabelText.text = equippedCombatItemName;
        }

        if (combatSlotIconImage != null)
        {
            combatSlotIconImage.color = combatSlotHighlightColor;
        }

        RefreshAmmoSlotUI();
    }

    void RefreshAmmoSlotUI()
    {
        if (ammoSlotLabelText != null)
        {
            ammoSlotLabelText.text = $"Pebbles\n{pebbleAmmoCount}/{maxPebbleAmmo}";
        }

        if (ammoSlotIconImage != null)
        {
            ammoSlotIconImage.color = pebbleAmmoCount > 0
                ? new Color(0.82f, 0.82f, 0.82f, 1f)
                : new Color(0.36f, 0.36f, 0.36f, 1f);
        }
    }

    void CreateCombatSpawnerIfNeeded()
    {
        CombatSpawner existingSpawner = FindFirstObjectByType<CombatSpawner>();

        if (existingSpawner != null)
        {
            existingSpawner.enemyPlaceholderSprite = enemyPlaceholderSprite;
            return;
        }

        GameObject spawnerObject = new GameObject("CombatSpawner");
        CombatSpawner combatSpawner = spawnerObject.AddComponent<CombatSpawner>();
        combatSpawner.enemyPlaceholderSprite = enemyPlaceholderSprite;
    }

    Sprite GetOrCreateCombatSprite()
    {
        if (generatedCombatSprite != null)
        {
            return generatedCombatSprite;
        }

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        generatedCombatSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        return generatedCombatSprite;
    }
}
