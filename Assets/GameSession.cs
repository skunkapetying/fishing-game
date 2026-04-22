using System.Collections.Generic;

public static class GameSession
{
    public static bool HasState { get; private set; }

    public static int TotalCoins { get; private set; }
    public static int TotalFishCaught { get; private set; }
    public static int RockCount { get; private set; }
    public static int TwigCount { get; private set; }
    public static int PebbleAmmoCount { get; private set; }
    public static HookType SelectedHook { get; private set; } = HookType.Simple;
    public static string EquippedCombatItemName { get; private set; } = "Sword";
    public static readonly List<string> RecentCatches = new List<string>();
    public static readonly List<FishData> InventoryFish = new List<FishData>();
    public static readonly List<string> InventoryItems = new List<string>();
    public static readonly List<WorldResourceStack> InventoryResources = new List<WorldResourceStack>();
    public static readonly List<string> CraftedItems = new List<string>();

    public static void SaveState(
        int totalCoins,
        int totalFishCaught,
        HookType selectedHook,
        List<string> recentCatches,
        List<FishData> inventoryFish,
        List<string> inventoryItems,
        List<WorldResourceStack> inventoryResources)
    {
        HasState = true;
        TotalCoins = totalCoins;
        TotalFishCaught = totalFishCaught;
        SelectedHook = selectedHook;

        RecentCatches.Clear();
        InventoryFish.Clear();
        InventoryItems.Clear();
        InventoryResources.Clear();

        if (recentCatches != null)
        {
            RecentCatches.AddRange(recentCatches);
        }

        if (inventoryFish != null)
        {
            foreach (FishData fish in inventoryFish)
            {
                InventoryFish.Add(CloneFish(fish));
            }
        }

        if (inventoryItems != null)
        {
            InventoryItems.AddRange(inventoryItems);
        }

        if (inventoryResources != null)
        {
            foreach (WorldResourceStack stack in inventoryResources)
            {
                InventoryResources.Add(CloneResourceStack(stack));
            }
        }

        SyncResourceCountsFromInventory();
    }

    public static FishData CloneFish(FishData fish)
    {
        if (fish == null)
        {
            return null;
        }

        return new FishData
        {
            fishName = fish.fishName,
            sellValue = fish.sellValue,
            rarity = fish.rarity,
            preferredHook = fish.preferredHook
        };
    }

    public static WorldResourceStack CloneResourceStack(WorldResourceStack stack)
    {
        if (stack == null)
        {
            return null;
        }

        return new WorldResourceStack
        {
            resourceType = stack.resourceType,
            count = stack.count
        };
    }

    public static void SetEquippedCombatItem(string itemName)
    {
        if (!string.IsNullOrWhiteSpace(itemName))
        {
            EquippedCombatItemName = itemName;
        }
    }

    public static void SetPebbleAmmoCount(int amount)
    {
        PebbleAmmoCount = amount < 0 ? 0 : amount;
    }

    public static void AddCraftedItem(string itemName)
    {
        if (!string.IsNullOrWhiteSpace(itemName))
        {
            CraftedItems.Add(itemName);
        }
    }

    public static void SyncResourceCountsFromInventory()
    {
        RockCount = 0;
        TwigCount = 0;

        foreach (WorldResourceStack stack in InventoryResources)
        {
            if (stack == null)
            {
                continue;
            }

            switch (stack.resourceType)
            {
                case WorldResourceType.Rock:
                    RockCount += stack.count;
                    break;

                case WorldResourceType.Twig:
                    TwigCount += stack.count;
                    break;
            }
        }
    }

    public static int GetResourceCount(WorldResourceType resourceType)
    {
        return resourceType switch
        {
            WorldResourceType.Rock => RockCount,
            WorldResourceType.Twig => TwigCount,
            _ => 0
        };
    }

    public static void AddResource(WorldResourceType resourceType, int amount = 1)
    {
        if (amount <= 0)
        {
            return;
        }

        switch (resourceType)
        {
            case WorldResourceType.Rock:
                RockCount += amount;
                break;

            case WorldResourceType.Twig:
                TwigCount += amount;
                break;
        }
    }

    public static bool TryConsumeResource(WorldResourceType resourceType, int amount = 1)
    {
        if (amount <= 0)
        {
            return true;
        }

        int currentCount = GetResourceCount(resourceType);

        if (currentCount < amount)
        {
            return false;
        }

        switch (resourceType)
        {
            case WorldResourceType.Rock:
                RockCount -= amount;
                break;

            case WorldResourceType.Twig:
                TwigCount -= amount;
                break;
        }

        return true;
    }
}

[System.Serializable]
public class WorldResourceStack
{
    public WorldResourceType resourceType;
    public int count = 1;
}
