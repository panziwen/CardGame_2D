using System.Linq;
using UnityEngine;

public static class ToolBag
{
    public static string CharacterIconPath = "Image/Character/";
    public static string PlayerIconPath    = $"{CharacterIconPath}Player/";
    public static string NpcIconPath       = $"{CharacterIconPath}Npc/";

    public static Sprite GetPlayerImage(string iconName)
    {
        var sprite = Resources.Load<Sprite>($"{PlayerIconPath}{iconName}");
        if (sprite == null)
        {
            sprite = GetCharacterImage(iconName);
        }

        return sprite;
    }

    public static Sprite GetNpcImage(string iconName)
    {
        var sprite = Resources.Load<Sprite>($"{NpcIconPath}{iconName}");
        if (sprite == null)
        {
            sprite = GetCharacterImage(iconName);
        }

        return sprite;
    }

    public static Sprite GetCharacterImage(string iconName)
    {
        // 一次性获得所有Sprite（仅当前目录，不会递归子文件夹）
        var sprites = Resources.LoadAll<Sprite>(CharacterIconPath);

        // 查找文件名等于iconName的Sprite（自动忽略文件夹内的，只有当前目录下会被加载）
        return sprites.FirstOrDefault(sprite => sprite.name == iconName);
    }
}