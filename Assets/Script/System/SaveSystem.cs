using System.Collections.Generic;
using System.IO;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.U2D;

public static class SaveSystem
{
    public static CurGameSaveData   CurGameSaveData = new CurGameSaveData();
    public static CharacterSaveData PlayerCharacter = new CharacterSaveData();
    public static CharacterSaveData NpcCharacter    = new CharacterSaveData();
    public static string            GameData        = "SaveData/CurGameSaveData";
    public static string            PlayerData      = "SaveData/PlayerCharacter";
    public static string            NpcData         = "SaveData/NpcCharacter";

    public static void Save()
    {
        var GamePath   = Path.Combine(Application.dataPath, GameData   + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath    = Path.Combine(Application.dataPath, NpcData    + ".es3");
        ES3.Save("CurGameSaveData", CurGameSaveData, GamePath);
        ES3.Save("PlayerCharacter", PlayerCharacter, PlayerPath);
        ES3.Save("NpcCharacter",    NpcCharacter,    NpcPath);
    }

    public static void Save<T>(string key, string path, T data)
    {
        ES3.Save(key, data, path);
    }

    public static void Load()
    {
        var GamePath   = Path.Combine(Application.dataPath, GameData   + ".es3");
        var PlayerPath = Path.Combine(Application.dataPath, PlayerData + ".es3");
        var NpcPath    = Path.Combine(Application.dataPath, NpcData    + ".es3");
        CurGameSaveData = ES3.Load("CurGameSaveData", GamePath) as CurGameSaveData;
        PlayerCharacter = ES3.Load("PlayerCharacter", PlayerPath) as CharacterSaveData;
        NpcCharacter    = ES3.Load("NpcCharacter",    NpcPath) as CharacterSaveData;
    }
}

public class CharacterSaveData
{
    public string CharacterName;

    public CharacterSaveData()
    {
    }
}

public class CurGameSaveData
{
    public int BigBlind; // 大盲注金额
    public int SmallBlind; // 小盲注金额
    public int MainPot; // 主池总额
    public int CurrentBet; // 当前本轮最高下注
    public int LastBet; //上一次下注
    public int MinBet => CurrentBet - LastBet; //最小下注
    public CharacterPackage NpcAtt;
    public CharacterPackage PlayerAtt;
    public Dictionary<CharacterPackage, int> SidePot = new(); // 边池总额
    public bool CanContinueThisGame => PlayerAtt.Chips >= BigBlind && NpcAtt.Chips >= BigBlind;
    public bool NextState => PlayerAtt.HasActed && NpcAtt.HasActed;
    public int CharacterCount => (PlayerAtt != null ? 1 : 0) + (NpcAtt != null ? 1 : 0);

    public CurGameSaveData()
    {
    }

    public void Init(Character player, Character npc)
    {
        PlayerAtt = player.Attribute;
        NpcAtt    = npc.Attribute;
        PlayerAtt.ResetForNewGame();
        NpcAtt.ResetForNewGame();
        SmallBlind = 0;
        BigBlind   = 0;
        LastBet    = 0;
        CurrentBet = 0;
        MainPot    = 0;
        SidePot.Add(PlayerAtt, 0);
        SidePot.Add(NpcAtt,    0);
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
            PlayerAtt.AddChips(MainPot);
            PlayerAtt.AddChips(SidePot[PlayerAtt]);
            Debug.Log("玩家胜利！");
        }
        else if (playerScore < npcScore)
        {
            NpcAtt.AddChips(MainPot);
            NpcAtt.AddChips(SidePot[PlayerAtt]);
            Debug.Log("对家胜利！");
        }
        else
        {
            var splitAmount = MainPot / 2;
            var remainder   = MainPot % 2;
            PlayerAtt.ModifyChips(splitAmount);
            PlayerAtt.AddChips(SidePot[PlayerAtt]);
            NpcAtt.ModifyChips(splitAmount);
            NpcAtt.AddChips(SidePot[NpcAtt]);
            if (PlayerAtt.IsDealer)
            {
                NpcAtt.AddChips(remainder);
            }
            else
            {
                NpcAtt.AddChips(splitAmount);
                PlayerAtt.AddChips(remainder);
            }

            Debug.Log("平局");
        }

        MainPot            = 0;
        SidePot[PlayerAtt] = 0;
        SidePot[NpcAtt]    = 0;
    }
}