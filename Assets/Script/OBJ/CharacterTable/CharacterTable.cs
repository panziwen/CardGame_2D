using DG.Tweening;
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

    // Boss badge root and label.
    public RectTransform BossBadgeRoot;
    public TMP_Text BossBadgeText;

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

    [Header("Card Style")]
    [SerializeField] private Color bossTableTint = new Color(1f, 0.90f, 0.68f, 1f);
    [SerializeField] private Color lockedTableTint = new Color(0.62f, 0.62f, 0.62f, 1f);
    [SerializeField] private Color lockedTextColor = new Color(0.84f, 0.84f, 0.84f, 1f);
    [SerializeField] private Color bossPowerColor = new Color(1f, 0.74f, 0.30f, 1f);
    [SerializeField] private Color bossRewardColor = new Color(1f, 0.85f, 0.36f, 1f);
    [SerializeField] private Color lockReasonColor = new Color(1f, 0.80f, 0.56f, 1f);
    [SerializeField] private Color bossBadgeBackgroundColor = new Color(0.90f, 0.22f, 0.22f, 0.95f);
    [SerializeField] private Color bossBadgeTextColor = Color.white;
    [Header("Hover FX")]
    [SerializeField] private float hoverScale = 1.03f;
    [SerializeField] private float hoverDuration = 0.12f;
    [SerializeField] private Color hoverTableTint = new Color(0.78f, 0.92f, 1f, 1f);
    [SerializeField] private Color hoverLockTextColor = new Color(1f, 0.92f, 0.70f, 1f);
    [SerializeField] private float bossAmbientInterval = 2.2f;
    [Header("Text Readability")]
    [SerializeField] private float nameTextMaxSize = 38f;
    [SerializeField] private float nameTextMinSize = 20f;
    [SerializeField] private float valueTextMaxSize = 24f;
    [SerializeField] private float valueTextMinSize = 14f;
    [SerializeField] private float lockTextMaxSize = 20f;
    [SerializeField] private float lockTextMinSize = 12f;

    private bool _baseStyleCached;
    private Color _baseTableColor = Color.white;
    private Color _baseNameColor = Color.white;
    private Color _baseStakeColor = Color.white;
    private Color _basePowerColor = Color.white;
    private Color _baseRewardColor = Color.white;
    private bool _loggedMissingBindings;
    private Tween _hoverScaleTween;
    private Tween _hoverTableColorTween;
    private Tween _hoverLockTextTween;
    private Vector3 _baseScale = Vector3.one;
    private bool _baseScaleCached;
    private bool _isHovering;
    private float _lastBossAmbientAt = -999f;
    private Color _styleTableColor = Color.white;

    private void Awake()
    {
        EnsureReferencesAndRuntimeUi();
        CacheBaseScaleIfNeeded();
    }

    private void OnDisable()
    {
        _isHovering = false;
        StopHoverTweens();
        ApplyHoverVisualStateImmediate();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EnsureReferencesAndRuntimeUi();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    [ContextMenu("Auto Setup Missing UI References")]
    private void AutoSetupMissingUiReferences()
    {
        EnsureReferencesAndRuntimeUi();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        if (gameObject.scene.IsValid())
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    public void Init(TableChallengeInfo info, GameFlow gameFlow, CharacterTableParent parent,
                     AllGameUseDataSet allGameUseDataSet)
    {
        EnsureReferencesAndRuntimeUi();
        _challengeInfo = info;
        _parent = parent;
        _gameFlow = gameFlow;
        _allGameUseDataSet = allGameUseDataSet;
        RefreshView();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_challengeInfo?.NpcData == null || _gameFlow == null) return;

        var playerChips = DataStream.I?.PlayerAtt?.Chips ?? 0; // Current player chips.
        var bossPoint = DataStream.I?.WorldProgress?.BossPoint ?? 0; // Current player boss progress.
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
        _isHovering = true;
        PlayHoverFeedback(enter: true);
        TryPlayHoverFx();
        TryPlayBossAmbientFx(force: true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovering = false;
        PlayHoverFeedback(enter: false);
    }

    private void RefreshView()
    {
        EnsureReferencesAndRuntimeUi();
        if (_challengeInfo?.NpcData == null) return;
        if (HasCoreBindings() == false)
        {
            Debug.LogError("[CharacterTable] Core UI bindings are missing. Please rebuild CharacterTableBase prefab bindings.");
            return;
        }

        var playerChips = DataStream.I?.PlayerAtt?.Chips ?? 0; // Current player chips.
        var bossPoint = DataStream.I?.WorldProgress?.BossPoint ?? 0; // Current player boss progress.
        _canChallenge = _challengeInfo.CanChallenge(playerChips, bossPoint);

        if (characterType != null && _allGameUseDataSet != null)
            characterType.sprite = _challengeInfo.IsBossTable ? _allGameUseDataSet.Boss : _allGameUseDataSet.NorNPC;
        if (CharacterImage != null)
            CharacterImage.sprite = ToolBag.GetCharacterImage(_challengeInfo.NpcData.f_CID);
        if (CharacterNameText != null)
            CharacterNameText.text = _challengeInfo.NpcData.f_CharacterName;

        StakeText.text = $"Stake {_challengeInfo.StakeRequirement}";
        PowerText.text = $"Pow P{_challengeInfo.PowerLevel} AI{_challengeInfo.AiLevel}";
        RewardText.text = $"x{_challengeInfo.RewardMultiplier:0.##}";

        var lockReason = _canChallenge ? string.Empty : BuildLockReason(playerChips, bossPoint);

        ConfigureCoreTexts();
        ApplyCardStyle(lockReason);
        TryPlayBossAmbientFx(force: false);
    }

    private void ConfigureCoreTexts()
    {
        if (CharacterNameText != null)
        {
            CharacterNameText.raycastTarget = false;
            CharacterNameText.enableWordWrapping = false;
            CharacterNameText.overflowMode = TextOverflowModes.Ellipsis;
            CharacterNameText.enableAutoSizing = true;
            CharacterNameText.fontSizeMin = Mathf.Min(nameTextMinSize, nameTextMaxSize);
            CharacterNameText.fontSizeMax = Mathf.Max(nameTextMinSize, nameTextMaxSize);
        }
        if (StakeText != null)
        {
            StakeText.enableWordWrapping = false;
            StakeText.overflowMode = TextOverflowModes.Ellipsis;
            StakeText.enableAutoSizing = true;
            StakeText.fontSizeMin = Mathf.Min(valueTextMinSize, valueTextMaxSize);
            StakeText.fontSizeMax = Mathf.Max(valueTextMinSize, valueTextMaxSize);
            StakeText.raycastTarget = false;
        }

        if (PowerText != null)
        {
            PowerText.enableWordWrapping = false;
            PowerText.overflowMode = TextOverflowModes.Ellipsis;
            PowerText.enableAutoSizing = true;
            PowerText.fontSizeMin = Mathf.Min(valueTextMinSize, valueTextMaxSize);
            PowerText.fontSizeMax = Mathf.Max(valueTextMinSize, valueTextMaxSize);
            PowerText.raycastTarget = false;
        }

        if (RewardText != null)
        {
            RewardText.enableWordWrapping = false;
            RewardText.overflowMode = TextOverflowModes.Ellipsis;
            RewardText.enableAutoSizing = true;
            RewardText.fontSizeMin = Mathf.Min(valueTextMinSize, valueTextMaxSize);
            RewardText.fontSizeMax = Mathf.Max(valueTextMinSize, valueTextMaxSize);
            RewardText.raycastTarget = false;
        }

        if (LockText != null)
        {
            LockText.enableWordWrapping = true;
            LockText.overflowMode = TextOverflowModes.Ellipsis;
            LockText.alignment = TextAlignmentOptions.Center;
            LockText.enableAutoSizing = true;
            LockText.fontSizeMin = Mathf.Min(lockTextMinSize, lockTextMaxSize);
            LockText.fontSizeMax = Mathf.Max(lockTextMinSize, lockTextMaxSize);
            LockText.raycastTarget = false;
        }

        if (BossBadgeText != null)
        {
            BossBadgeText.enableWordWrapping = false;
            BossBadgeText.alignment = TextAlignmentOptions.Center;
            BossBadgeText.raycastTarget = false;
        }
    }

    private void EnsureReferencesAndRuntimeUi()
    {
        if (canvas == null)
            canvas = GetComponent<Canvas>();

        if (CharacterImage == null)
        {
            var t = transform.Find("Character");
            if (t != null) CharacterImage = t.GetComponent<Image>();
        }

        if (TableImage == null)
        {
            var t = transform.Find("Table");
            if (t != null) TableImage = t.GetComponent<Image>();
        }

        if (characterType == null)
        {
            var t = transform.Find("TXT/Image");
            if (t != null) characterType = t.GetComponent<Image>();
        }

        CharacterNameText ??= FindTextByName("Text (TMP)");
        StakeText ??= FindTextByName("StakeText");
        PowerText ??= FindTextByName("PowerText");
        RewardText ??= FindTextByName("RewardText");
        LockText ??= FindTextByName("LockText");
        BossBadgeText ??= FindTextByName("BossBadgeText");

        if (LockMask == null)
        {
            var lockMaskTransform = transform.Find("LockMask");
            if (lockMaskTransform != null)
                LockMask = lockMaskTransform.gameObject;
        }

        if (BossBadgeRoot == null)
        {
            var bossBadgeTransform = transform.Find("BossBadge");
            if (bossBadgeTransform != null)
                BossBadgeRoot = bossBadgeTransform as RectTransform;
        }

        ValidateUiBindings();
        CacheBaseStyleIfNeeded();
    }

    private bool HasCoreBindings()
    {
        return StakeText != null
               && PowerText != null
               && RewardText != null
               && LockText != null
               && LockMask != null;
    }

    private void ValidateUiBindings()
    {
        var missing = StakeText == null ||
                      PowerText == null ||
                      RewardText == null ||
                      LockText == null ||
                      LockMask == null ||
                      BossBadgeRoot == null ||
                      BossBadgeText == null;
        if (!missing)
        {
            _loggedMissingBindings = false;
            return;
        }

        if (_loggedMissingBindings) return;
        _loggedMissingBindings = true;
        Debug.LogError("[CharacterTable] Missing prefab bindings. Runtime UI creation/layout is disabled.");
    }

    private void CacheBaseStyleIfNeeded()
    {
        if (_baseStyleCached) return;
        _baseStyleCached = true;

        if (TableImage != null) _baseTableColor = TableImage.color;
        if (CharacterNameText != null) _baseNameColor = CharacterNameText.color;
        if (StakeText != null) _baseStakeColor = StakeText.color;
        if (PowerText != null) _basePowerColor = PowerText.color;
        if (RewardText != null) _baseRewardColor = RewardText.color;
    }

    private string BuildLockReason(int playerChips, int bossPoint)
    {
        if (_challengeInfo == null) return string.Empty;
        if (playerChips < _challengeInfo.StakeRequirement)
            return $"LOCKED: Need {_challengeInfo.StakeRequirement} chips | you {playerChips}";
        if (_challengeInfo.IsBossTable && bossPoint < _challengeInfo.BossPointRequirement)
            return $"LOCKED: Need Boss {_challengeInfo.BossPointRequirement} | you {bossPoint}";
        return string.Empty;
    }

    private void ApplyCardStyle(string lockReason)
    {
        CacheBaseStyleIfNeeded();
        var isBoss = _challengeInfo != null && _challengeInfo.IsBossTable;
        var isLocked = !_canChallenge;

        if (BossBadgeRoot != null)
            BossBadgeRoot.gameObject.SetActive(isBoss);
        if (BossBadgeText != null)
        {
            BossBadgeText.text = "BOSS";
            BossBadgeText.color = bossBadgeTextColor;
        }

        if (TableImage != null)
        {
            var baseColor = isBoss ? bossTableTint : _baseTableColor;
            TableImage.color = isLocked ? Color.Lerp(baseColor, lockedTableTint, 0.58f) : baseColor;
            _styleTableColor = TableImage.color;
        }

        if (LockMask != null)
        {
            LockMask.SetActive(isLocked);
            var maskImage = LockMask.GetComponent<Image>();
            if (maskImage != null)
                maskImage.color = isLocked ? new Color(0f, 0f, 0f, 0.42f) : new Color(0f, 0f, 0f, 0f);
        }

        SetTextColor(CharacterNameText, isLocked ? lockedTextColor : _baseNameColor);
        SetTextColor(StakeText, isLocked ? lockedTextColor : _baseStakeColor);
        SetTextColor(PowerText, isLocked ? lockedTextColor : (isBoss ? bossPowerColor : _basePowerColor));
        SetTextColor(RewardText, isLocked ? lockedTextColor : (isBoss ? bossRewardColor : _baseRewardColor));

        if (LockText != null)
        {
            LockText.text = lockReason;
            LockText.gameObject.SetActive(isLocked);
            LockText.color = lockReasonColor;
        }

        ApplyHoverVisualStateImmediate();
    }

    private void PlayHoverFeedback(bool enter)
    {
        EnsureReferencesAndRuntimeUi();
        CacheBaseScaleIfNeeded();
        StopHoverTweens();

        if (!FxSwitch.AllowTextFx())
        {
            ApplyHoverVisualStateImmediate();
            return;
        }

        var targetScale = enter ? _baseScale * Mathf.Max(1f, hoverScale) : _baseScale;
        _hoverScaleTween = transform.DOScale(targetScale, Mathf.Max(0.06f, hoverDuration)).SetEase(Ease.OutQuad);

        if (TableImage != null)
        {
            var targetColor = enter ? Color.Lerp(_styleTableColor, hoverTableTint, 0.24f) : _styleTableColor;
            _hoverTableColorTween = TableImage.DOColor(targetColor, Mathf.Max(0.06f, hoverDuration)).SetEase(Ease.OutQuad);
        }

        if (LockText != null && LockText.gameObject.activeSelf)
        {
            var targetLockColor = enter ? hoverLockTextColor : lockReasonColor;
            _hoverLockTextTween = LockText.DOColor(targetLockColor, Mathf.Max(0.06f, hoverDuration)).SetEase(Ease.OutQuad);
            if (enter)
            {
                UITextTweenFx.Pulse(LockText, 0.12f, 0.16f);
                UITextTweenFx.Flash(LockText, hoverLockTextColor, 0.16f);
            }
        }
    }

    private void ApplyHoverVisualStateImmediate()
    {
        CacheBaseScaleIfNeeded();
        var hoverEnabled = _isHovering && FxSwitch.AllowTextFx();
        transform.localScale = hoverEnabled ? _baseScale * Mathf.Max(1f, hoverScale) : _baseScale;

        if (TableImage != null)
            TableImage.color = hoverEnabled ? Color.Lerp(_styleTableColor, hoverTableTint, 0.24f) : _styleTableColor;

        if (LockText != null && LockText.gameObject.activeSelf)
            LockText.color = hoverEnabled ? hoverLockTextColor : lockReasonColor;
    }

    private void StopHoverTweens()
    {
        if (_hoverScaleTween != null)
        {
            _hoverScaleTween.Kill();
            _hoverScaleTween = null;
        }

        if (_hoverTableColorTween != null)
        {
            _hoverTableColorTween.Kill();
            _hoverTableColorTween = null;
        }

        if (_hoverLockTextTween != null)
        {
            _hoverLockTextTween.Kill();
            _hoverLockTextTween = null;
        }
    }

    private void CacheBaseScaleIfNeeded()
    {
        if (_baseScaleCached) return;
        _baseScaleCached = true;
        _baseScale = transform.localScale;
    }

    private void TryPlayHoverFx()
    {
        if (!FxSwitch.AllowVfx()) return;
        var dataSet = _allGameUseDataSet != null ? _allGameUseDataSet : AllGameUseDataSet.I;
        if (dataSet == null) return;
        var prefab = dataSet.FxCharacterTableHover ?? dataSet.FxTurnPhaseChange ?? dataSet.FxCardFlipFlash;
        if (prefab == null) return;
        var anchor = TableImage != null ? TableImage.transform : transform;
        EffectPool.PlayAttached(prefab, anchor, Vector3.zero, Quaternion.identity);
    }

    private void TryPlayBossAmbientFx(bool force)
    {
        if (_challengeInfo == null || !_challengeInfo.IsBossTable) return;
        if (!FxSwitch.AllowVfx()) return;
        var dataSet = _allGameUseDataSet != null ? _allGameUseDataSet : AllGameUseDataSet.I;
        if (dataSet == null) return;
        var prefab = dataSet.FxCharacterTableBossAmbient ?? dataSet.FxStreetStamp ?? dataSet.FxTurnPhaseChange;
        if (prefab == null) return;

        var now = Time.unscaledTime;
        if (!force && now - _lastBossAmbientAt < Mathf.Max(0.4f, bossAmbientInterval))
            return;
        _lastBossAmbientAt = now;

        var anchor = TableImage != null ? TableImage.transform : transform;
        EffectPool.PlayAttached(prefab, anchor, Vector3.zero, Quaternion.identity);
    }

    private TMP_Text FindTextByName(string objectName)
    {
        var target = transform.Find(objectName);
        if (target != null)
            return target.GetComponent<TMP_Text>();
        return null;
    }

    private static void SetTextColor(TMP_Text text, Color color)
    {
        if (text == null) return;
        text.color = color;
    }

#if UNITY_EDITOR
    public void EditorEnsureUiWired()
    {
        EnsureReferencesAndRuntimeUi();
    }
#endif
}
