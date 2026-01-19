using TMPro;
using UnityEngine.Serialization;

public class BetDis : BaseUI
{
    public TMP_Text total;
    public TMP_Text dealerName;
    public TMP_Text dealerBet;
    public TMP_Text notDealerName;
    public TMP_Text notDealerBet;
    public TMP_Text diceCount;

    public void InitTxt()
    {
        total.text         = "当前主池:" + "0";
        dealerName.text    = "";
        dealerBet.text     = "0";
        notDealerName.text = "";
        notDealerBet.text  = "0";
        diceCount.text     = "0";
    }

    public void Refresh()
    {
        if (DataStream.I.PlayerSaveData.IsDealer)
        {
            dealerName.text    = DataStream.I.PlayerAtt.CharacterName;
            dealerBet.text     = DataStream.I.PlayerAtt.CurrentBet.ToString();
            notDealerName.text = DataStream.I.NpcAtt.CharacterName;
            notDealerBet.text  = DataStream.I.NpcAtt.CurrentBet.ToString();
        }
        else
        {
            notDealerName.text = DataStream.I.PlayerAtt.CharacterName;
            notDealerBet.text  = DataStream.I.PlayerAtt.CurrentBet.ToString();
            dealerName.text    = DataStream.I.NpcAtt.CharacterName;
            dealerBet.text     = DataStream.I.NpcAtt.CurrentBet.ToString();
        }

        total.text = "当前主池:" + $"{DataStream.I.CurGameSaveData.MainPot}";
    }

    public void RefreshDice()
    {
        diceCount.text = DataStream.I.CurGameSaveData.PublicDicePool.Count.ToString();
    }
}