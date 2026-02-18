using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "AllGameUseDataSet", menuName = "DataAssetGeneration/AllGameUseDataSet", order = 0)]
public class AllGameUseDataSet : CusScriptableObject
{
    private static AllGameUseDataSet         _instance;
    public         CardCell                  Card;
    public         DiceCell                  Dice;
    public         TableView                 Table;
    public         Sprite                    Spade;
    public         Sprite                    Heart;
    public         Sprite                    Diamond;
    public         Sprite                    Club;
    public         List<CharacterPrefabData> Character = new();
    public         CharacterSelectBtn        CharacterSelectBase;
    public         CharacterTableParent      CharacterTableBase;
    public         int                       CreateNpcCount = 1;
    [Header("Pooled Effects")] public GameObject FxCardPlayed;
    public                         GameObject FxMagicCardPlayed;
    public                         GameObject FxJokerCardPlayed;
    public                         GameObject FxDiceSkill;
    public                         GameObject FxBettingAction;
    public                         GameObject FxBurnCard;

    public static AllGameUseDataSet I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<AllGameUseDataSet>("DataSet/AllGameUseDataSet");

            return _instance;
        }
    }

    [Serializable]
    public class CharacterPrefabData
    {
        public string    Name;
        public Character Prefab;
    }
}
