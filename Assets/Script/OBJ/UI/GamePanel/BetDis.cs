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
        if (DataStream.CurGameSaveData.PlayerAtt.IsDealer)
        {
            dealerName.text    = DataStream.CurGameSaveData.PlayerAtt.CharacterName;
            dealerBet.text     = DataStream.CurGameSaveData.PlayerAtt.CurrentBet.ToString();
            notDealerName.text = DataStream.CurGameSaveData.NpcAtt.CharacterName;
            notDealerBet.text  = DataStream.CurGameSaveData.NpcAtt.CurrentBet.ToString();
        }
        else
        {
            notDealerName.text = DataStream.CurGameSaveData.PlayerAtt.CharacterName;
            notDealerBet.text  = DataStream.CurGameSaveData.PlayerAtt.CurrentBet.ToString();
            dealerName.text    = DataStream.CurGameSaveData.NpcAtt.CharacterName;
            dealerBet.text     = DataStream.CurGameSaveData.NpcAtt.CurrentBet.ToString();
        }

        total.text = "当前主池:" + $"{DataStream.CurGameSaveData.MainPot}";
    }
}