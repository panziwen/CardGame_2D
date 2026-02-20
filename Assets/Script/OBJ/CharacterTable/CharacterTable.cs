using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CharacterTable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    // Root canvas used by this table UI element.
    public Canvas canvas;

    // NPC portrait image.
    public Image CharacterImage;

    // Background/frame image for the table item.
    public Image TableImage;

    // Icon indicating normal table or boss table.
    public Image characterType;

    // NPC display name.
    public TMP_Text CharacterNameText;

    // Required stake text.
    public TMP_Text StakeText;

    // Power level text.
    public TMP_Text PowerText;

    // Reward multiplier text.
    public TMP_Text RewardText;

    // Lock reason text when challenge is unavailable.
    public TMP_Text LockText;

    // Overlay mask shown when table is locked.
    public GameObject LockMask;

    [Header("Optional Extended Labels")]
    public TMP_Text AiLevelText;
    public TMP_Text BossBadgeText;
    public TMP_Text DetailSummaryText;

    // Parent container/controller of this table item.
    private CharacterTableParent _parent;

    // Current game flow used for scene transition.
    private GameFlow _gameFlow;

    // Challenge configuration currently bound to this table.
    private TableChallengeInfo _challengeInfo;

    // Injected shared game data set.
    private AllGameUseDataSet _allGameUseDataSet;

    // Cached availability flag for challenge state.
    private bool _canChallenge;

    public void Init(TableChallengeInfo info, GameFlow gameFlow, CharacterTableParent parent,
                     AllGameUseDataSet allGameUseDataSet)
    {
        _challengeInfo    = info;
        _parent           = parent;
        _gameFlow         = gameFlow;
        _allGameUseDataSet = allGameUseDataSet;
        RefreshView();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_challengeInfo?.NpcData == null || _gameFlow == null) return;

        var playerChips = DataStream.I?.PlayerAtt?.Chips         ?? 0; // Current player chips.
        var bossPoint   = DataStream.I?.WorldProgress?.BossPoint ?? 0; // Current player boss progress.
        if (_challengeInfo.CanChallenge(playerChips, bossPoint) == false)
        {
            Debug.LogWarning(
                             $"[Table] Cannot challenge {_challengeInfo.NpcData.f_CharacterName}: chips={playerChips}, bossPoint={bossPoint}, needStake={_challengeInfo.StakeRequirement}, needBoss={_challengeInfo.BossPointRequirement}");
            return;
        }

        gameObject.SetActive(false);
        DataStream.I?.BeginTableChallenge(_challengeInfo);
        var npc = CharacterUtility.CreateCharacter(_challengeInfo.NpcData,
                                                   false); // Runtime NPC instance for the challenge.
        if (npc == null)
        {
            DataStream.I?.WorldProgress?.ClearChallenge();
            Debug.LogError($"[Table] Failed to create npc: {_challengeInfo.NpcData.f_CID}");
            return;
        }

        npc.AILevel = _challengeInfo.AiLevel;
        if (npc.Attribute != null && _challengeInfo.NpcBuyIn > 0)
            npc.Attribute.Chips = _challengeInfo.NpcBuyIn;

        _gameFlow.GlobalUIManager.SceneFlow.LoadScene(AppScene.Game);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
    }

    public void OnPointerExit(PointerEventData eventData)
    {
    }

    private void RefreshView()
    {
        if (_challengeInfo?.NpcData == null) return;

        var playerChips = DataStream.I?.PlayerAtt?.Chips         ?? 0; // Current player chips.
        var bossPoint   = DataStream.I?.WorldProgress?.BossPoint ?? 0; // Current player boss progress.
        _canChallenge = _challengeInfo.CanChallenge(playerChips, bossPoint);
        if (characterType != null && _allGameUseDataSet != null)
            characterType.sprite = _challengeInfo.IsBossTable ? _allGameUseDataSet.Boss : _allGameUseDataSet.NorNPC;
        if (CharacterImage != null)
            CharacterImage.sprite = ToolBag.GetCharacterImage(_challengeInfo.NpcData.f_CID);
        if (CharacterNameText != null)
            CharacterNameText.text = _challengeInfo.NpcData.f_CharacterName;
        if (StakeText != null)
            StakeText.text = $"Stake: {_challengeInfo.StakeRequirement}";
        if (PowerText != null)
            PowerText.text = _challengeInfo.IsBossTable
                                 ? $"Boss P{_challengeInfo.PowerLevel}"
                                 : $"Power: {_challengeInfo.PowerLevel}";
        if (RewardText != null)
            RewardText.text = $"x{_challengeInfo.RewardMultiplier:F2}";
        if (AiLevelText != null)
            AiLevelText.text = BuildAiLabel(_challengeInfo.AiLevel, _challengeInfo.IsBossTable);
        if (BossBadgeText != null)
            BossBadgeText.text = _challengeInfo.IsBossTable ? "BOSS" : string.Empty;

        if (LockMask != null)
            LockMask.SetActive(!_canChallenge);
        var lockReason = _canChallenge ? string.Empty : _challengeInfo.GetLockReason(playerChips, bossPoint);
        if (LockText != null)
            LockText.text = lockReason;

        EnsureDetailSummaryIfNeeded();
        if (DetailSummaryText != null)
            DetailSummaryText.text = BuildSummaryLine(lockReason);
    }

    private string BuildSummaryLine(string lockReason)
    {
        var status = string.IsNullOrWhiteSpace(lockReason) ? "Ready" : lockReason;
        return
            $"{BuildAiLabel(_challengeInfo.AiLevel, _challengeInfo.IsBossTable)} | Stake {_challengeInfo.StakeRequirement} | P{_challengeInfo.PowerLevel} | x{_challengeInfo.RewardMultiplier:F2} | {status}";
    }

    private static string BuildAiLabel(AILevel level, bool isBoss)
    {
        if (isBoss) return "AI: Boss";
        return level switch
        {
            AILevel.Junior => "AI: Junior",
            AILevel.Intermediate => "AI: Intermediate",
            AILevel.Senior => "AI: Senior",
            AILevel.Boss => "AI: Boss",
            _ => "AI: Unknown"
        };
    }

    private void EnsureDetailSummaryIfNeeded()
    {
        if (DetailSummaryText != null) return;
        if (AiLevelText != null || BossBadgeText != null) return;

        var textGo = new GameObject("TableDetailSummary_Auto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 4f);
        rect.sizeDelta = new Vector2(-16f, 34f);

        DetailSummaryText = textGo.GetComponent<TextMeshProUGUI>();
        DetailSummaryText.alignment = TextAlignmentOptions.Midline;
        DetailSummaryText.fontSize = 18f;
        DetailSummaryText.enableWordWrapping = false;
    }
}
