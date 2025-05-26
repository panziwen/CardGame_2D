public class BettingRule : BaseSystem
{
    private BettingSystem _bettingSystem;


    public void Init(BettingSystem bettingSystem)
    {
        _bettingSystem = bettingSystem;
    }
}