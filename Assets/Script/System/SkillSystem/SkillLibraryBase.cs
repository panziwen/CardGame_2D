using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public abstract partial class SkillLibrary
{
    private static readonly Dictionary<string, Type> SkillTypeCache = new();

    public static Skill GenSKillByCellName(string cellName)
    {
        var skillCellData = DBTool.GetSkillData(cellName);
        if (skillCellData == null)
            return null;

        return GenSKillByCellName(skillCellData);
    }

    public static Skill GenSKillByCellName(SkillData skillData)
    {
        if (skillData == null)
            return null;

        var skillClass = GetSkillClassTypeByName(skillData.f_SkillName);
        if (skillClass != null)
            try
            {
                var skill = Activator.CreateInstance(skillClass) as Skill;
                return skill;
            }
            catch (Exception e)
            {
                Debug.LogError($"实例化Skill失败: {skillData.f_SkillName}. Error: {e.Message}");
            }

        return null;
    }

    public static bool HasSkillImplementation(SkillData skillData)
    {
        if (skillData                                                == null) return false;
        return GetSkillClassTypeByName(skillData.f_SkillName, false) != null;
    }

    private static Type GetSkillClassTypeByName(string skillName)
    {
        return GetSkillClassTypeByName(skillName, true);
    }

    private static Type GetSkillClassTypeByName(string skillName, bool logIfMissing)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            if (logIfMissing)
                Debug.LogError("传入的SkillName为空！");
            return null;
        }

        if (SkillTypeCache.TryGetValue(skillName, out var cachedType)) return cachedType;

        // 先尝试从 SkillLibrary 的内部类中查找
        var result = typeof(SkillLibrary).GetNestedType(skillName,
                                                        BindingFlags.Public   | BindingFlags.NonPublic |
                                                        BindingFlags.Instance | BindingFlags.DeclaredOnly);

        // 如果内部类没找到，尝试在当前程序集中查找同名的类
        if (result == null) result = Assembly.GetExecutingAssembly().GetType(skillName);

        if (result != null)
            SkillTypeCache[skillName] = result;
        else if (logIfMissing)
            Debug.LogError($"对于输入的卡牌名称【{skillName}】，未能找到对应的Skill类！");

        return result;
    }
}
