using System.Collections.Generic;
using System.Text;
using TMPro;

public class BetDis : BaseUI
{
    private const string MainPotLabel = "\u5F53\u524D\u4E3B\u6C60:";

    public TMP_Text total;
    public TMP_Text dealerName;
    public TMP_Text dealerBet;
    public TMP_Text notDealerName;
    public TMP_Text notDealerBet;
    public TMP_Text diceCount;
    public TMP_Text skillTrace;
    public TMP_Text dealerState;
    public TMP_Text notDealerState;
    public int      skillTraceMaxLines = 6;
    private readonly Queue<string> _skillLines = new();

    private void OnEnable()
    {
        GlobalEventCenter.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        GlobalEventCenter.TableSetAllDice.AddListener(OnTableSetAllDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.AddListener(RefreshDice);
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.OnSkillTrigger.AddListener(OnSkillTrigger);
        GlobalEventCenter.BeforeSkillEffect.RemoveListener(OnBeforeSkillEffect);
        GlobalEventCenter.BeforeSkillEffect.AddListener(OnBeforeSkillEffect);
        GlobalEventCenter.OnSkillEffect.RemoveListener(OnSkillEffect);
        GlobalEventCenter.OnSkillEffect.AddListener(OnSkillEffect);
        GlobalEventCenter.AfterSkillEffect.RemoveListener(OnAfterSkillEffect);
        GlobalEventCenter.AfterSkillEffect.AddListener(OnAfterSkillEffect);
        RefreshDice();
    }

    private void OnDisable()
    {
        if (DataStream.I == null) return;
        GlobalEventCenter.TableSetAllDice.RemoveListener(OnTableSetAllDice);
        GlobalEventCenter.DS_CurGameSaveDataReset.RemoveListener(RefreshDice);
        GlobalEventCenter.OnSkillTrigger.RemoveListener(OnSkillTrigger);
        GlobalEventCenter.BeforeSkillEffect.RemoveListener(OnBeforeSkillEffect);
        GlobalEventCenter.OnSkillEffect.RemoveListener(OnSkillEffect);
        GlobalEventCenter.AfterSkillEffect.RemoveListener(OnAfterSkillEffect);
    }

    public void InitTxt()
    {
        total.text         = MainPotLabel + "0";
        dealerName.text    = "";
        dealerBet.text     = "0";
        notDealerName.text = "";
        notDealerBet.text  = "0";
        diceCount.text     = "0";
        if (dealerState != null) dealerState.text = "-";
        if (notDealerState != null) notDealerState.text = "-";
        ClearSkillTrace();
    }

    public void Refresh()
    {
        var player = DataStream.I?.PlayerAtt;
        var npc    = DataStream.I?.NpcAtt;
        if (player == null || npc == null)
        {
            InitTxt();
            return;
        }

        if (player.SelfSaveData.IsDealer)
        {
            dealerName.text    = BuildDisplayName(player);
            dealerBet.text     = player.CurrentBet.ToString();
            notDealerName.text = BuildDisplayName(npc);
            notDealerBet.text  = npc.CurrentBet.ToString();
            if (dealerState != null) dealerState.text       = BuildStatusText(player);
            if (notDealerState != null) notDealerState.text = BuildStatusText(npc);
        }
        else
        {
            notDealerName.text = BuildDisplayName(player);
            notDealerBet.text  = player.CurrentBet.ToString();
            dealerName.text    = BuildDisplayName(npc);
            dealerBet.text     = npc.CurrentBet.ToString();
            if (dealerState != null) dealerState.text       = BuildStatusText(npc);
            if (notDealerState != null) notDealerState.text = BuildStatusText(player);
        }

        total.text = MainPotLabel + $"{DataStream.I.CurGameSaveData.MainPot}";
        RefreshDice();
    }

    public void RefreshDice()
    {
        if (diceCount == null) return;
        var pool = DataStream.I?.CurGameSaveData?.PublicDicePool;
        diceCount.text = (pool?.Count ?? 0).ToString();
    }

    private void OnTableSetAllDice(List<DiceAttribute> _)
    {
        RefreshDice();
    }

    private void OnSkillTrigger(SkillTriggerContext context)
    {
        AppendSkillTrace("TRG", context);
    }

    private void OnBeforeSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("BEF", context);
    }

    private void OnSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("EFF", context);
    }

    private void OnAfterSkillEffect(SkillTriggerContext context)
    {
        AppendSkillTrace("AFT", context);
    }

    private void AppendSkillTrace(string stage, SkillTriggerContext context)
    {
        if (skillTrace == null || context == null) return;

        var actor = context.SourceCharacter != null ? context.SourceCharacter.CharacterName : "-";
        var source = context.SourceType.ToString();
        if (context.BettingAction != ActionType.None)
            source += "/" + context.BettingAction;
        if (context.SourceCard != null)
            source += "/" + context.SourceCard.CardType;
        if (context.DiceSkill != null)
            source += "/DiceSkill";
        if (context.JokerKind != JokerKind.None)
            source += "/" + context.JokerKind;

        var line = $"{stage}:{context.Timing} | {source} | {actor} | {context.GameState}";
        _skillLines.Enqueue(line);
        while (_skillLines.Count > skillTraceMaxLines)
            _skillLines.Dequeue();

        var sb = new StringBuilder();
        foreach (var skillLine in _skillLines)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(skillLine);
        }

        skillTrace.text = sb.ToString();
    }

    private void ClearSkillTrace()
    {
        _skillLines.Clear();
        if (skillTrace != null)
            skillTrace.text = "";
    }

    private static string BuildDisplayName(CharacterAttribute attr)
    {
        if (attr == null) return "-";
        return
            $"{attr.CharacterName} [M{attr.MagicCardCount} J(S{attr.SmallJokerCharges}/B{attr.BigJokerCharges}/+{attr.ExtraJokerCount})]";
    }

    private static string BuildStatusText(CharacterAttribute attr)
    {
        if (attr == null) return "-";
        var sb = new StringBuilder();

        void Add(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append(text);
        }

        if (attr.IsSilenced || attr.SilenceRoundsPending > 0 || attr.SilenceRoundsRemaining > 0)
            Add($"Silence:{System.Math.Max(attr.SilenceRoundsRemaining, attr.SilenceRoundsPending)}");
        if (attr.OnlyCall) Add("OnlyCall");
        if (attr.LockedGame || attr.LockedGamePending) Add("Locked");
        if (attr.IsSkipNextTurn || attr.SkipNextTurnPending) Add("SkipTurn");
        if (attr.ForceNextDiceBad || attr.ForceNextDiceBadPending) Add("ForcedBadDice");
        if (attr.ConvertBadToGood) Add("Bad->Good");
        if (attr.LoseVision || attr.LoseVisionPending) Add("LoseVision");
        if (attr.LuckBonus != 0) Add($"Luck:{attr.LuckBonus:+#;-#;0}");
        if (attr.NextDiceBonus > 0) Add($"Dice+{attr.NextDiceBonus}");
        if (attr.MisfortuneImmunityRate > 0f) Add($"Immune:{attr.MisfortuneImmunityRate:P0}");

        return sb.Length == 0 ? "-" : sb.ToString();
    }
}
