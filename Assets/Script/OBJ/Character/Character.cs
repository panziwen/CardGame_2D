using System;
using System.Linq;
using UnityEditor.Localization.Plugins.XLIFF.V20;
using UnityEngine;

public class Character : OBJ
{
    public    CharacterData    Data;
    public    Character        Enemy;
    public    CharacterPackage Attribute;
    protected TableSystem      tableSystem;
    private   CharacterType    _type = CharacterType.None;

    public CharacterType CType
    {
        get
        {
            if (_type == CharacterType.None)
            {
                var data = CSharpExpand.EnumToList<CharacterType>();
                foreach (var o in data.Where(o => o.ToString() == Data.f_CharacterType))
                {
                    _type = o;
                    if (o == CharacterType.None)
                    {
                        Debug.LogException(new Exception("当前角色数据出问题了,请检查表格"));
                    }

                    return _type;
                }
            }

            return _type;
        }
    }

    public virtual void CharacterInit(string CharacterName, AISystem _aiSystem, TableSystem _tableSystem)
    {
        tableSystem =   _tableSystem;
        Data        ??= CharacterData.GetData(CharacterName);
        //node 
        Debug.Log($"{CType.ToString()},角色初始化");
        Attribute = new CharacterPackage(_aiSystem);
        Attribute.Init(Data, this);
    }

    public virtual void ConnectEnemy(Character enemy)
    {
        Enemy = enemy;
        Attribute.SetEnemy(Enemy.Attribute);
    }

    //node 重写抽卡和打卡逻辑
    // public void DrawCard(CardType type = CardType.Poker)
    // {
    //     tableSystem.CardSystem.DrawCard(this, type);
    // }
    // public void PushCard(CardType type = CardType.Poker)
    // {
    //     // tableSystem.SetCards();
    //     tableSystem.CardSystem.PushCard(this, type);
    //
    // }
}