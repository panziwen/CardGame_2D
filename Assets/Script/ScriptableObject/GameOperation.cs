using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
public class GameOperation : CusScriptableObject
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

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int Operations = 5;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int PlayerPokerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int NpcPokerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int MaxMagicCardCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int MagicCardUsePerBettingTurn = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int DealFlopPublicPokerLimit = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int OtherPublicPokerLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public float maxAngle = 60f; // 左右卡牌的最大角度（总共是 maxAngle * 2）

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public float CardDuration = 0.3f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [Range(0f, 1f)]
    public float JokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerChance = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [Range(0f, 1f)]
    public float PublicJokerDrawChance = 0.12f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [Range(0f, 1f)]
    public float BigJokerRate = 0.45f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int JokerPityDraws = 8;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public bool UseSeparatePublicJokerPity = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    public int PublicJokerPityDraws = 8;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(1)]
    public int SmallJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(1)]
    public int BigJokerUsePerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(1)]
    public int SmallJokerEffectTriggerCount = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(1)]
    public int BigJokerEffectTriggerCount = 2;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(0)]
    public int PublicSmallJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/CardCell")]
    [MinValue(0)]
    public int PublicBigJokerPerRoundLimit = 1;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public int DiceInitCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceRollTime = 1f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public float DiceVisualRecycleDelay = 0.18f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/DiceCell")]
    public int PublicPoolDiceMinCount = 3;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Animation")]
    public Vector2 DealStartPos = new Vector2();

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/SaveSystem")]
    public float AutoSaveTime = 60f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool EnableAutoPlayForPlayer = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool AutoContinueNextRound = false;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    [MinValue(0)]
    public int AutoContinueMaxRounds = 100;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    [MinValue(0f)]
    public float AutoContinueDelay = 0.15f;

    [BoxGroup("BaseSystem"), FoldoutGroup("BaseSystem/Debug")]
    public bool EnableRoundMetricsLog = true;
}
