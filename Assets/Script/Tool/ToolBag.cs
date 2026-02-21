using System.Linq;
using UnityEngine;

public static class ToolBag
{
    public static string CharacterIconPath             = "Image/Character/";
    public static string CharacterVerticalPaintingPath = $"{CharacterIconPath}VerticalPainting/";
    public static string CharacterHeadPath             = $"{CharacterIconPath}Head/";

    public static Sprite GetCharacterImage(string iconName)
    {
        var sprites = Resources.LoadAll<Sprite>($"{CharacterVerticalPaintingPath}{iconName}");
        if (sprites.Length == 0 || sprites == null)
        {
            return Resources.Load<Sprite>($"{CharacterIconPath}Default");
        }

        return sprites.FirstOrDefault(sprite => sprite.name == iconName);
    }

    public static Sprite GetCharacterHeadImage(string iconName)
    {
        var sprites = Resources.LoadAll<Sprite>($"{CharacterHeadPath}{iconName}_Head");
        if (sprites.Length == 0 || sprites == null)
        {
            return Resources.Load<Sprite>($"{CharacterIconPath}Default_Head");
        }

        return sprites.FirstOrDefault(sprite => sprite.name == $"{iconName}_Head");
    }

    public static Sprite GetDiceTypeSprite(DiceType diceType)
    {
        var dataSet = AllGameUseDataSet.I;
        if (dataSet == null)
        {
            Debug.LogError("[ToolBag] AllGameUseDataSet is null. Cannot resolve dice sprite.");
            return null;
        }

        var sprite = dataSet.GetDiceTypeSprite(diceType);
        if (sprite != null) return sprite;

        Debug.LogWarning($"[ToolBag] Dice sprite not configured in AllGameUseDataSet for {diceType}.");
        return null;
    }
}
