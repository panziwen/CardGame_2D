using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public static class ToolBag
{
    private static AllGameUseDataSet _allGameUseDataSet;

    public static string CharacterIconPath             = "Image/Character/";
    public static string CharacterVerticalPaintingPath = $"{CharacterIconPath}VerticalPainting/";
    public static string CharacterHeadPath             = $"{CharacterIconPath}Head/";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInjectedReferences()
    {
        _allGameUseDataSet = null;
    }

    public static void Configure(AllGameUseDataSet allGameUseDataSet)
    {
        _allGameUseDataSet = allGameUseDataSet;
    }

    public static Sprite GetCharacterImage_ByID(string iconName)
    {
        var sprites = Resources.LoadAll<Sprite>($"{CharacterVerticalPaintingPath}{iconName}");
        if (sprites.Length == 0 || sprites == null) return Resources.Load<Sprite>($"{CharacterIconPath}Default");

        return sprites.FirstOrDefault(sprite => sprite.name == iconName);
    }

    public static Sprite GetCharacterHeadImage(string iconName)
    {
        var sprites = Resources.LoadAll<Sprite>($"{CharacterHeadPath}{iconName}_Head");
        if (sprites.Length == 0 || sprites == null) return Resources.Load<Sprite>($"{CharacterIconPath}Default_Head");

        return sprites.FirstOrDefault(sprite => sprite.name == $"{iconName}_Head");
    }

    public static Sprite GetDiceTypeSprite(DiceType diceType)
    {
        return GetDiceTypeSprite(_allGameUseDataSet, diceType);
    }

    public static Sprite GetDiceTypeSprite(AllGameUseDataSet dataSet, DiceType diceType)
    {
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

    public static void SetButtonLabel(TitleBtn btn, string text)
    {
        if (btn?.Text == null) return;
        btn.Text.text = text;
    }

    public static void Bind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
        button.self.onClick.AddListener(action);
    }

    public static void Unbind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
    }
}
