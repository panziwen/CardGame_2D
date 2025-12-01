using System.Linq;
using UnityEngine;

public static class ToolBag
{
    public static string CharacterIconPath             = "Image/Character/";
    public static string CharacterVerticalPaintingPath = $"{CharacterIconPath}VerticalPainting/";
    public static string CharacterHeadPath             = $"{CharacterIconPath}Head/";


    public static Sprite GetCharacterImage(string iconName)
    {
        // 一次性获得所有Sprite（仅当前目录，不会递归子文件夹）
        var sprites = Resources.LoadAll<Sprite>($"{CharacterVerticalPaintingPath}{iconName}");
        if (sprites.Length == 0 || sprites == null)
        {
            return Resources.Load<Sprite>($"{CharacterIconPath}Default");
        }

        // 查找文件名等于iconName的Sprite（自动忽略文件夹内的，只有当前目录下会被加载）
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
}