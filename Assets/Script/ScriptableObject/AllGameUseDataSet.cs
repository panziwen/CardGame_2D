using System;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "AllGameUseDataSet", menuName = "DataAssetGeneration/AllGameUseDataSet", order = 0)]
public class AllGameUseDataSet : ScriptableObject
{
    private static AllGameUseDataSet Instance;

    public CardCell  Card;
    public DiceCell  Dice;
    public TableView Table;

    public Sprite Spade;
    public Sprite Heart;
    public Sprite Diamond;
    public Sprite Club;

    public static AllGameUseDataSet I
    {
        get
        {
            if (Instance == null) Instance = Resources.Load<AllGameUseDataSet>("DataSet/AllGameUseDataSet");

            return Instance;
        }
    }
}