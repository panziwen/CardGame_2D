using System.Collections.Generic;
using TMPro;

public class BetDis : BaseUI
{
    private const string MainPotLabel = "\u5F53\u524D\u4E3B\u6C60:";

    public TMP_Text total;
    public TMP_Text dealerName;
    public TMP_Text dealerBet;
    public TMP_Text notDealerName;
    public TMP_Text notDealerBet;
    public TMP_Text diceCount;

    private void OnEnable()
    {
        GlobalEventCenter.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        GlobalEventCenter.TableSetAllDice.AddListener(OnTableSetAllDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.AddListener(RefreshDice);
        RefreshDice();
    }

    private void OnDisable()
    {
        if (DataStream.I == null) return;
        GlobalEventCenter.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
    }

    public void InitTxt()
    {
        total.text         = MainPotLabel + "0";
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

        total.text = MainPotLabel + $"{DataStream.I.CurGameSaveData.MainPot}";
        RefreshDice();
    }

    public void RefreshDice()
    {
        var pool = DataStream.I?.CurGameSaveData?.PublicDicePool;
        diceCount.text = (pool?.Count ?? 0).ToString();
    }

    private void OnTableSetAllDice(List<DiceAttribute> _)
    {
        RefreshDice();
    }
}
