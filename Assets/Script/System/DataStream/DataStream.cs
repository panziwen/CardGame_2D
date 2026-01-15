using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public class DataStream : CustomSingleton<DataStream>
{
    public GameState          CurrentState = GameState.NotStarted;
    public EventCenter        EventCenter  = new EventCenter();
    public Character          Player;
    public CharacterAttribute PlayerAtt => Player.Attribute;

    public Character          Npc;
    public CharacterAttribute NpcAtt => Npc.Attribute;

    public List<(Suits suit, int number)> publicCardsState =>
        CurGameSaveData.PublicCard.Select(o => (o.Suits, o.Number)).ToList();

    public bool CanContinueThisGame =>
        PlayerAtt.Chips >= CurGameSaveData.BigBlind && NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public bool NextState      => PlayerAtt.HasActed && NpcAtt.HasActed && PlayerAtt.CurrentBet == NpcAtt.CurrentBet;
    public int  CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    [HideInInspector] public SaveSystemClass.CurGameSaveData CurGameSaveData = new SaveSystemClass.CurGameSaveData();

    [HideInInspector] public SaveSystemClass.CharacterSaveData _playerSaveData;
    [HideInInspector] public SaveSystemClass.CharacterSaveData _npcSaveData;

    public SaveSystemClass.CharacterSaveData PlayerSaveData
    {
        get
        {
            _playerSaveData ??= new SaveSystemClass.CharacterSaveData();

            return _playerSaveData;
        }
        set => _playerSaveData = value;
    }

    public SaveSystemClass.CharacterSaveData NpcSaveData
    {
        get
        {
            _npcSaveData ??= new SaveSystemClass.CharacterSaveData();

            return _npcSaveData;
        }
        set => _npcSaveData = value;
    }

    [HideInInspector]
    public SaveSystemClass.GameSettingSaveData GameSetting = new SaveSystemClass.GameSettingSaveData();

    public void Init()
    {
        EventListener();
    }

    public void CreateCharacterSaveData(bool isPlayer)
    {
        if (isPlayer)
        {
            PlayerSaveData = new SaveSystemClass.CharacterSaveData();
        }
        else
        {
            NpcSaveData = new SaveSystemClass.CharacterSaveData();
        }
    }

    public void SetCharacter(Character characterData)
    {
        if (characterData.IsPlayer)
        {
            if (Player == null)
            {
                Player = characterData;
                PlayerSaveData.SetData(characterData);
                CurGameSaveData.PlayerSaveData = PlayerSaveData;
                SaveSystemSever.I.Save();
            }
            else
            {
                //todo
            }
        }
        else
        {
            if (Npc == null)
            {
                Npc = characterData;
                NpcSaveData.SetData(characterData);
                CurGameSaveData.NpcSaveData = NpcSaveData;
                PlayerSaveData.AddHistory(NpcSaveData.CharacterName);
                NpcSaveData.AddHistory(PlayerSaveData.CharacterName);
                SaveSystemSever.I.Save();
            }
            else
            {
                //todo
            }
        }
    }

    public void SetCardInHand(CardAttribute cardAttribute)
    {
        if (cardAttribute.Parent.owner is BelongTo.Player or BelongTo.Npc)
        {
            AddCardInHand(cardAttribute.Suit, cardAttribute.NumberInt, cardAttribute.Parent.owner == BelongTo.Player);
        }
        else
        {
            AddPublicCard(cardAttribute);
        }
    }

    private void AddCardInHand(Suits suit, int card, bool player)
    {
        if (player)
        {
            PlayerSaveData.CardInHand.Add(new SaveSystemClass.CardInHand()
            {
                Suits  = suit,
                Number = card,
            });
        }
        else
        {
            NpcSaveData.CardInHand.Add(new SaveSystemClass.CardInHand()
            {
                Suits  = suit,
                Number = card,
            });
        }
    }

    private void AddPublicCard(CardAttribute card)
    {
        CurGameSaveData.PublicCard.Add(new SaveSystemClass.CardInHand()
        {
            Suits  = card.Suit,
            Number = card.NumberInt,
        });
    }

    public void AddPublicDice(DiceAttribute dice)
    {
        CurGameSaveData.PublicDicePool.Add(new SaveSystemClass.DiceInHand()
        {
            DiceType = dice.DiceType,
        });
    }

    public void RemovePublicDice(DiceAttribute dice)
    {
        var data = CurGameSaveData.PublicDicePool.FindAll(d => d.DiceType == dice.DiceType);
        if (data.Count == 0)
        {
            Debug.LogException(new Exception($"存档中无{dice.DiceType}的骰子,请检查代码"));
            return;
        }

        if (data.Count == 1)
        {
            CurGameSaveData.PublicDicePool.Remove(data);
            return;
        }

        CurGameSaveData.PublicDicePool.Remove(data.RandomList().FirstOrDefault());
    }

    public void AddCharacterDice(bool player, DiceAttribute dice)
    {
        if (player)
        {
            PlayerSaveData.DiceInHand.Add(new SaveSystemClass.DiceInHand()
            {
                DiceType = dice.DiceType,
            });
        }
        else
        {
            NpcSaveData.DiceInHand.Add(new SaveSystemClass.DiceInHand()
            {
                DiceType = dice.DiceType,
            });
        }
    }

    public void RemoveCharacterDice(bool player, DiceAttribute dice)
    {
        var curDice = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        if (curDice.Count == 0) return;
        var data = curDice.FindAll(d => d.DiceType == dice.DiceType);
        switch (data.Count)
        {
            case 0:
                Debug.LogException(new Exception($"存档中无{dice.DiceType}的骰子,请检查代码"));
                return;
            case 1:
                curDice.Remove(data);
                return;
            default:
                curDice.Remove(data.RandomList().FirstOrDefault());
                break;
        }
    }

    private void EventListener()
    {
        EventCenter.DS_CurGameSaveDataReset.AddListener(CurGameSaveData.Init);
    }
}