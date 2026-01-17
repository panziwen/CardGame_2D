using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class SaveSystemClass
{
    [Serializable]
    public class CurGameSaveData
    {
        public string            Time;
        public CharacterSaveData NpcSaveData;    //角色存档
        public CharacterSaveData PlayerSaveData; //角色存档
        public int               BigBlind;       // 大盲注金额
        public int               SmallBlind;     // 小盲注金额
        public int               MainPot;        // 主池总额
        public int               CurrentBet;     // 当前本轮最高下注
        public int               LastBet;        //上一次下注

        public List<CardInHand> PublicCard     = new();
        public List<DiceInHand> PublicDicePool = new(); //todo 考虑是否需要记录每一面的效果如果需要记录则需要修改骰子生成的方法

        // public Dictionary<Suits, int>  PublicCard = new(); //todo 魔法卡or技能啊
        public int                     MinBet => CurrentBet - LastBet; //最小下注
        public Dictionary<string, int> SidePot = new();                // 边池总额

        public void Init()
        {
            SmallBlind = 0;
            BigBlind   = 0;
            LastBet    = 0;
            CurrentBet = 0;
            MainPot    = 0;
            PublicCard.Clear();
            PublicDicePool.Clear();
            SidePot.Clear();
            if (DataStream.I.PlayerAtt != null)
                SidePot.Add(DataStream.I.PlayerAtt.CharacterName, 0);
            if (DataStream.I.NpcAtt != null)
                SidePot.Add(DataStream.I.NpcAtt.CharacterName, 0);
        }

        public void SetBlinds(int bb, int sb)
        {
            BigBlind   = bb;
            SmallBlind = sb;
            LastBet    = SmallBlind;
            CurrentBet = BigBlind;
        }

        public void SetCurrentBet(int bet)
        {
            LastBet    =  CurrentBet;
            CurrentBet =  bet;
            MainPot    += CurrentBet;
        }

        public void ClearPot(int playerScore, int npcScore)
        {
            //node 临时留测试结果用
            // 输出调试信息或后续游戏逻辑
            Debug.Log($"玩家牌型得分: {playerScore}, 对家牌型得分: {npcScore}");
            if (playerScore > npcScore)
            {
                DataStream.I.Player.Event.CharacterAddChips.Invoke(MainPot);
                DataStream.I.Player.Event.CharacterAddChips.Invoke(SidePot[DataStream.I.Player.CharacterName]);
                // DataStream.I.PlayerAtt.AddChips(MainPot);
                // DataStream.I.PlayerAtt.AddChips(SidePot[DataStream.I.PlayerAtt.CharacterName]);
                Debug.Log("玩家胜利！");
            }
            else if (playerScore < npcScore)
            {
                DataStream.I.Npc.Event.CharacterAddChips.Invoke(MainPot);
                DataStream.I.Npc.Event.CharacterAddChips.Invoke(SidePot[DataStream.I.Npc.CharacterName]);
                // DataStream.I.NpcAtt.AddChips(MainPot);
                // DataStream.I.NpcAtt.AddChips(SidePot[DataStream.I.PlayerAtt.CharacterName]);
                Debug.Log("对家胜利！");
            }
            else
            {
                var splitAmount = MainPot / 2;
                var remainder   = MainPot % 2;
                DataStream.I.Player.Event.CharacterModifyChips.Invoke(splitAmount);
                // DataStream.I.PlayerAtt.ModifyChips(splitAmount);
                DataStream.I.Player.Event.CharacterAddChips.Invoke(SidePot[DataStream.I.Player.CharacterName]);
                DataStream.I.Npc.Event.CharacterModifyChips.Invoke(splitAmount);
                // DataStream.I.NpcAtt.ModifyChips(splitAmount);
                DataStream.I.Npc.Event.CharacterAddChips.Invoke(SidePot[DataStream.I.Npc.CharacterName]);
                // DataStream.I.PlayerAtt.ModifyChips(splitAmount);
                // DataStream.I.PlayerAtt.AddChips(SidePot[DataStream.I.PlayerAtt.CharacterName]);
                // DataStream.I.NpcAtt.ModifyChips(splitAmount);
                // DataStream.I.NpcAtt.AddChips(SidePot[DataStream.I.NpcAtt.CharacterName]);
                if (PlayerSaveData.IsDealer)
                {
                    DataStream.I.Npc.Event.CharacterAddChips.Invoke(remainder);
                    // DataStream.I.NpcAtt.AddChips(remainder);
                }
                else
                {
                    DataStream.I.Npc.Event.CharacterAddChips.Invoke(splitAmount);
                    DataStream.I.Player.Event.CharacterAddChips.Invoke(remainder);
                    // DataStream.I.NpcAtt.AddChips(splitAmount);
                    // DataStream.I.PlayerAtt.AddChips(remainder);
                }

                Debug.Log("平局");
            }

            MainPot                                       = 0;
            SidePot[DataStream.I.PlayerAtt.CharacterName] = 0;
            SidePot[DataStream.I.NpcAtt.CharacterName]    = 0;
            // DataStream.I.EventCenter.OnPhaseCompleted.Invoke();
        }
    }

    [Serializable]
    public class CharacterSaveData
    {
        public string           CharacterName;
        public string           CID;
        public List<string>     History    = new();
        public List<CardInHand> CardInHand = new();
        public List<DiceInHand> DiceInHand = new(); //todo 考虑是否需要记录每一面的效果如果需要记录则需要修改骰子生成的方法
        public int              Chips      = 1000;
        public bool             IsDealer; // 是否担任庄家
        public int              Score;    // 当前积分（用于累计得分或升级）
        public int              DiceCount => DiceInHand.Count;

        // public Dictionary<Suits, int>  PublicCard = new(); //todo 魔法卡or技能啊

        public void SetData(CharacterData characterData)
        {
            CharacterName = characterData.f_CharacterName;
            CID           = characterData.f_CID;
            Chips         = characterData.f_Chips;
            Score         = 0;
        }

        public void SetData(Character character)
        {
            if (character.Data != null)
            {
                SetData(character.Data);
            }
        }

        public void AddHistory(string characterName)
        {
            History.Add(characterName);
        }
    }

    [Serializable]
    public class GameSettingSaveData
    {
        public bool AutoSave = true;
    }

    [Serializable]
    public class HistorySaveData
    {
        public List<string> History = new();
        //todo
    }

    [Serializable]
    public class CardInHand
    {
        public Suits Suits;
        public int   Number;
    }

    [Serializable]
    public class DiceInHand
    {
        public DiceType DiceType;
    }
}