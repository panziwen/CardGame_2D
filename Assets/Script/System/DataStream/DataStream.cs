using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DataStream : CustomSingleton<DataStream>
{
    public GameState          CurrentState = GameState.NotStarted;
    public EventCenter        EventCenter  = new EventCenter();
    public CharacterAttribute CurrentTurnActor { get; private set; }
    public TurnPhaseExternal  CurrentTurnPhase { get; private set; } = TurnPhaseExternal.None;
    public bool               IsResumingGame { get; private set; }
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

    public int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    [HideInInspector] public SaveSystemClass.CurGameSaveData CurGameSaveData = new();
    [HideInInspector] public SaveSystemClass.CharacterSaveData _playerSaveData;
    [HideInInspector] public SaveSystemClass.CharacterSaveData _npcSaveData;
    [HideInInspector] public SaveSystemClass.GameSettingSaveData GameSetting = new();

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

    public void Init()
    {
        EventListener();
    }

    private static void MarkSaveDirty()
    {
        if (SaveSystemSever.I == null) return;
        SaveSystemSever.I.MarkDirty();
    }

    public void SetCurrentTurnActor(CharacterAttribute actor)
    {
        CurrentTurnActor = actor;
    }

    public bool IsCurrentTurnActor(CharacterAttribute actor)
    {
        return actor != null && actor == CurrentTurnActor;
    }

    public void SetCurrentTurnPhase(TurnPhaseExternal turnPhaseExternal)
    {
        CurrentTurnPhase = turnPhaseExternal;
    }

    public void BeginResumeFromSave()
    {
        IsResumingGame = true;
    }

    public void EndResumeFromSave()
    {
        IsResumingGame = false;
    }

    public void CreateCharacterSaveData(bool isPlayer)
    {
        if (isPlayer)
            PlayerSaveData = new SaveSystemClass.CharacterSaveData();
        else
            NpcSaveData = new SaveSystemClass.CharacterSaveData();

        MarkSaveDirty();
    }

    public void SetCharacter(Character characterData, bool overwriteSaveData = true, bool forceSave = true)
    {
        if (characterData == null) return;

        if (characterData.IsPlayer)
        {
            Player = characterData;
            if (overwriteSaveData || string.IsNullOrWhiteSpace(PlayerSaveData.CID))
                PlayerSaveData.SetData(characterData);
            CurGameSaveData.PlayerSaveData = PlayerSaveData;
        }
        else
        {
            Npc = characterData;
            if (overwriteSaveData || string.IsNullOrWhiteSpace(NpcSaveData.CID))
                NpcSaveData.SetData(characterData);
            CurGameSaveData.NpcSaveData = NpcSaveData;
        }

        SyncCharacterHistory();
        MarkSaveDirty();
        if (forceSave && SaveSystemSever.I != null)
            SaveSystemSever.I.Save(force: true);
    }

    public void ApplyLoadedSaveData(SaveSystemClass.SaveSnapshot snapshot)
    {
        snapshot ??= new SaveSystemClass.SaveSnapshot();
        snapshot.EnsureValid();

        CurGameSaveData = snapshot.CurGameSaveData ?? new SaveSystemClass.CurGameSaveData();
        PlayerSaveData  = snapshot.PlayerSaveData ?? new SaveSystemClass.CharacterSaveData();
        NpcSaveData     = snapshot.NpcSaveData ?? new SaveSystemClass.CharacterSaveData();
        GameSetting     = snapshot.GameSetting ?? new SaveSystemClass.GameSettingSaveData();

        CurGameSaveData.PlayerSaveData = PlayerSaveData;
        CurGameSaveData.NpcSaveData    = NpcSaveData;
        CurrentState                   = CurGameSaveData.SavedGameState;
        CurrentTurnPhase               = CurGameSaveData.SavedTurnPhase;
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
        if (cardAttribute?.Parent == null) return;

        if (cardAttribute.Parent.owner is BelongTo.Player or BelongTo.Npc)
            AddCardInHand(cardAttribute.Suit, cardAttribute.NumberInt, cardAttribute.Parent.owner == BelongTo.Player);
        else
            AddPublicCard(cardAttribute);
    }

    private void AddCardInHand(Suits suit, int card, bool player)
    {
        var list = player ? PlayerSaveData.CardInHand : NpcSaveData.CardInHand;
        list.Add(new SaveSystemClass.CardInHand
        {
            Suits  = suit,
            Number = card
        });

        MarkSaveDirty();
    }

    private void AddPublicCard(CardAttribute card)
    {
        CurGameSaveData.PublicCard.Add(new SaveSystemClass.CardInHand
        {
            Suits  = card.Suit,
            Number = card.NumberInt
        });

        MarkSaveDirty();
    }

    public void AddPublicDice(DiceAttribute dice)
    {
        if (dice == null) return;

        CurGameSaveData.PublicDicePool.Add(new SaveSystemClass.DiceInHand
        {
            DiceType = dice.DiceType
        });

        MarkSaveDirty();
    }

    public void RemovePublicDice(DiceAttribute dice)
    {
        if (dice == null) return;
        var data = CurGameSaveData.PublicDicePool.FirstOrDefault(d => d.DiceType == dice.DiceType);
        if (data == null)
        {
            Debug.LogError($"SaveData has no public dice {dice.DiceType}");
            return;
        }

        CurGameSaveData.PublicDicePool.Remove(data);
        MarkSaveDirty();
    }

    public void AddCharacterDice(bool player, DiceAttribute dice)
    {
        if (dice == null) return;
        var diceList = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        diceList.Add(new SaveSystemClass.DiceInHand
        {
            DiceType = dice.DiceType
        });

        MarkSaveDirty();
    }

    public void RemoveCharacterDice(bool player, DiceAttribute dice)
    {
        if (dice == null) return;
        var curDice = player ? PlayerSaveData.DiceInHand : NpcSaveData.DiceInHand;
        if (curDice.Count == 0) return;

        var data = curDice.FirstOrDefault(d => d.DiceType == dice.DiceType);
        if (data == null)
        {
            Debug.LogError($"SaveData has no character dice {dice.DiceType}");
            return;
        }

        curDice.Remove(data);
        MarkSaveDirty();
    }

    private void DestroyCharacterOBJ()
    {
        if (Player != null)
        {
            UnityEngine.Object.Destroy(Player.gameObject);
            Player = null;
        }

        if (Npc != null)
        {
            UnityEngine.Object.Destroy(Npc.gameObject);
            Npc = null;
        }
    }

    private void EventListener()
    {
        EventCenter.DS_CurGameSaveDataReset.RemoveListener(OnCurGameSaveDataReset);
        EventCenter.DS_CurGameSaveDataReset.AddListener(OnCurGameSaveDataReset);
        EventCenter.DS_BackToWorld.RemoveListener(DestroyCharacterOBJ);
        EventCenter.DS_BackToWorld.AddListener(DestroyCharacterOBJ);
    }

    private void OnCurGameSaveDataReset()
    {
        CurGameSaveData.Init();
        MarkSaveDirty();
    }
}
