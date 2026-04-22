using UnityEngine;

public enum FishRarity
{
    Common,
    Uncommon,
    Rare
}

[System.Serializable]
public enum HookType
{
    Simple,
    Barbed
}

[System.Serializable]
public class FishData
{
    public string fishName;
    public int sellValue;
    public FishRarity rarity;
    public HookType preferredHook;
}
