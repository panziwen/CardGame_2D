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

    private void Awake()
    {
        EnsureReferencesAndRuntimeUi();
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
    }

    public void OnPointerExit(PointerEventData eventData)
    {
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

        StakeText.text = $"Stake: {_challengeInfo.StakeRequirement}";
        PowerText.text = _challengeInfo.IsBossTable
            ? $"Boss P{_challengeInfo.PowerLevel}"
            : $"Power: {_challengeInfo.PowerLevel}";
        RewardText.text = $"x{_challengeInfo.RewardMultiplier:F2}";

        LockMask.SetActive(!_canChallenge);
        var lockReason = _canChallenge ? string.Empty : _challengeInfo.GetLockReason(playerChips, bossPoint);
        LockText.text = lockReason;

        ConfigureCoreTexts();
    }

    private void ConfigureCoreTexts()
    {
        if (CharacterNameText != null)
            CharacterNameText.raycastTarget = false;
        if (StakeText != null)
        {
            StakeText.enableWordWrapping = false;
            StakeText.raycastTarget = false;
        }

        if (PowerText != null)
        {
            PowerText.enableWordWrapping = false;
            PowerText.raycastTarget = false;
        }

        if (RewardText != null)
        {
            RewardText.enableWordWrapping = false;
            RewardText.raycastTarget = false;
        }

        if (LockText != null)
        {
            LockText.enableWordWrapping = false;
            LockText.alignment = TextAlignmentOptions.Center;
            LockText.raycastTarget = false;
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

        if (LockMask == null)
        {
            var lockMaskTransform = transform.Find("LockMask");
            if (lockMaskTransform != null)
                LockMask = lockMaskTransform.gameObject;
        }

        EnsureCoreDetailLabelsIfNeeded();
        EnsureLockVisualsIfNeeded();
    }

    private bool HasCoreBindings()
    {
        return StakeText != null
               && PowerText != null
               && RewardText != null
               && LockText != null
               && LockMask != null;
    }

    private void EnsureCoreDetailLabelsIfNeeded()
    {
        if (StakeText == null)
            StakeText = CreateLabel(
                "StakeText",
                new Vector2(0f, 0f), new Vector2(0.66f, 0f),
                new Vector2(0f, 0f), new Vector2(8f, 52f), new Vector2(-16f, 24f),
                18f, TextAlignmentOptions.BottomLeft);

        if (PowerText == null)
            PowerText = CreateLabel(
                "PowerText",
                new Vector2(0f, 0f), new Vector2(0.66f, 0f),
                new Vector2(0f, 0f), new Vector2(8f, 30f), new Vector2(-16f, 22f),
                16f, TextAlignmentOptions.BottomLeft);

        if (RewardText == null)
            RewardText = CreateLabel(
                "RewardText",
                new Vector2(0.66f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-8f, 30f), new Vector2(-12f, 22f),
                16f, TextAlignmentOptions.BottomRight);
    }

    private void EnsureLockVisualsIfNeeded()
    {
        if (LockMask == null)
        {
            var go = new GameObject("LockMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();

            var image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.35f);
            image.raycastTarget = false;
            go.SetActive(false);
            LockMask = go;
        }

        if (LockText == null)
        {
            LockText = CreateLabel(
                "LockText",
                new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 58f),
                18f, TextAlignmentOptions.Center);

            if (LockText != null)
                LockText.gameObject.transform.SetAsLastSibling();
        }
    }

    private TMP_Text FindTextByName(string objectName)
    {
        var target = transform.Find(objectName);
        if (target != null)
            return target.GetComponent<TMP_Text>();
        return null;
    }

    private TMP_Text CreateLabel(
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        var text = go.GetComponent<TextMeshProUGUI>();
        if (CharacterNameText != null && CharacterNameText.font != null)
            text.font = CharacterNameText.font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

#if UNITY_EDITOR
    public void EditorEnsureUiWired()
    {
        EnsureReferencesAndRuntimeUi();
    }
#endif
}
