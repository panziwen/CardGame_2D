public class CurGameData
{
    public CharacterPackage Player;
    public CharacterPackage Npc;
    public int              Pot;        // 底池总额
    public int              SmallBlind; // 小盲注金额
    public int              BigBlind;   // 大盲注金额
    public int              LastBet;    //上一次下注
    public int              CurrentBet; // 当前本轮最高下注
    public bool             CanContinueThisGame => Player.Chips >= BigBlind && Npc.Chips >= BigBlind;
    public bool             NextState           => Player.HasActed          && Npc.HasActed;

    public void Init(CharacterPackage player, CharacterPackage npc)
    {
        Player = player;
        Npc    = npc;
        Player.ResetForNewGame();
        Npc.ResetForNewGame();
    }

    public void SetBlinds(int bb, int sb)
    {
        BigBlind   = bb;
        SmallBlind = sb;
    }

    public void SetCurrentBet(int bet)
    {
        LastBet    =  CurrentBet;
        CurrentBet =  bet;
        Pot        += CurrentBet;
    }
}