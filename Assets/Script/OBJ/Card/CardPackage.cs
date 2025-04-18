using ExcleTool;

public class CardPackage : BaseSystem
{
    private PokerData pokerData;
    public  string    ID     => pokerData.f_ID;
    public  string    Number => pokerData.f_Number;
    public  Suits     Suits  => pokerData.f_Suits;

    public void SetData(PokerData __data)
    {
        pokerData = __data;
    }
}

public class DicePackage : BaseSystem
{
}