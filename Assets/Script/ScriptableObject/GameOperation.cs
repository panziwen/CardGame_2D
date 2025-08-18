using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
public class GameOperation : ScriptableObject
{
    private static GameOperation _instance;

    public static GameOperation I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameOperation>("DataSet/GameOperation");

            return _instance;
        }
    }

    public                             int     Operations               = 5;
    [BoxGroup("CardCell")]      public int     PlayerPokerCount         = 2;
    [BoxGroup("CardCell")]      public int     NpcPokerCount            = 2;
    [BoxGroup("CardCell")]      public int     DealFlopPublicPokerLimit = 3;
    [BoxGroup("CardCell")]      public int     OtherPublicPokerLimit    = 1;
    [BoxGroup("DiceCell")]      public int     DiceInitCount            = 3;
    [BoxGroup("DiceCell")]      public int     PublicPoolDiceMinCount   = 3;
    [BoxGroup("CardCell")]      public float   maxAngle                 = 60f; // 左右卡牌的最大角度（总共是 maxAngle * 2）
    [BoxGroup("CardCell")]      public float   CardDuration             = 0.3f;
    [BoxGroup("AnimationCtrl")] public Vector2 DealStartPos             = new Vector2();
}