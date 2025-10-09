public class DataStream : CustomSingleton<DataStream>
{
    public Character          Player;
    public Character          Npc;
    public CharacterAttribute NpcAtt    => Player.Attribute;
    public CharacterAttribute PlayerAtt => Npc.Attribute;

    public bool CanContinueThisGame =>
        PlayerAtt.Chips >= CurGameSaveData.BigBlind && NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public bool                                NextState      => PlayerAtt.HasActed && NpcAtt.HasActed;
    public int                                 CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);
    public SaveSystemClass.CurGameSaveData     CurGameSaveData = new SaveSystemClass.CurGameSaveData();
    public SaveSystemClass.CharacterSaveData   PlayerSaveData  = new SaveSystemClass.CharacterSaveData();
    public SaveSystemClass.CharacterSaveData   NpcSaveData     = new SaveSystemClass.CharacterSaveData();
    public SaveSystemClass.GameSettingSaveData GameSetting     = new SaveSystemClass.GameSettingSaveData();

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
}