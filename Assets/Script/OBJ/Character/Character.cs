using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Character : OBJ
{
    public  Character           Enemy;
    private CharacterType       _type = CharacterType.None;
    public  CharacterAttribute  Attribute;
    public  CharacterData       Data;
    public  List<CardAttribute> AllPokers => Attribute.HandCards;

    public bool   IsPlayer      => _type == CharacterType.Player;
    public bool   IsNpc         => _type == CharacterType.Npc;
    public bool   IsBoss        => _type == CharacterType.Boss;
    public string CharacterName => Attribute.CharacterName;

    public ActionType ActionType
    {
        get => Attribute.ActionType;
        set => Attribute.ActionType = value;
    }

    public bool HasActed
    {
        get => Attribute.HasActed;
        set => Attribute.HasActed = value;
    }

    public int CurrentBet => Attribute.CurrentBet;

    public int WantToBet
    {
        get => Attribute.WantToBet;
        set => Attribute.WantToBet = value;
    }

    public int  Chips       => Attribute.Chips;
    public int  DiceCount   => Attribute.DiceCount;
    public bool HasUsedDice => Attribute.HasUsedDice;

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
                    if (o == CharacterType.None) Debug.LogException(new Exception("当前角色数据出问题了,请检查表格"));

                    return _type;
                }
            }

            return _type;
        }
    }

    public void CharacterInit(CharacterData characterData)
    {
        Data = characterData;
        Debug.Log($"{CType.ToString()},角色初始化");
        Attribute = new CharacterAttribute();
        Attribute.Init(Data, this);
        DontDestroyOnLoad(gameObject);
        EventListener();
    }

    protected override void EventListener()
    {
        Event.CharacterConnectEnemy.AddListener(ConnectEnemy);
    }

    private void ConnectEnemy(Character enemy)
    {
        Enemy = enemy;
        Attribute.SetEnemy(Enemy.Attribute);
    }
}