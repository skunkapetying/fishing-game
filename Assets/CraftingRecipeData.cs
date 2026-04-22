using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class CraftingIngredient
{
    public string fishName;
    public int count = 1;
}

[System.Serializable]
public class WorldResourceIngredient
{
    public WorldResourceType resourceType;
    public int count = 1;
}

[CreateAssetMenu(fileName = "CraftingRecipe", menuName = "Fishing Game/Crafting Recipe")]
public class CraftingRecipeData : ScriptableObject
{
    public string recipeName;
    public bool isSelfCraftable;
    [TextArea(2, 4)]
    public string description;
    public string craftedItemName;
    public Sprite craftedItemSprite;
    public bool equipOnCraft;
    public int coinCost;
    public CraftingIngredient[] fishIngredients;
    public WorldResourceIngredient[] resourceIngredients;
    public bool outputsPebbleAmmo;
    public int ammoAmount;
}

public static class CraftingRecipeLibrary
{
    static CraftingRecipeData[] defaultRecipes;

    public static CraftingRecipeData[] GetRecipes(CraftingRecipeData[] explicitRecipes = null)
    {
        List<CraftingRecipeData> resolvedRecipes = new List<CraftingRecipeData>();

        if (explicitRecipes != null)
        {
            foreach (CraftingRecipeData recipe in explicitRecipes)
            {
                if (recipe != null)
                {
                    resolvedRecipes.Add(recipe);
                }
            }
        }

        if (resolvedRecipes.Count == 0)
        {
            CraftingRecipeData[] resourceRecipes = Resources.LoadAll<CraftingRecipeData>("CraftingRecipes");

            foreach (CraftingRecipeData recipe in resourceRecipes)
            {
                if (recipe != null)
                {
                    resolvedRecipes.Add(recipe);
                }
            }
        }

        if (resolvedRecipes.Count == 0)
        {
            resolvedRecipes.AddRange(GetDefaultRecipes());
        }

        return resolvedRecipes.ToArray();
    }

    static CraftingRecipeData[] GetDefaultRecipes()
    {
        if (defaultRecipes != null)
        {
            return defaultRecipes;
        }

        CraftingRecipeData slingshotRecipe = ScriptableObject.CreateInstance<CraftingRecipeData>();
        slingshotRecipe.name = "DefaultSlingshotRecipe";
        slingshotRecipe.recipeName = "Slingshot";
        slingshotRecipe.isSelfCraftable = true;
        slingshotRecipe.description = "A simple ranged weapon made from two sturdy sticks.";
        slingshotRecipe.craftedItemName = "Slingshot";
        slingshotRecipe.equipOnCraft = true;
        slingshotRecipe.coinCost = 0;
        slingshotRecipe.resourceIngredients = new[]
        {
            new WorldResourceIngredient { resourceType = WorldResourceType.Twig, count = 2 }
        };
        slingshotRecipe.hideFlags = HideFlags.HideAndDontSave;

        CraftingRecipeData pebblesRecipe = ScriptableObject.CreateInstance<CraftingRecipeData>();
        pebblesRecipe.name = "DefaultPebblesRecipe";
        pebblesRecipe.recipeName = "Pebbles";
        pebblesRecipe.isSelfCraftable = true;
        pebblesRecipe.description = "Chip down a pile of rocks into slingshot ammo.";
        pebblesRecipe.craftedItemName = "Pebbles";
        pebblesRecipe.equipOnCraft = false;
        pebblesRecipe.coinCost = 0;
        pebblesRecipe.outputsPebbleAmmo = true;
        pebblesRecipe.ammoAmount = 20;
        pebblesRecipe.resourceIngredients = new[]
        {
            new WorldResourceIngredient { resourceType = WorldResourceType.Rock, count = 10 }
        };
        pebblesRecipe.hideFlags = HideFlags.HideAndDontSave;

        defaultRecipes = new[] { slingshotRecipe, pebblesRecipe };
        return defaultRecipes;
    }
}
