using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "AllGameUseDataSet", menuName = "DataAssetGeneration/AllGameUseDataSet", order = 0)]
public class AllGameUseDataSet : CusScriptableObject
{
    private static                     AllGameUseDataSet         _instance;
    [FoldoutGroup("OBJ")]       public CardCell                  Card;
    [FoldoutGroup("OBJ")]       public DiceCell                  Dice;
    [FoldoutGroup("OBJ")]       public TableView                 Table;
    [FoldoutGroup("Poker")]     public Sprite                    Spade;
    [FoldoutGroup("Poker")]     public Sprite                    Heart;
    [FoldoutGroup("Poker")]     public Sprite                    Diamond;
    [FoldoutGroup("Poker")]     public Sprite                    Club;
    [FoldoutGroup("Character")] public List<CharacterPrefabData> Character = new();
    [FoldoutGroup("Character")] public CharacterSelectBtn        CharacterSelectBase;
    [FoldoutGroup("Character")] public CharacterTableParent      CharacterTableBase;
    [FoldoutGroup("FX")]        public GameObject                FxCardPlayed;
    [FoldoutGroup("FX")]        public GameObject                FxMagicCardPlayed;
    [FoldoutGroup("FX")]        public GameObject                FxJokerCardPlayed;
    [FoldoutGroup("FX")]        public GameObject                FxDiceSkill;
    [FoldoutGroup("FX")]        public GameObject                FxBettingAction;
    [FoldoutGroup("FX")]        public GameObject                FxBurnCard;

    [FoldoutGroup("Sprite")] public Sprite NorNPC;
    [FoldoutGroup("Sprite")] public Sprite Boss;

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
