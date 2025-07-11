using System;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
public class GameOperation : ScriptableObject
{
    private static GameOperation _instance;
    public         int           Operations             = 5;
    public         int           PlayerPokerCount       = 2;
    public         int           NpcPokerCount          = 2;
    public         int           PublicPokerCount       = 5;
    public         int           DiceInitCount          = 3;
    public         int           PublicPoolDiceMinCount = 3;

    public static GameOperation I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameOperation>("DataSet/GameOperation");

            return _instance;
        }
    }
}