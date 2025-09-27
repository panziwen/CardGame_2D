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
        if (GlobalUIManager.BettingSystem.CurGameSaveData.PlayerAtt.IsDealer)
        {
            dealerName.text    = GlobalUIManager.BettingSystem.CurGameSaveData.PlayerAtt.CharacterName;
            dealerBet.text     = GlobalUIManager.BettingSystem.CurGameSaveData.PlayerAtt.CurrentBet.ToString();
            notDealerName.text = GlobalUIManager.BettingSystem.CurGameSaveData.NpcAtt.CharacterName;
            notDealerBet.text  = GlobalUIManager.BettingSystem.CurGameSaveData.NpcAtt.CurrentBet.ToString();
        }
        else
        {
            notDealerName.text = GlobalUIManager.BettingSystem.CurGameSaveData.PlayerAtt.CharacterName;
            notDealerBet.text  = GlobalUIManager.BettingSystem.CurGameSaveData.PlayerAtt.CurrentBet.ToString();
            dealerName.text    = GlobalUIManager.BettingSystem.CurGameSaveData.NpcAtt.CharacterName;
            dealerBet.text     = GlobalUIManager.BettingSystem.CurGameSaveData.NpcAtt.CurrentBet.ToString();
        }

        total.text = "当前主池:" + $"{GlobalUIManager.BettingSystem.CurGameSaveData.MainPot}";
    }
}