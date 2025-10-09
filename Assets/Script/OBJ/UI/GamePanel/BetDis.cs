using TMPro;
using UnityEngine.Serialization;

public class BetDis : BaseUI
{
    public TMP_Text total;
    public TMP_Text dealerName;
    public TMP_Text dealerBet;
    public TMP_Text notDealerName;
    public TMP_Text notDealerBet;

    public void InitTxt()
    {
        total.text         = "当前主池:" + "0";
        dealerName.text    = "";
        dealerBet.text     = "0";
        notDealerName.text = "";
        notDealerBet.text  = "0";
    }

    public void Refresh()
    {
        if (DataStream.PlayerAtt.IsDealer)
        {
            dealerName.text    = DataStream.PlayerAtt.CharacterName;
            dealerBet.text     = DataStream.PlayerAtt.CurrentBet.ToString();
            notDealerName.text = DataStream.NpcAtt.CharacterName;
            notDealerBet.text  = DataStream.NpcAtt.CurrentBet.ToString();
        }
        else
        {
            notDealerName.text = DataStream.PlayerAtt.CharacterName;
            notDealerBet.text  = DataStream.PlayerAtt.CurrentBet.ToString();
            dealerName.text    = DataStream.NpcAtt.CharacterName;
            dealerBet.text     = DataStream.NpcAtt.CurrentBet.ToString();
        }

        total.text = "当前主池:" + $"{DataStream.CurGameSaveData.MainPot}";
    }
}