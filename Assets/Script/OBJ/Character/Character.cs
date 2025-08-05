using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Character : OBJ
{
    public  Character        Enemy;
    private CharacterType    _type = CharacterType.None;
    public  CharacterPackage Attribute;
    public  CharacterData    Data;

    protected TableSystem       TableSystem;
    public    List<CardPackage> AllPokers => Attribute.HandCards;

    // protected TableView         Table      => TableSystem.Table;//node 如果有用再开
    protected CardSystem CardSystem    => TableSystem.CardSystem;
    protected DiceSystem DiceSystem    => TableSystem.DiceSystem;
    public    bool       IsPlayer      => _type == CharacterType.Player;
    public    bool       IsNpc         => _type == CharacterType.Npc;
    public    bool       IsBoss        => _type == CharacterType.Boss;
    public    string     CharacterName => Attribute.CharacterName;

    public bool HasActed
    {
        get => Attribute.HasActed;
        set => Attribute.HasActed = value;
    }

    public bool HasFolded
    {
        get => Attribute.HasFolded;
        set => Attribute.HasFolded = value;
    }

    public bool IsAllIn
    {
        get => Attribute.IsAllIn;
        set => Attribute.IsAllIn = value;
    }


    public int CurrentBet => Attribute.CurrentBet;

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

    public void CharacterInit(CharacterData characterData, AISystem aiSystem, TableSystem tableSystem,
                              EventCenter   globalEventCenter)
    {
        Init(globalEventCenter);
        TableSystem = tableSystem;
        Data        = characterData;
        //node 
        Debug.Log($"{CType.ToString()},角色初始化");
        Attribute = new CharacterPackage(aiSystem);
        Attribute.Init(Data, this);
    }

    public void CharacterInit(string      CID, AISystem aiSystem, TableSystem tableSystem,
                              EventCenter globalEventCenter)
    {
        Init(globalEventCenter);
        TableSystem =   tableSystem;
        Data        ??= DBTool.GetCharacterData(CID);
        //node 
        Debug.Log($"{CType.ToString()},角色初始化");
        Attribute = new CharacterPackage(aiSystem);
        Attribute.Init(Data, this);
    }

    public virtual void ConnectEnemy(Character enemy)
    {
        Enemy = enemy;
        Attribute.SetEnemy(Enemy.Attribute);
    }

    public void DrawCard(int number = 1, CardType type = CardType.Poker)
    {
        if (type == CardType.Poker)
        {
            var card = CardSystem.DrawCards(number);
            if (card is { Count: > 0 })
            {
                Attribute.AddCardsToHand(card);
                var b = BelongTo.No;
                if (IsPlayer)
                    b                       = BelongTo.Player;
                else if (IsNpc || IsBoss) b = BelongTo.Npc;

                TableSystem.SetCards(card, b);
                if (IsPlayer) _GlobalEventCenter.PlayerDrawCard.Invoke();

                if (IsNpc) _GlobalEventCenter.NpcDrawCard.Invoke();
            }
        }
    }

    public void PushAllPoker()
    {
        foreach (var o in AllPokers.Where(d => d.Parent.CardFont._isFaceUp == false)) CardSystem.PushCard(o);
    }

    public void ModifyChips(int delta)
    {
        Attribute.ModifyChips(delta);
    }

    public void PushCard(CardCell card)
    {
        if (card != null) CardSystem.PushCard(card);
    }
}