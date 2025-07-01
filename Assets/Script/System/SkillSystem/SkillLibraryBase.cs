using System;
using System.Reflection;
using ExcleTool;
using UnityEngine;

public abstract partial class SkillLibrary
{
    public static Skill GenSKillByCellName(string cellName)
    {
        var skillCellData = SkillData.GetData(cellName);
        if (skillCellData == null)
        {
            // Debug.LogException(new Exception("找不到" + cellName + "表格"));
            return null;
        }

        if (string.IsNullOrEmpty(cellName))
        {
            Debug.LogException(new Exception("找不到" + skillCellData.f_SkillName + " 的skill"));
            return null;
        }

        var skillClass = GetSkillClassTypeByName(cellName);
        if (skillClass != null)
        {
            var skill = Activator.CreateInstance(skillClass) as Skill;
            skill.SetEventCenter(GameManager.I.EventCenter); //node 这个得调整 先放着
            return skill;
        }

        Debug.LogError("找不到对应的Skill类:" + cellName);
        return null;
    }

    public static Skill GenSKillByCellName(SkillData skillData)
    {
        if (skillData == null)
        {
            // Debug.LogException(new Exception("找不到" + cellName + "表格"));
            return null;
        }

        var skillClass = GetSkillClassTypeByName(skillData.f_SkillName);
        if (skillClass != null)
        {
            var skill = Activator.CreateInstance(skillClass) as Skill;
            skill.SetEventCenter(GameManager.I.EventCenter); //node 这个得调整 先放着
            return skill;
        }

        Debug.LogError("找不到对应的Skill类:" + skillData.f_SkillName);
        return null;
    }

    private static Type GetSkillClassTypeByName(string skillName)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            Debug.LogError($"传入的SKillName为空！");
            return null;
        }

        Type result =
            typeof(SkillLibrary).GetNestedType(skillName,
                                               BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                               BindingFlags.DeclaredOnly);
        if (result == null)
        {
            Debug.LogError($"对于输入的卡牌名称【{skillName}】，在RuneIndex的内部类中没有找到同名的类！");
        }

        return result;
    }
}