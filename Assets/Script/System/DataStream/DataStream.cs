using UnityEngine;

public class DataStream : CustomSingleton<DataStream>
{
    public Character          Player;
    public CharacterAttribute PlayerAtt => Player.Attribute;

    public Character          Npc;
    public CharacterAttribute NpcAtt => Npc.Attribute;

    public bool CanContinueThisGame =>
        PlayerAtt.Chips >= CurGameSaveData.BigBlind && NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public bool NextState      => PlayerAtt.HasActed && NpcAtt.HasActed;
    public int  CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    [HideInInspector] public SaveSystemClass.CurGameSaveData   CurGameSaveData = new SaveSystemClass.CurGameSaveData();
    [HideInInspector] public SaveSystemClass.CharacterSaveData PlayerSaveData = new SaveSystemClass.CharacterSaveData();
    [HideInInspector] public SaveSystemClass.CharacterSaveData NpcSaveData = new SaveSystemClass.CharacterSaveData();

    [HideInInspector]
    public SaveSystemClass.GameSettingSaveData GameSetting = new SaveSystemClass.GameSettingSaveData();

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
        if (cardAttribute.Parent.owner == BelongTo.Player)
        {
            PlayerSaveData.AddCardInHand(cardAttribute.Suit, cardAttribute.NumberInt);
        }
        else if (cardAttribute.Parent.owner == BelongTo.Npc)
        {
            NpcSaveData.AddCardInHand(cardAttribute.Suit, cardAttribute.NumberInt);
        }
        else
        {
            CurGameSaveData.AddPublicCard(cardAttribute);
        }
    }
}