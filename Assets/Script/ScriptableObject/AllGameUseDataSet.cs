using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
[CreateAssetMenu(fileName = "AllGameUseDataSet", menuName = "DataAssetGeneration/AllGameUseDataSet", order = 0)]
public class AllGameUseDataSet : ScriptableObject
{
    private static AllGameUseDataSet Instance;

    public static AllGameUseDataSet I
    {
        get
        {
            if (Instance == null) Instance = Resources.Load<AllGameUseDataSet>("DataSet/AllGameUseDataSet");

            return Instance;
        }
    }

    public CardCell Card;
    public DiceCell Dice;
    [FormerlySerializedAs("Table")] public TableSystem tableSystem;

    public Sprite Spade;
    public Sprite Heart;
    public Sprite Diamond;
    public Sprite Club;
}