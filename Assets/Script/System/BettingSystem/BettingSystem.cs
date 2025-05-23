public class BettingSystem : BaseSystem
{
    private CharacterPackage _player;
    private CharacterPackage _npc;

    public void Init(CharacterPackage player, CharacterPackage npc)
    {
        _player = player;
        _npc    = npc;
    }

    public void PlaceBet()
    {
    }
}