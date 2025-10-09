public static class DataStream
{
    public static Character        Player;
    public static Character        Npc;
    public static CharacterAttribute NpcAtt;
    public static CharacterAttribute PlayerAtt;

    public static bool CanContinueThisGame =>
        PlayerAtt.Chips >= CurGameSaveData.BigBlind && NpcAtt.Chips >= CurGameSaveData.BigBlind;

    public static bool NextState => PlayerAtt.HasActed && NpcAtt.HasActed;
    public static int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);
    public static SaveSystemClass.CurGameSaveData CurGameSaveData = new SaveSystemClass.CurGameSaveData();
    public static SaveSystemClass.CharacterSaveData PlayerCharacter = new SaveSystemClass.CharacterSaveData();
    public static SaveSystemClass.CharacterSaveData NpcCharacter = new SaveSystemClass.CharacterSaveData();
    public static SaveSystemClass.GameSettingSaveData GameSetting = new SaveSystemClass.GameSettingSaveData();

    private static void SetCharacter(CharacterAttribute characterData)
    {
        if (characterData.IsPlayer)
        {
            if (PlayerAtt == null)
            {
                PlayerAtt = characterData;
            }
            else
            {
                //todo
            }
        }
        else
        {
            if (NpcAtt == null)
            {
                NpcAtt = characterData;
            }
            else
            {
                //todo
            }
        }
    }
}