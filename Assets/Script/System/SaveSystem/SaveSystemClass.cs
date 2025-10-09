using System;
using System.Collections.Generic;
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

        public int                     MinBet => CurrentBet - LastBet; //最小下注
        public Dictionary<string, int> SidePot = new();                // 边池总额

        public void Init()
        {
            SmallBlind = 0;
            BigBlind   = 0;
            LastBet    = 0;
            CurrentBet = 0;
            MainPot    = 0;
            SidePot.Add(DataStream.PlayerAtt.CharacterName, 0);
            SidePot.Add(DataStream.NpcAtt.CharacterName,    0);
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
            MainPot    += CurrentBet;
        }

        public void ClearPot(float playerScore, int npcScore)
        {
            //node 临时留测试结果用
            // 输出调试信息或后续游戏逻辑
            Debug.Log($"玩家牌型得分: {playerScore}, 对家牌型得分: {npcScore}");
            if (playerScore > npcScore)
            {
                DataStream.PlayerAtt.AddChips(MainPot);
                DataStream.PlayerAtt.AddChips(SidePot[DataStream.PlayerAtt.CharacterName]);
                Debug.Log("玩家胜利！");
            }
            else if (playerScore < npcScore)
            {
                DataStream.NpcAtt.AddChips(MainPot);
                DataStream.NpcAtt.AddChips(SidePot[DataStream.PlayerAtt.CharacterName]);
                Debug.Log("对家胜利！");
            }
            else
            {
                var splitAmount = MainPot / 2;
                var remainder   = MainPot % 2;
                DataStream.PlayerAtt.ModifyChips(splitAmount);
                DataStream.PlayerAtt.AddChips(SidePot[DataStream.PlayerAtt.CharacterName]);
                DataStream.NpcAtt.ModifyChips(splitAmount);
                DataStream.NpcAtt.AddChips(SidePot[DataStream.NpcAtt.CharacterName]);
                if (DataStream.PlayerAtt.IsDealer)
                {
                    DataStream.NpcAtt.AddChips(remainder);
                }
                else
                {
                    DataStream.NpcAtt.AddChips(splitAmount);
                    DataStream.PlayerAtt.AddChips(remainder);
                }

                Debug.Log("平局");
            }

            MainPot                                     = 0;
            SidePot[DataStream.PlayerAtt.CharacterName] = 0;
            SidePot[DataStream.NpcAtt.CharacterName]    = 0;
        }
    }

    [Serializable]
    public class CharacterSaveData
    {
        public string       CharacterName;
        public string       CID;
        public List<string> History = new();

        public void SetData(Character character)
        {
            CharacterName = character.Data.f_CharacterName;
            CID           = character.Data.f_CID;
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
}