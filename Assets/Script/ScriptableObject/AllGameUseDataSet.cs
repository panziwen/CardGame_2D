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
    [FoldoutGroup("FX")]        public GameObject                FxBettingAllIn;
    [FoldoutGroup("FX")]        public GameObject                FxBettingFold;
    [FoldoutGroup("FX")]        public GameObject                FxBurnCard;
    [FoldoutGroup("FX")]        public GameObject                FxTurnPhaseChange;
    [FoldoutGroup("FX")]        public GameObject                FxTurnTimeoutWarning;
    [FoldoutGroup("FX")]        public GameObject                FxRoundVictory;
    [FoldoutGroup("FX")]        public GameObject                FxRoundDefeat;
    [FoldoutGroup("FX")]        public GameObject                FxRoundDraw;
    [FoldoutGroup("FX")]        public GameObject                FxCardDealTrail;
    [FoldoutGroup("FX")]        public GameObject                FxCardFlipFlash;
    [FoldoutGroup("FX")]        public GameObject                FxDiceSettle;
    [FoldoutGroup("FX")]        public GameObject                FxStreetStamp;
    [FoldoutGroup("FX")]        public GameObject                FxWorldHudGain;
    [FoldoutGroup("FX")]        public GameObject                FxWorldRewardPopup;
    [FoldoutGroup("FX")]        public GameObject                FxWorldBankruptcyPopup;
    [FoldoutGroup("FX")]        public GameObject                FxCharacterTableHover;
    [FoldoutGroup("FX")]        public GameObject                FxCharacterTableBossAmbient;

    [FoldoutGroup("Sprite")] public  Sprite                       NorNPC;
    [FoldoutGroup("Sprite")] public  Sprite                       Boss;
    [FoldoutGroup("Dice")]   public  List<DiceTypeSpriteData>     DiceTypeSprites = new();
    [FoldoutGroup("Dice")]   public  Sprite                       DiceTypeFallbackSprite;
    [NonSerialized]          private Dictionary<DiceType, Sprite> _diceTypeSpriteLookup = new();

    public static AllGameUseDataSet I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<AllGameUseDataSet>("DataSet/AllGameUseDataSet");

            return _instance;
        }
    }

    private void OnEnable()
    {
        RebuildDiceTypeSpriteLookup();
    }

    private void OnValidate()
    {
        RebuildDiceTypeSpriteLookup();
    }

    public Sprite GetDiceTypeSprite(DiceType diceType)
    {
        EnsureDiceTypeSpriteLookup();
        if (_diceTypeSpriteLookup.TryGetValue(diceType, out var sprite) && sprite != null)
            return sprite;
        return DiceTypeFallbackSprite;
    }

    private void EnsureDiceTypeSpriteLookup()
    {
        if (_diceTypeSpriteLookup == null || _diceTypeSpriteLookup.Count == 0)
            RebuildDiceTypeSpriteLookup();
    }

    public void RebuildDiceTypeSpriteLookup()
    {
        _diceTypeSpriteLookup ??= new Dictionary<DiceType, Sprite>();
        _diceTypeSpriteLookup.Clear();

        if (DiceTypeSprites == null || DiceTypeSprites.Count == 0)
            return;

        for (var i = 0; i < DiceTypeSprites.Count; i++)
        {
            var entry = DiceTypeSprites[i];
            if (entry == null || entry.Sprite == null) continue;
            _diceTypeSpriteLookup[entry.DiceType] = entry.Sprite;
        }
    }

    [Serializable]
    public class CharacterPrefabData
    {
        public string    Name;
        public Character Prefab;
    }

    [Serializable]
    public class DiceTypeSpriteData
    {
        public DiceType DiceType;
        public Sprite   Sprite;
    }
}
