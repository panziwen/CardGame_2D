using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 角色数据包，管理如筹码、手牌、积分等基础信息
public class CharacterPackage : BaseSystem
{
    public  int               CurrentBet => _currentBet;             // 当前正在下注筹码数
    public  CharacterPackage  Enemy;                                 // 当前正在下注筹码数
    public  int               Chips => _chips;                       // 当前可用筹码（初始1000）
    private int               _chips      = 1000;                    // 当前可用筹码（初始1000）
    private int               _currentBet = 0;                       // 当前正在下注筹码数
    public  bool              IsPlayer;                              // 是否是玩家本身
    public  bool              IsDealer;                              // 是否担任庄家
    public  string            CharacterName;                         // 角色名称（例如"Player1"、"AI1"）
    public  List<CardPackage> HandCards   = new List<CardPackage>(); // 当前手牌列表
    public  List<DicePackage> dicePackger = new List<DicePackage>(); // 骰子
    public  int               Score;                                 // 当前积分（用于累计得分或升级）
    public  bool              HasFolded;                             // 是否已弃牌
    public  bool              HasActed;                              // 当前回合是否已行动
    public  bool              IsAllIn;                               // 

    private AISystem    _aiSystem;
    public  EventCenter EventCenter = new EventCenter();

    public CharacterPackage(AISystem aiSystem)
    {
        _aiSystem = aiSystem;
    }

    // 初始化角色属性（创建角色或新游戏开始时调用）
    public void Init(string name, int initialChips, CharacterPackage enemy)
    {
        CharacterName = name;
        _chips        = initialChips;
        Enemy         = enemy;
        HandCards.Clear();
        Score = 0;
    }

    // 添加单张手牌
    public void AddCardToHand(CardCell card)
    {
        if (card != null)
        {
            HandCards.Add(card.Package);
        }
    }

    // 添加多张手牌（如发起始手牌）
    public void AddCardsToHand(List<CardCell> cards)
    {
        if (cards != null)
        {
            HandCards.AddRange(cards.Select(d => d.Package));
        }
    }

    // 修改筹码数（下注、结算等增减筹码时使用）
    // delta为变更值，可正可负，筹码不会低于0
    public void ModifyChips(int delta)
    {
        var oldChips = _chips;
        _chips += delta;
        if (_chips < 0) _chips = 0;
        var actualDelta        = _chips - oldChips; // 实际变化量
        // 如果是下注（减少筹码），CurrentBet 增加实际减少的数量
        if (actualDelta < 0)
        {
            _currentBet = -actualDelta;
        }
    }

    // 新回合重置手牌和积分
    public void SetBlind(int value)
    {
        ModifyChips(-value);
    }

    public void AddChips(int delta)
    {
        _chips += delta;
    }

    public void ResetForNewGame()
    {
        HandCards.Clear();
        HasFolded   = false;
        HasActed    = false;
        IsAllIn     = false;
        _currentBet = 0;
        Score       = 0;
    }

    public void ResetForNewRound()
    {
        Score = 0;
        if (HasFolded || IsAllIn)
        {
            HasActed = true;
        }
        else
        {
            HasActed = false;
        }
    }

    public void SetCurrentDice(List<DicePackage> dice)
    {
        foreach (var o in dice)
        {
            dicePackger.Add(o);
        }
    }

    protected override void EventListener()
    {
        throw new System.NotImplementedException();
    }

    public DicePackage UseDice()
    {
        var dice = dicePackger.RandomList().FirstOrDefault();
        dicePackger.Remove(dice);
        Debug.Log($"{CharacterName}正在使用骰子");
        return dice;
    }
}