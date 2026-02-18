using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public class DataStream : CustomSingleton<DataStream>
{
    public GameState          CurrentState = GameState.NotStarted;
    public EventCenter        EventCenter  = new EventCenter();
    public CharacterAttribute CurrentTurnActor { get; private set; }
    public Character          Player;
    public CharacterAttribute PlayerAtt => Player?.Attribute;

    public Character          Npc;
    public CharacterAttribute NpcAtt => Npc?.Attribute;

    public List<(Suits suit, int number)> publicCardsState =>
        CurGameSaveData.PublicCard.Select(o => (o.Suits, o.Number)).ToList();

    public bool CanContinueThisGame =>
        PlayerAtt != null &&
        NpcAtt != null &&
        PlayerAtt.Chips >= CurGameSaveData.BigBlind &&
        NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public bool NextState =>
        PlayerAtt != null &&
        NpcAtt != null &&
        PlayerAtt.HasActed &&
        NpcAtt.HasActed &&
        PlayerAtt.CurrentBet == NpcAtt.CurrentBet;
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

    public void SetCurrentTurnActor(CharacterAttribute actor)
    {
        CurrentTurnActor = actor;
    }

    public bool IsCurrentTurnActor(CharacterAttribute actor)
    {
        return actor != null && actor == CurrentTurnActor;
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
        if (characterData == null) return;

        if (characterData.IsPlayer)
        {
            Player = characterData;
            PlayerSaveData.SetData(characterData);
            CurGameSaveData.PlayerSaveData = PlayerSaveData;
        }
        else
        {
            Npc = characterData;
            NpcSaveData.SetData(characterData);
            CurGameSaveData.NpcSaveData = NpcSaveData;
        }

        SyncCharacterHistory();
        SaveSystemSever.I.Save();
    }

    private void SyncCharacterHistory()
    {
        AddHistoryIfMissing(PlayerSaveData, NpcSaveData);
        AddHistoryIfMissing(NpcSaveData, PlayerSaveData);
    }

    private static void AddHistoryIfMissing(SaveSystemClass.CharacterSaveData source, SaveSystemClass.CharacterSaveData target)
    {
        if (source == null || target == null || string.IsNullOrWhiteSpace(target.CharacterName)) return;
        if (source.History.Contains(target.CharacterName)) return;
        source.AddHistory(target.CharacterName);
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
        if (CurGameSaveData.PublicDicePool.Any(d => d.DiceType == dice.DiceType))
        {
            // 避免重复添加相同的骰子引用，或者根据业务逻辑处理
        }

        CurGameSaveData.PublicDicePool.Add(new SaveSystemClass.DiceInHand()
        {
            DiceType = dice.DiceType,
        });
    }

    public void RemovePublicDice(DiceAttribute dice)
    {
        var data = CurGameSaveData.PublicDicePool.FirstOrDefault(d => d.DiceType == dice.DiceType);
        if (data == null)
        {
            Debug.LogError($"存档中无{dice.DiceType}的骰子,请检查代码");
            return;
        }

        CurGameSaveData.PublicDicePool.Remove(data);
    }

    public void AddCharacterDice(bool player, DiceAttribute dice)
    {
        var diceList = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        diceList.Add(new SaveSystemClass.DiceInHand()
        {
            DiceType = dice.DiceType,
        });
    }

    public void RemoveCharacterDice(bool player, DiceAttribute dice)
    {
        var curDice = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        if (curDice.Count == 0) return;
        var data = curDice.FirstOrDefault(d => d.DiceType == dice.DiceType);
        if (data == null)
        {
            Debug.LogException(new Exception($"存档中无{dice.DiceType}的骰子,请检查代码"));
            return;
        }

        curDice.Remove(data);
    }

    private void DestroyCharacterOBJ()
    {
        if (Player != null)
        {
            Destroy(Player.gameObject);
            Player = null;
        }

        if (Npc != null)
        {
            Destroy(Npc.gameObject);
            Npc = null;
        }
    }

    private void EventListener()
    {
        EventCenter.DS_CurGameSaveDataReset.RemoveListener(CurGameSaveData.Init);
        EventCenter.DS_CurGameSaveDataReset.AddListener(CurGameSaveData.Init);
        EventCenter.DS_BackToWorld.RemoveListener(DestroyCharacterOBJ);
        EventCenter.DS_BackToWorld.AddListener(DestroyCharacterOBJ);
    }
}
