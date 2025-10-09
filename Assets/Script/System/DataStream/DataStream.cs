public static class DataStream
{
    public static Character          Player;
    public static Character          Npc;
    public static CharacterAttribute NpcAtt    => Player.Attribute;
    public static CharacterAttribute PlayerAtt => Npc.Attribute;

    public static bool CanContinueThisGame =>
        PlayerAtt.Chips >= CurGameSaveData.BigBlind && NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public static bool NextState => PlayerAtt.HasActed && NpcAtt.HasActed;
    public static int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);
    public static SaveSystemClass.CurGameSaveData CurGameSaveData = new SaveSystemClass.CurGameSaveData();
    public static SaveSystemClass.CharacterSaveData PlayerSaveData = new SaveSystemClass.CharacterSaveData();
    public static SaveSystemClass.CharacterSaveData NpcSaveData = new SaveSystemClass.CharacterSaveData();
    public static SaveSystemClass.GameSettingSaveData GameSetting = new SaveSystemClass.GameSettingSaveData();

    public static void SetCharacter(Character characterData)
    {
        if (characterData.IsPlayer)
        {
            if (Player == null)
            {
                Player = characterData;
                PlayerSaveData.SetData(characterData);
                CurGameSaveData.PlayerSaveData = PlayerSaveData;
                SaveSystem.Save();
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
                SaveSystem.Save();
            }
            else
            {
                //todo
            }
        }
    }
}