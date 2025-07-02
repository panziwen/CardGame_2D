public class Character : OBJ
{
    public CharacterData    CharacterData;
    public CharacterPackage Attribute;
    public CharacterType    CType;

    public virtual void CharacterInit(AISystem _aiSystem, TableSystem _tableSystem)
    {
        Attribute = new CharacterPackage(_aiSystem);
        Attribute.Init("CID_1", 1000, _npc); //node 这里完善
        _tableSystem.Connect(_player, _npc, _bettingSystem, _cardSystem, _diceSystem);
        _bettingSystem.NewGameInit();
    }
}